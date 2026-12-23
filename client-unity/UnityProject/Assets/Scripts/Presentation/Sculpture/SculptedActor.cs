using System;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Turns visible samples and confirmed receipts into 3D poses. The observed parent alone supplies translation.</summary>
    internal sealed partial class SculptedActor
    {
        public readonly string Key;
        public readonly Transform Root;
        readonly Transform _face;
        readonly FieldRig _field;
        readonly Transform[] _joints;
        readonly BrushFighter _hero;
        readonly WeaponPose _stride;
        readonly ClothClearance[] _drapes;
        readonly Renderer[] _surfaces;
        readonly Renderer _body;
        readonly Afterimage _residue;
        float _loss, _softFade = 1;
        bool _alreadyFallen;
        internal bool LostShadow => _loss > .8f;
        readonly MaterialPropertyBlock _paint = new MaterialPropertyBlock();
        static readonly int Floor = Shader.PropertyToID("_Floor");
        static readonly int Response = Shader.PropertyToID("_Response");
        static readonly int Tint = Shader.PropertyToID("_Tint");
        static readonly int Coverage = Shader.PropertyToID("_Coverage");
        static readonly int Contour = Shader.PropertyToID("_ChampionContour");
        float _floorTarget = -1f, _floorWash = -1f;

        // The surface is a coarse estimate for the paint, never a visibility decision.
        internal void Underfoot(float light) =>
            _floorTarget = light >= 0f && light <= 1f ? Mathf.Clamp(light, DeepGround, PaleGround) : -1f;
        static readonly Quaternion Pitch = Quaternion.Euler(-Mathf.Asin(ArenaView.GroundSquash) * Mathf.Rad2Deg, 0, 0);

        float _opacity = 1, _hidden = 1, _lastTime, _movedAt, _deathAt = -1, _clock;
        // Creatures are drawn from the newest snapshot, so most rendered frames repeat a position. The walk outlasts a late one.
        const float WalkHold = .15f, SnapshotStep = .05f;
        // Legacy figurePose restarts its tracker after this long between samples. A slower frame still moves the figure.
        const float FrameCut = .25f;
        const float Fallen = 30;
        Vector3 _prior, _velocity;
        bool _ready;
        int _order = int.MinValue;
        WeaponId? _held;
        internal string Pose { get; private set; }
        internal int Ordinal { get; private set; }
        internal float Heading { get; private set; }

        public SculptedActor(Transform root, string id, ChampionRig hero, FieldRig field, Material mat, SculptureCache art)
        {
            Key = id; Root = root; _field = field;
            var plane = new GameObject("Ground projection").transform;
            plane.SetParent(root, false); plane.localRotation = Pitch;
            _face = new GameObject("Facing").transform;
            _face.SetParent(plane, false);
            if (hero != null)
            {
                _hero = hero.Create(_face, mat);
                _torso = Chest(_hero.joints);
                _drapes = hero.Drapes;
                FindFittings();
                _stride = new WeaponPose(_hero);
                _props = Fit(art);
                // Moss carries a woven pack. As a renderer under the chest joint it shares every fade, tint and sorting order below.
                if (id == "Moss" && _torso) art.Ornament(_torso, "MossPack");
            }
            else
            {
                _body = field.Create(_face, mat, out _joints);
                if (field.Response.Found)
                {
                    _torso = _joints[field.Response.Index];
                    _torsoPoint = field.Response.Local;
                }
                InitCreature();
                _residue = Afterimage.For(id, field, art, plane, _joints, mat);
            }
            _surfaces = root.GetComponentsInChildren<Renderer>(true);
        }

        MeshRenderer _ice;
        MaterialPropertyBlock _frost;

        internal void FreezeAtFeet(SculptureCache art, float strength)
        {
            if (!_ready || _alreadyFallen || _hidden <= 0 || strength <= .001f) return;
            if (!_ice)
            {
                _ice = art.Rime(_face.parent);
                _frost = new MaterialPropertyBlock();
            }
            _ice.transform.localScale = new Vector3(1, strength, 1);
            _ice.sortingOrder = _order - 1;
            _frost.SetFloat(Floor, Root.position.y);
            _frost.SetFloat(Coverage, _opacity * _hidden);
            _ice.SetPropertyBlock(_frost);
            _ice.enabled = true;
        }

        internal void Thaw()
        {
            if (_ice) _ice.enabled = false;
        }

        WardrobeLook _look;
        WalkingInk _streamer;
        WeaponId? _paintedTool;

        internal void Dress(WardrobeLook look)
        {
            if (_hero == null || ReferenceEquals(look, _look)) return;
            if (look?.Trail != _look?.Trail)
            {
                if (look?.Trail != null && !_streamer) _streamer = WalkingInk.Attach(Root);
                if (_streamer) _streamer.SetStyle(look?.Trail);
            }
            HideTitle();
            if (_caption) _caption.text = string.Empty;
            _look = look;
            WardrobeLook.Paint(_paint, _look, _hero.identity, _held);
            _paintedTool = _held;
            // A detached figure can be taken from the pool by a different player before its first pose.
            foreach (var r in _surfaces) r.SetPropertyBlock(_paint);
        }

        ProjectedFigureShadow _projectedShadow;

        internal bool HasCaster => _ready && !LostShadow && _hidden * _opacity * _softFade > .001f;

        internal void CastFromPose(ProjectedShadowPage page, SpriteRenderer oldCast)
        {
            if (!HasCaster || !oldCast || !page.Ready()) return;
            _projectedShadow ??= new ProjectedFigureShadow(page, Key, _hero?.joints ?? _joints, _hero?.equipment);
            _projectedShadow.Write(page, Root.position, oldCast, _opacity * _hidden * _softFade);
        }

        internal void Reset()
        {
            Dress(null);
            Thaw();
            _floorTarget = _floorWash = -1f;
            _held = null;
            BrushChest = _bladeLight = 0;
            _ready = false; _clock = 0; _velocity = Vector3.zero;
            _deathAt = -1;
            ClearHands();
            _residue?.Hide();
            _loss = 0; _softFade = 1;
            _alreadyFallen = false;
            if (_body) _body.enabled = true;
            _stride?.feet.Reset();
            _footContacts?.Reset();
            ClearCues();
        }

        public void Attach(Transform parent)
        {
            Root.SetParent(parent, false);
            Root.localPosition = Vector3.zero;
            Root.localRotation = Quaternion.identity;
            // The old indicator rig has a size multiplier. Cancel it before pitching or turning the mesh.
            var scale = parent.localScale;
            Root.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            _hidden = _opacity = 1;
            Root.gameObject.SetActive(true);
            Reset();
        }

        public void Detach(Transform shelf)
        {
            Root.gameObject.SetActive(false);
            Root.SetParent(shelf, false);
            Reset();
        }

        public void Fade(float opacity)
        {
            if (_opacity == opacity) return;
            _opacity = opacity;
            if (opacity < .99f) HideTitle();
            Flush();
        }

        void Flush()
        {
            if (_look != null && _held != _paintedTool)
            {
                WardrobeLook.Paint(_paint, _look, _hero.identity, _held);
                _paintedTool = _held;
            }
            if (_streamer) _streamer.Fade(_opacity * _hidden);
            _paint.SetFloat(Coverage, _opacity * _hidden * _softFade);
            var body = _hero?.body;
            foreach (var r in _surfaces)
            {
                if (body != null && r == body && _floorWash >= 0f)
                {
                    _paint.SetVector(Contour, ContourWash(_hero.identity, _floorWash));
                    body.SetPropertyBlock(_paint);
                    _paint.SetVector(Contour, Vector4.zero);
                }
                else r.SetPropertyBlock(_paint);
            }
            if (_bladeLight > 0) Glaze();
            _residue?.Fade(_opacity * _hidden);
        }

        public void Equip(WeaponId? held)
        {
            if (_ready && _held != held)
            {
                bool freeCarry = Pose == "Idle" || Pose == "Walk" || Pose == "Run";
                ClearCues();
                if (freeCarry) QueueCarryChange(_held, held);
                _raiseShield = held == WeaponId.Shield;
            }
            _held = held;
        }

        public void Present(float now, float facing, WeaponId? held, bool dead, bool deathFrame, bool reduced,
            int order, float opacity, float hidden, Color tint, float strength, float bowPull, ObservedHands hands = default)
        {
            if (dead || reduced || hidden < .99f || opacity < .99f) ClearHeroReturn();
            if (dead) Thaw();
            if (hidden <= 0)
            {
                Reset();
                return;
            }
            if (!_ready && dead) _alreadyFallen = true;
            if (!dead) _alreadyFallen = false;
            Vector3 origin = Root.position;
            float dt = _ready ? Mathf.Max(0, now - _lastTime) : 0;
            Vector3 step = origin - _prior;
            bool cut = !_ready || dt > FrameCut || step.sqrMagnitude > 4;
            if (_hero != null)
            {
                // A soft transition prevents a flashing border when crossing tile edges.
                _floorWash = cut || _floorTarget < 0 || _floorWash < 0
                    ? _floorTarget : Mathf.MoveTowards(_floorWash, _floorTarget, dt * ((PaleGround - DeepGround) / .15f));
            }
            if (_visit != null && (dead || reduced || hidden < .99f || opacity < .99f ||
                (_ready && (step.sqrMagnitude > .000001f || dt > .24f || now < _lastTime)))) ForgetVisit();
            if (cut)
            {
                ClearHeroReturn();
                _velocity = Vector3.zero;
                _stride?.feet.Reset();
                if (_ready && step.sqrMagnitude > 4)
                {
                    // A visible Blaze receipt and the corresponding discontinuity can arrive together.
                    // A position jump on its own never starts a performance.
                    ClearCues(Recovering && _wish == InkMove.Blaze && now >= _entered && now - _entered < .12f);
                }
                dt = 0;
                _movedAt = float.NegativeInfinity; // the next step is taken to have covered a whole snapshot
            }
            else if (dt > .0001f)
            {
                var ground = new Vector3(step.x, 0, step.y / ArenaView.GroundSquash);
                if (_field == null) _velocity = Vector3.ClampMagnitude(ground / dt, 9f);
                else if (step.sqrMagnitude > .00000001f)
                {
                    // The step was covered since the last one, not in this frame. After a rest, assume one snapshot.
                    float since = now - _movedAt;
                    _velocity = Vector3.ClampMagnitude(ground / (since <= WalkHold ? since : Mathf.Max(dt, SnapshotStep)), 9f);
                    _movedAt = now;
                }
                else if (now - _movedAt > WalkHold) _velocity = Vector3.zero;
                _clock += dt;
                if (_field != null && _step != null && _step.duration > 0)
                    _phase = Mathf.Repeat(_phase + dt * Mathf.Clamp(_velocity.magnitude / 2.86f, 0, 1.78f), _step.duration);
            }
            if (!_ready || dt > .0001f || cut) { _prior = origin; _lastTime = now; }
            // A fall or a reduced-motion frame ends the walk: nothing is held over it.
            if (dead || reduced) _movedAt = float.NegativeInfinity;
            _ready = true; _held = held;
            if (dead && _deathAt < 0)
            {
                // A figure given to a body that already lies there (culled and back, or first seen dead) does not fall again.
                _deathAt = _alreadyFallen ? now - Fallen : now; _stride?.feet.Reset(); ClearCues();
            }
            else if (!dead && _deathAt >= 0)
            {
                _deathAt = -1;
            ClearHands();
            _residue?.Hide();
            _loss = 0; _softFade = 1;
            _alreadyFallen = false;
            if (_body) _body.enabled = true; ClearCues();
                if (_hero != null) Gesture("Rise", now);
            }

            if (_hero != null)
            {
                foreach (var piece in _drapes) piece.Unfold(_hero.joints);
                ObserveHands(now, hands, dead);
            }
            if (order != _order)
            {
                foreach (var r in _surfaces) r.sortingOrder = order;
                _order = order;
            }
            float deathAge = dead && (deathFrame || reduced) ? Fallen : now - _deathAt;
            if (dead) ShowDeath(deathAge, facing);
            else if (!ShowCue(now, facing, reduced, bowPull))
            {
                if (_hero != null && held == WeaponId.Bow && bowPull >= 0)
                    DrawBow(facing, reduced ? 1 : bowPull);
                else if (_hero == null || !Occupied(now, reduced)) Walk(facing, reduced, now);
            }
            if (_stride != null && !dead && !reduced && !cut)
                _stride.feet.Follow(Pitch * _velocity, dt, cut);
            CarryFigure(now, held, dead, reduced, cut, hidden, opacity);
            BodyTransitionFrame(now, dt, cut, dead, reduced, hidden, opacity);
            AxeReturnFrame(now, dt, cut, dead, reduced, hidden, opacity);
            if (reduced) _stride?.feet.Reset();
            if (_hero != null)
            {
                if (!dead) foreach (var piece in _drapes) piece.Fit(_hero);
                SetProp();
                Illuminate(now, reduced, dead);
            }
            else
            {
                Feet(now, dead, reduced, cut);
                ClearDrakeContact(dead);
                if (_field.Preparation != Vector3.zero)
                {
                    bool gathering = !dead && !reduced && Prepared && _prep > 0 && now < _cueEnd;
                    float progress = gathering ? Mathf.Clamp01((now - _began) / _prep) : 0;
                    _paint.SetVector(PreparationPigment.Property,
                        PreparationPigment.Glow(_field.Preparation, progress));
                }
            }
            SampleContacts(now, cut, hidden > .99f && opacity > .99f, reduced, dead);
            if (_residue != null)
            {
                _loss = _residue.Place(dead && !deathFrame && !_alreadyFallen, now - _deathAt, reduced, origin.y, order, opacity * hidden);
                _body.enabled = _loss < .9999f;
            }
            if (_streamer && _look?.Trail != null)
                _streamer.Follow(origin, dt, cut, reduced || dead, order, opacity * hidden);
            _opacity = opacity; _hidden = hidden;
            _softFade = reduced ? 1 - _loss : 1;
            float hit = now - _struck;
            float flash = !reduced && hit >= 0 && hit < .16f ? 1f - hit / .16f : 0;
            bool inverse = !reduced && _strong && hit >= 0 && hit < .044f;
            _paint.SetFloat(Floor, origin.y);
            _paint.SetVector(Response, new Vector4(inverse ? 1 : 0, flash, Mathf.Clamp01(strength), reduced ? 0 : _loss));
            _paint.SetColor(Tint, tint.linear);
            Flush();
        }

        void Face(float angle)
        {
            Heading = angle;
            _face.localRotation = Quaternion.Euler(0, 90 + angle * Mathf.Rad2Deg, 0);
        }

        void Walk(float facing, bool reduced, float now)
        {
            Face(facing);
            float speed = reduced ? 0 : _velocity.magnitude;
            if (_hero == null)
            {
                var motion = speed < .13f ? null : _field.Find("Move") ?? _field.Find("Walk");
                var clip = motion ?? _field.Find("Idle");
                Pose = clip.key;
                float clock = clip == _step ? _phase : _clock;
                float sample = reduced || clip.duration <= 0 ? 0 : Mathf.Repeat(clock, clip.duration);
                if (!reduced && motion != null && clip == _step && _rest != null && speed < .85f)
                {
                    float idle = _rest.duration > 0 ? Mathf.Repeat(_clock, _rest.duration) : 0;
                    float weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.13f, .85f, speed));
                    _field.Blend(_rest, idle, clip, sample, weight, _joints);
                }
                else _field.Sample(clip, sample, _joints);
                if (motion != null && _field.info.id == "Archon")
                    FanWings(9f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.13f, .85f, speed)));
            }
            else
            {
                Pose = speed > 3.9f ? "Run" : speed > .1f ? "Walk" : "Idle";
                string arm = Arm(_held);
                if (arm != null)
                {
                    // Carry the selected weapon on its registered grip. Frame zero is the
                    // relaxed guard. Follow supplies the stride underneath the shoulders.
                    var guard = _hero.Find(arm);
                    _hero.Show(guard, 0);
                    _hero.CarryTravel(_clock, speed, reduced);
                }
                else if (reduced) _hero.Show(_hero.Find("Idle"), 0);
                else _hero.Travel(_clock, speed);
                EaseHeroReturn(now, reduced);
            }
        }

        void ShowDeath(float age, float facing)
        {
            Face(facing);
            if (_hero != null)
            {
                Pose = "Fall"; _hero.Show(_hero.Find(Pose), age);
            }
            else
            {
                var clip = _field.Find("Defeat") ?? _field.Find("Hit") ?? _field.Find("Idle");
                Pose = clip.key;
                _field.Sample(clip, age, _joints);
            }
        }
    }
}
