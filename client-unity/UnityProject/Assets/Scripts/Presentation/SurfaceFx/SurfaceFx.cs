using System;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>
    /// Surface-reactive effects: lingering prints, water and bog ripples and wakes, and surface footstep sounds. Presentation only.
    ///
    /// FAIRNESS: every cue is produced from <see cref="NoteActor"/>, which the actor presenter calls only for actors the server delivered, at
    /// their delivered positions. Nothing is extrapolated for an actor that stopped being delivered; marks already placed simply live
    /// out their lifetime (prints 10 s) and are dimmed by the fog layer like the ground under them.
    ///
    /// SHADER HOOK (ripple positions for a later distortion/reflection pass): <see cref="CopyRipples"/> fills a caller array with the
    /// currently active ripple centres (world space), birth time (same clock as Time.unscaledTime), life, final diameter in world units
    /// and the reaction (Shallow or Bog). Also the shader globals _RhFxNow (clock) and the atlas are public via <see cref="SurfaceFxAtlas"/>.
    /// Debug: ?surfacefx=1 logs every print, ripple and footstep cue to the browser console.
    /// </summary>
    public sealed class SurfaceFx
    {
        public const int TrackSortingOrder = -40, FluidSortingOrder = -39;
        public const float ActorVisualScale = 1.2f, StandardHeight = 1.9f;
        public const int MaxRipples = 64;

        public struct RippleInfo { public Vector2 World; public float Birth, Life, Diameter; public WaterReaction Reaction; }

        public static SurfaceFx Current;
        static readonly System.Collections.Generic.List<SurfaceFx> Live = new System.Collections.Generic.List<SurfaceFx>();
        public static bool DebugLog;
        /// <summary>Test hook: receives each log line instead of (as well as) the console.</summary>
        public static Action<string> LogSink;
        /// <summary>Injectable clocks (seconds, frame stamp) so EditMode tests can step time.</summary>
        public Func<float> Clock = () => Time.unscaledTime;
        public Func<int> FrameStamp = () => Time.frameCount;

        public int PrintsEmitted, RipplesEmitted, StepsRequested, StepsPlayed;
        public FootTracker Tracker { get { return _tracker; } }
        public SurfaceFxMesh Tracks { get { return _tracks; } }
        public SurfaceFxMesh Fluids { get { return _fluids; } }

        readonly Func<float, float, SurfaceKind> _surfaceAt;
        readonly Transform _root;
        readonly FootTracker _tracker = new FootTracker();
        readonly SurfaceFxMesh _tracks, _fluids;
        readonly SurfaceFootsteps _steps;
        readonly Material _material;
        readonly Material _strokeMaterial;
        readonly SurfaceStrokeBatch _strokeTracks, _strokeFluids;
        readonly SurfaceWaves _waves;
        static bool WavesEnabled => AtmosphereQuality.SurfaceRipples && AtmosphereQuality.SurfaceFluidCap > 0
            && AtmosphereQuality.SurfaceGlisten && !AtmosphereQuality.ReducedMotion;
        void Pressure(in FootEvent ev, float weight, Vector2 travel = default)
        {
            if (_waves == null || !WavesEnabled) return;
            // Keep the shape of the print with the toe. Fitted steps push
            // water along actual travel, even on a strafe or backstep.
            Vector2 motion = travel.sqrMagnitude > .01f ? travel.normalized : new Vector2(ev.DirX, ev.DirY);
            _waves.Push(ev.X / 32, ev.Y / 32, motion.x, motion.y, ev.Size, weight);
        }
        readonly RippleInfo[] _ripples = new RippleInfo[MaxRipples];
        int _rippleNext;
        readonly System.Random _rng = new System.Random(77);
        float _localX, _localY; bool _haveLocal;
        float _now;
        bool _hidden;
        static readonly Vector2 SunWorld = -RegionShadowMap.ShadowPerHeight;

        public static SurfaceFx Create(ArenaView arena)
        {
            var root = new GameObject("Surface effects").transform; root.SetParent(arena.transform, false);
            var fx = new SurfaceFx(root, (x, y) => arena.Surfaces.SurfaceAtServer(x, y));
            string url = ""; try { url = Application.absoluteURL ?? ""; } catch (Exception) { }
            DebugLog = url.IndexOf("surfacefx=1", StringComparison.OrdinalIgnoreCase) >= 0;
            Debug.Log("[surfacefx] ready debug=" + DebugLog + " urlLength=" + url.Length);
            Current = fx;
            return fx;
        }

        public SurfaceFx(Transform root, Func<float, float, SurfaceKind> surfaceAt)
        {
            _root = root; _surfaceAt = surfaceAt; Live.Add(this);
            var shader = Resources.Load<Shader>("Shaders/RhSurfaceFx");
            _material = shader != null ? new Material(shader) { name = "SurfaceFx", mainTexture = SurfaceFxAtlas.Texture } : null;
            if (_material == null) _material = new Material(Shader.Find("Sprites/Default")) { mainTexture = SurfaceFxAtlas.Texture };
            _tracks = new SurfaceFxMesh(root, "Prints", SurfaceFxQuality.MaxTracks, _material, TrackSortingOrder);
            _fluids = new SurfaceFxMesh(root, "Ripples and wakes", SurfaceFxQuality.MaxFluids, _material, FluidSortingOrder);
            var strokeShader = Bootstrap.UseSculpture ? Resources.Load<Shader>("Shaders/RhSurfaceStroke") : null;
            if (strokeShader != null && strokeShader.isSupported)
            {
                _waves = new SurfaceWaves(surfaceAt);
                _strokeMaterial = new Material(strokeShader) { name = "Surface relief strokes" };
                _strokeTracks = new SurfaceStrokeBatch(root, _strokeMaterial, 128, TrackSortingOrder, surfaceAt, _tracks);
                _strokeFluids = new SurfaceStrokeBatch(root, _strokeMaterial, 64, FluidSortingOrder, surfaceAt, _fluids);
            }
            UnityEngine.Audio.AudioMixerGroup group = null;
            try { var bank = ShowcaseSoundBank.Load(); if (bank != null) group = AudioDiag.RouteGroup(bank.SfxGroup); } catch (Exception) { }
            _steps = new SurfaceFootsteps(root, VoicePicker.DefaultVoices, group);
            ApplyQuality();
            AtmosphereQuality.Changed += ApplyQuality;
        }

        public void Dispose()
        {
            AtmosphereQuality.Changed -= ApplyQuality; Live.Remove(this);
            if (Current == this) Current = null;
            _waves?.Dispose();
            _tracks.Destroy(); _fluids.Destroy();
            _strokeTracks?.Dispose(); _strokeFluids?.Dispose();
            SurfaceFxMesh.Release(_strokeMaterial);
            SurfaceFxMesh.Release(_material);
            if (_root) SurfaceFxMesh.Release(_root.gameObject);
        }

        void ApplyQuality()
        {
            if (_root == null) { AtmosphereQuality.Changed -= ApplyQuality; return; }   // the arena that owned this was destroyed
            if (!WavesEnabled) _waves?.Clear();
            _tracks.SetCap(AtmosphereQuality.SurfaceTrackCap);
            _fluids.SetCap(AtmosphereQuality.SurfaceRipples ? AtmosphereQuality.SurfaceFluidCap : 0);
            _strokeTracks?.SetLimit(_tracks.Capacity);
            _strokeFluids?.SetLimit(_fluids.Capacity);
            if (_strokeMaterial) _strokeMaterial.SetFloat("_RhGroundMotion", AtmosphereQuality.ReducedMotion ? 0 : 1);
        }

        /// <summary>Hook target: the actor presenter calls this for every delivered actor, every present (and for nothing else).</summary>
        public void Note(uint id, float x, float y, ActorKind kind, bool local, bool dead, float lookHeight, bool walking, float phase, int walkFrames)
            => NoteCore(id, x, y, kind, local, dead, lookHeight, walking, phase, walkFrames, null);

        internal void NoteSculpted(uint id, float x, float y, ActorKind kind, bool local, bool dead,
            float lookHeight, bool walking, float phase, int walkFrames, SculptedFootContacts contacts)
            => NoteCore(id, x, y, kind, local, dead, lookHeight, walking, phase, walkFrames, contacts);

        void NoteCore(uint id, float x, float y, ActorKind kind, bool local, bool dead,
            float lookHeight, bool walking, float phase, int walkFrames, SculptedFootContacts contacts)
        {
            _now = Clock();
            if (local) { _localX = x; _localY = y; _haveLocal = true; }
            var surface = _surfaceAt(x, y);
            var o = new Observation
            {
                Id = id, Local = local, Mob = kind != ActorKind.Player, Alive = !dead, X = x, Y = y,
                Size = Mathf.Clamp(lookHeight * ActorVisualScale / StandardHeight, .6f, 2f),
                Surface = (FxSurface)(byte)surface, PhaseValid = walking && walkFrames >= 2, Phase = phase, WalkFrames = walkFrames,
                Frame = FrameStamp(), Now = _now
            };
            _tracker.ClearEvents();
            _tracker.Observe(o);
            for (int i = 0; i < _tracker.EventCount; i++)
            {
                var ev = _tracker.Events[i];
                // Tracker still times sounds and continuous wakes. A fitted
                // foot produces its own contact, once, on its own material.
                if (contacts != null && ev.Kind == FootEventKind.Print)
                {
                    contacts.RequestStill(ev.Foot);
                    continue;
                }
                if (contacts != null && contacts.SuppressPaws &&
                    (ev.Kind == FootEventKind.Wake || ev.Kind == FootEventKind.Idle)) continue;
                Handle(ev, kind);
            }
            if (contacts == null) return;
            if (!contacts.UsesPaws && SurfaceFxTable.IsWet(o.Surface)) contacts.Wet();
            while (contacts.Take(out var plant))
            {
                var plantSurface = (FxSurface)(byte)_surfaceAt(plant.x, plant.y);
                bool wet = SurfaceFxTable.IsWet(plantSurface);
                if (wet) contacts.Wet();
                float wetness = wet ? 1 : contacts.TakeDryWetness();
                var style = !wet && wetness > 0 ? PrintStyle.Wet : SurfaceFxTable.For(plantSurface).Print;
                if (!wet && style == PrintStyle.None) continue;
                var ev = new FootEvent { Kind = FootEventKind.Print, Id = id, Local = local,
                    Mob = kind != ActorKind.Player, X = plant.x, Y = plant.y, DirX = plant.dx,
                    DirY = plant.dy, Foot = plant.side, Surface = plantSurface, Style = style,
                    Wetness = wetness, Size = o.Size };
                Print(ev, kind, plant.shape, plant.length, plant.width, plant.travel);
            }
        }

        void Handle(in FootEvent ev, ActorKind kind)
        {
            switch (ev.Kind)
            {
                case FootEventKind.Print: Print(ev, kind); break;
                case FootEventKind.Step: Step(ev, kind); break;
                case FootEventKind.Wake: Wake(ev, kind); break;
                case FootEventKind.Idle: Idle(ev, kind); break;
            }
        }

        // ---- geometry helpers: server units to world, vectors in tiles to world (ground squash) ----
        static Vector2 Ground(float sx, float sy) { return new Vector2(sx * ArenaView.Scale, -sy * ArenaView.Scale * ArenaView.GroundSquash); }
        static Vector2 Vec(float tx, float ty) { return new Vector2(tx, -ty * ArenaView.GroundSquash); }
        static Color32 Col(float r, float g, float b, float a) { return new Color32((byte)(r * 255), (byte)(g * 255), (byte)(b * 255), (byte)(Mathf.Clamp01(a) * 255)); }
        void LogLine(string s) { if (DebugLog) Debug.Log("[surfacefx] " + s); var sink = LogSink; if (sink != null) sink(s); }
        float Rnd() { return (float)_rng.NextDouble(); }

        // ---- prints ----
        void Print(in FootEvent ev, ActorKind kind, PawShape shape = PawShape.Boot, float pawLength = 0, float pawWidth = 0, Vector2 travel = default)
        {
            var sf = (SurfaceKind)(byte)ev.Surface;
            if (SurfaceFxTable.IsWet(ev.Surface))
            {
                if (shape != PawShape.Boot)
                {
                    Wade(ev, kind, shape, pawLength, pawWidth, travel);
                    return;
                }
                if (AtmosphereQuality.SurfaceRipples) Footfall(ev, kind, travel);
                else if (_strokeTracks != null && _strokeTracks.StillPrint(Ground(ev.X, ev.Y),
                    new Vector2(ev.DirX, ev.DirY), ev.Size, sf, _now, ev.Foot == 1, travel))
                    PrintsEmitted++;
                return;
            }
            if (_tracks.Capacity == 0 || ev.Style == PrintStyle.None) return;
            Vector2 c = Ground(ev.X, ev.Y), d = new Vector2(ev.DirX, ev.DirY), sd = new Vector2(-d.y, d.x);
            float s = ev.Size, len = .9f * s, wid = .66f * s;
            int cell = SurfaceFxAtlas.Foot; float style = 0, life = TrackLife.Lifetime, fade = TrackLife.FadeSeconds;
            Color32 col; bool mirror = ev.Foot == 1;
            switch (ev.Style)
            {
                case PrintStyle.Sand: col = Col(.20f, .12f, .06f, .92f); style = 1; break;
                case PrintStyle.Snow: col = Col(.30f, .40f, .62f, .95f); style = 2; wid = .74f * s; break;
                case PrintStyle.Mud: col = Col(.05f, .035f, .025f, .88f); style = 3; break;
                case PrintStyle.Grass: col = Col(.07f, .14f, .04f, .5f); cell = SurfaceFxAtlas.GrassTrail; len = 1.7f * s; wid = .5f * s; mirror = false; break;
                case PrintStyle.Ash:
                    cell = SurfaceFxAtlas.Scuff; len = .9f * s; wid = .7f * s; mirror = false;
                    col = ev.Surface == FxSurface.Ember ? Col(.05f, .04f, .04f, .7f) : Col(.66f, .63f, .6f, .5f); break;
                case PrintStyle.Wet: col = Col(.04f, .06f, .08f, .75f * ev.Wetness); style = 3; life = 3.2f; fade = 1.6f; break;
                default: return;
            }
            if (shape != PawShape.Boot && _strokeTracks != null)
            {
                // A rejected fit, mixed surface or full ledger is deliberately
                // dropped. Never substitute a boot when a fitted batch rejects.
                if (!_strokeTracks.Paw(c, d, pawLength, pawWidth, shape, ev.Style,
                    sf, col, _now, life, fade, ev.Foot == 1, travel)) return;
                PrintsEmitted++;
                LogLine("paw surface=" + sf + " shape=" + shape + " actor=" + Kind(ev));
                return;
            }
            // No sculpted stroke shader: retain the original atlas fallback.
            Vector2 u = Vec(sd.x, sd.y) * wid, v = Vec(d.x, d.y) * len;
            var r = SurfaceFxAtlas.Rect(cell); if (mirror) { float t = r.x; r.x = r.z; r.z = t; }
            bool nativePrint = _strokeTracks != null && _strokeTracks.Print(c, d, len, wid, ev.Style, sf, col, _now, life, fade, ev.Foot == 1, travel);
            if (!nativePrint) _tracks.Add(c, u, v, r, col, _now, life, fade, 1f, 1f, style, SunWorld);
            // One brief, low-contrast dry-brush drag behind the local foot.
            // Preserve the original print, surface and track budget. Reduced
            // motion and classic mode retain the original presentation.
            if (!nativePrint && Bootstrap.UseSculpture && ev.Local && !AtmosphereQuality.ReducedMotion &&
                (ev.Style == PrintStyle.Snow || ev.Style == PrintStyle.Sand || ev.Style == PrintStyle.Mud))
            {
                Color32 slip = ev.Style == PrintStyle.Snow ? Col(.55f, .66f, .79f, .44f) :
                    ev.Style == PrintStyle.Sand ? Col(.38f, .25f, .13f, .39f) : Col(.22f, .15f, .10f, .35f);
                Vector2 behind = c - Vec(d.x, d.y) * (.57f * s);
                _tracks.Add(behind, u * .53f, Vec(d.x, d.y) * (.72f * s),
                    SurfaceFxAtlas.Rect(SurfaceFxAtlas.Scuff), slip, _now, .85f, .42f, 1f, 1f, style, SunWorld);
            }
            PrintsEmitted++;
            LogLine("print surface=" + sf + " style=" + ev.Style + " actor=" + Kind(ev) + " foot=" + ev.Foot + " at=" + (int)ev.X + "," + (int)ev.Y);
        }

        // ---- water and bog ----
        void Ring(Vector2 c, int cell, Color32 col, float birth, WaterSpec spec, float extentTiles, float sizeScale,
            WaterReaction reaction, float style = 0, Vector2 axis = default, bool right = false)
        {
            if (_fluids.Capacity == 0) return;
            Vector2 u = Vec(extentTiles, 0), v = Vec(0, extentTiles);
            var scaled = spec;
            scaled.SizeFrom *= sizeScale; scaled.SizeTo *= sizeScale;
            bool primary = cell == SurfaceFxAtlas.RingThin || cell == SurfaceFxAtlas.RingThick;
            bool nativeRing = _strokeFluids != null && (primary
                ? _strokeFluids.Ring(c, extentTiles, reaction, col, birth, scaled)
                : _strokeFluids.Accent(c, extentTiles, reaction, cell, col, birth, scaled, axis, right));
            if (!nativeRing) _fluids.Add(c, u, v, SurfaceFxAtlas.Rect(cell), col, birth, spec.Life, spec.Life * .85f, spec.SizeFrom * sizeScale, spec.SizeTo * sizeScale, style, SunWorld);
            var info = new RippleInfo { World = c, Birth = birth, Life = spec.Life, Diameter = extentTiles * spec.SizeTo * sizeScale * .82f, Reaction = reaction };
            if (cell == SurfaceFxAtlas.RingThin || cell == SurfaceFxAtlas.RingThick) { _ripples[_rippleNext] = info; _rippleNext = (_rippleNext + 1) % MaxRipples; }
        }

        // One mark under the posed limb. The wash and its two travelling
        // rims share one slot, including when two feet arrive together.
        void Wade(in FootEvent ev, ActorKind kind, PawShape shape, float length, float width, Vector2 travel)
        {
            bool animate = AtmosphereQuality.SurfaceRipples && !AtmosphereQuality.ReducedMotion;
            var batch = animate ? _strokeFluids : _strokeTracks;
            if (batch == null) return;
            bool bog = ev.Surface == FxSurface.Bog;
            var p = Ground(ev.X, ev.Y);
            float life = animate ? (bog ? .81f : .55f) : .67f;
            var pigment = bog ? new Color32(13, 29, 23, 215) : new Color32(7, 35, 58, 208);
            if (!batch.Paw(p, new Vector2(ev.DirX, ev.DirY), length, width, shape, PrintStyle.Wet,
                (SurfaceKind)(byte)ev.Surface, pigment, _now, life, life * .77f, ev.Foot == 1, travel)) return;
            if (animate)
            {
                Pressure(ev, Mathf.Clamp(.59f * (length + width), .22f, .85f), travel);
                _ripples[_rippleNext] = new RippleInfo { World = p, Birth = _now, Life = life,
                    Diameter = Mathf.Max(length, width), Reaction = bog ? WaterReaction.Bog : WaterReaction.Shallow };
                _rippleNext = (_rippleNext + 1) % MaxRipples;
                RipplesEmitted++;
            }
            else PrintsEmitted++;
            LogLine((animate ? "ripple surface=" : "paw surface=") + ev.Surface + " shape=" + shape + " actor=" + Kind(ev));
        }

        void Footfall(in FootEvent ev, ActorKind kind, Vector2 travel)
        {
            Pressure(ev, 1f, travel);
            var reaction = ev.Surface == FxSurface.Bog ? WaterReaction.Bog : WaterReaction.Shallow;
            Vector2 c = Ground(ev.X, ev.Y); float s = ev.Size;
            if (reaction == WaterReaction.Shallow)
            {
                var spec = WaterFxModel.Ring(reaction);
                Ring(c, SurfaceFxAtlas.RingThin, Col(.86f, .97f, .95f, spec.Alpha), _now, spec, 1.6f * s, 1f, reaction);
                var inner = spec; inner.Life = .8f; inner.SizeTo *= .65f;
                Ring(c, SurfaceFxAtlas.RingThin, Col(.86f, .97f, .95f, spec.Alpha * .8f), _now + .09f, inner, 1.6f * s, 1f, reaction);
                float a = Rnd() * Mathf.PI * 2f; Vector2 sd = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var sp = new WaterSpec { Life = .5f, SizeFrom = .55f, SizeTo = 1.25f, Alpha = .6f };
                Ring(c, SurfaceFxAtlas.Splash, Col(.92f, 1f, 1f, sp.Alpha), _now, sp, .9f * s, 1f, reaction,
                    axis: new Vector2(ev.DirX, ev.DirY), right: ev.Foot == 1);
            }
            else
            {
                var spec = WaterFxModel.Ring(reaction);
                Ring(c, SurfaceFxAtlas.RingThick, Col(.17f, .21f, .07f, spec.Alpha), _now, spec, 1.6f * s, 1f, reaction);
                var glow = new WaterSpec { Life = .9f, SizeFrom = .5f, SizeTo = 1.1f, Alpha = .3f };
                Ring(c, SurfaceFxAtlas.Glow, Col(.62f, .78f, .22f, glow.Alpha), _now, glow, 1.4f * s, 1f, reaction, 5,
                    new Vector2(ev.DirX, ev.DirY), ev.Foot == 1);
                for (int i = 0; i < 2; i++)
                {
                    var bub = new WaterSpec { Life = .9f + Rnd() * .4f, SizeFrom = .3f, SizeTo = 1f, Alpha = .55f };
                    Vector2 off = Vec((Rnd() - .5f) * .7f * s, (Rnd() - .5f) * .5f * s);
                    Ring(c + off, SurfaceFxAtlas.Bubble, Col(.62f, .72f, .36f, bub.Alpha), _now + .1f + Rnd() * .25f, bub, .34f * s, 1f, reaction);
                }
            }
            RipplesEmitted++;
            LogLine("ripple surface=" + ev.Surface + " reaction=" + reaction + " actor=" + Kind(ev));
        }

        void Wake(in FootEvent ev, ActorKind kind)
        {
            if (!AtmosphereQuality.SurfaceRipples) return;
            var reaction = ev.Surface == FxSurface.Bog ? WaterReaction.Bog : WaterReaction.Shallow;
            Vector2 c = Ground(ev.X, ev.Y), d = new Vector2(ev.DirX, ev.DirY); float s = ev.Size;
            Pressure(ev, .16f);
            var spec = WaterFxModel.Wake(reaction);
            Color32 strokeColor = reaction == WaterReaction.Shallow ? Col(.84f, .96f, .94f, spec.Alpha) : Col(.12f, .15f, .06f, spec.Alpha);
            bool nativeWake = _strokeFluids != null && _strokeFluids.Wake(c, d, s, reaction, strokeColor, _now, spec);
            if (!nativeWake)
            {
                if (reaction == WaterReaction.Shallow)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float ang = side * 25f * Mathf.Deg2Rad; float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                        Vector2 back = new Vector2(-d.x, -d.y); Vector2 arm = new Vector2(back.x * ca - back.y * sa, back.x * sa + back.y * ca);
                        Vector2 armSide = new Vector2(-arm.y, arm.x);
                        float len = 1.1f * s;
                        Vector2 mid = c + Vec(arm.x, arm.y) * (len * .5f);
                        _fluids.Add(mid, Vec(armSide.x, armSide.y) * (.5f * s), Vec(arm.x, arm.y) * len, SurfaceFxAtlas.Rect(SurfaceFxAtlas.Streak), Col(.84f, .96f, .94f, spec.Alpha), _now, spec.Life, spec.Life * .8f, spec.SizeFrom, spec.SizeTo, 0, SunWorld);
                    }
                    var dist = new WaterSpec { Life = 1.6f, SizeFrom = .6f, SizeTo = 1.2f, Alpha = .16f };
                    Ring(c, SurfaceFxAtlas.Smudge, Col(.55f, .75f, .75f, dist.Alpha), _now, dist, 1.1f * s, 1f, reaction);
                }
                else
                {
                    Vector2 side = new Vector2(-d.y, d.x);
                    Vector2 mid = c + Vec(-d.x, -d.y) * (.45f * s);
                    _fluids.Add(mid, Vec(side.x, side.y) * (.55f * s), Vec(d.x, d.y) * (1.1f * s), SurfaceFxAtlas.Rect(SurfaceFxAtlas.Trough), Col(.12f, .15f, .06f, spec.Alpha), _now, spec.Life, spec.Life * .8f, spec.SizeFrom, spec.SizeTo, 0, SunWorld);
                }
            }
            RipplesEmitted++;
            LogLine("wake surface=" + ev.Surface + " reaction=" + reaction + " actor=" + Kind(ev));
        }

        void Idle(in FootEvent ev, ActorKind kind)
        {
            if (!AtmosphereQuality.SurfaceRipples) return;
            var reaction = ev.Surface == FxSurface.Bog ? WaterReaction.Bog : WaterReaction.Shallow;
            Vector2 c = Ground(ev.X, ev.Y); float s = ev.Size;
            if (reaction == WaterReaction.Shallow)
            {
                var spec = new WaterSpec { Life = 1.7f, SizeFrom = .2f, SizeTo = .85f, Alpha = .34f };
                Ring(c, SurfaceFxAtlas.RingThin, Col(.86f, .97f, .95f, spec.Alpha), _now, spec, 1.6f * s, 1f, reaction);
            }
            else
            {
                var spec = new WaterSpec { Life = 2.8f, SizeFrom = .25f, SizeTo = .55f, Alpha = .5f };
                Ring(c, SurfaceFxAtlas.RingThick, Col(.17f, .21f, .07f, spec.Alpha), _now, spec, 1.6f * s, 1f, reaction);
                var bub = new WaterSpec { Life = 1.1f, SizeFrom = .3f, SizeTo = 1f, Alpha = .5f };
                Ring(c + Vec((Rnd() - .5f) * .5f, (Rnd() - .5f) * .3f), SurfaceFxAtlas.Bubble, Col(.62f, .72f, .36f, bub.Alpha), _now, bub, .34f * s, 1f, reaction);
            }
            RipplesEmitted++;
            LogLine("idle-ring surface=" + ev.Surface + " reaction=" + reaction + " actor=" + Kind(ev));
        }

        // ---- sound ----
        void Step(in FootEvent ev, ActorKind kind)
        {
            if (!AtmosphereQuality.SurfaceFootsteps || AudioDiag.Isolate) return;
            var sound = SurfaceFxTable.For(ev.Surface).Sound;
            if (sound == StepSound.None) return;
            float dist = 0f;
            if (!ev.Local)
            {
                if (!_haveLocal) return;
                float dx = ev.X - _localX, dy = ev.Y - _localY; dist = Mathf.Sqrt(dx * dx + dy * dy) / 32f;
            }
            float screenX = 0f; var cam = Camera.main;
            if (cam != null && cam.orthographic && !ev.Local)
            {
                float halfW = cam.orthographicSize * cam.aspect; screenX = halfW > .01f ? (Ground(ev.X, ev.Y).x - cam.transform.position.x) / halfW : 0f;
            }
            if (!FootstepVoicing.Plan(ev.Local, ev.Mob, dist, screenX, out float gain, out float pan)) return;
            StepsRequested++;
            float sfx = ShowcaseSettings.Current != null ? ShowcaseSettings.Current.SfxVolume : .85f;
            int voice = AtmosphereQuality.Audio ? _steps.Play(sound, gain, pan, dist, sfx, _now) : -1;
            if (voice >= 0) StepsPlayed++;
            LogLine("step surface=" + ev.Surface + " sound=" + sound + " actor=" + Kind(ev) + " at=" + (int)ev.X + "," + (int)ev.Y + " dist=" + dist.ToString("0.0") + " gain=" + gain.ToString("0.00") + " voice=" + voice);
        }

        /// <summary>Debug/probe only: plays one footstep clip through the normal voice path (no cue, no print).</summary>
        public static int AuditionLive(StepSound sound, float gain)
        {
            for (int i = Live.Count - 1; i >= 0; i--) if (Live[i]._root != null && Live[i]._root.gameObject.activeInHierarchy) return Live[i].Audition(sound, gain);
            return -1;
        }
        public int Audition(StepSound sound, float gain)
        {
            float sfx = ShowcaseSettings.Current != null ? ShowcaseSettings.Current.SfxVolume : .85f;
            int voice = AtmosphereQuality.Audio ? _steps.Play(sound, gain, 0f, 0f, sfx, Clock()) : -1;
            AudioDiag.Line("audition step sound=" + sound + " gain=" + gain.ToString("0.00") + " voice=" + voice);
            return voice;
        }

        static string Kind(in FootEvent ev) { return ev.Local ? "Local" : ev.Mob ? "Mob" : "Player"; }

        /// <summary>Active ripple centres for a later shader pass. Returns how many were written to <paramref name="dest"/>.</summary>
        public int CopyRipples(RippleInfo[] dest)
        {
            int n = 0;
            for (int i = 0; i < MaxRipples && n < dest.Length; i++)
            { var r = _ripples[i]; if (r.Life > 0f && _now < r.Birth + r.Life) dest[n++] = r; }
            return n;
        }

        float _nextCensus, _nextBeat;
        /// <summary>Debug only (?surfacefx=1): logs the local player's position and the nearest interior tile of each surface, so automated runs can steer to it.</summary>
        void Census()
        {
            if (!DebugLog || !_haveLocal || _now < _nextCensus) return;
            _nextCensus = _now + 6f;
            try { CensusNow(); } catch (Exception e) { LogLine("census failed: " + e.Message); }
        }
        void CensusNow()
        {
            var best = new float[16]; var bx = new int[16]; var by = new int[16];
            for (int i = 0; i < best.Length; i++) best[i] = float.MaxValue;
            int ltx = (int)(_localX / 32f), lty = (int)(_localY / 32f);
            for (int ty = 0; ty < 200; ty++) for (int tx = 0; tx < 200; tx++)
            {
                int k = (int)_surfaceAt(tx * 32f + 16f, ty * 32f + 16f); if (k <= 0 || k >= 16) continue;
                // interior only: every tile within 3 of it is the same surface, so a run through it stays on that surface for a while
                bool inside = true;
                for (int oy = -3; oy <= 3 && inside; oy += 3) for (int ox = -3; ox <= 3 && inside; ox += 3) if ((int)_surfaceAt((tx + ox) * 32f + 16f, (ty + oy) * 32f + 16f) != k) inside = false;
                if (!inside) continue;
                float d = (tx - ltx) * (tx - ltx) + (ty - lty) * (ty - lty); if (d < best[k]) { best[k] = d; bx[k] = tx; by[k] = ty; }
            }
            var sb = new System.Text.StringBuilder("census local=" + (int)_localX + "," + (int)_localY + " under=" + _surfaceAt(_localX, _localY));
            for (int k = 1; k < 16; k++) if (best[k] < float.MaxValue) sb.Append(' ').Append((SurfaceKind)k).Append("=tile(").Append(bx[k]).Append(',').Append(by[k]).Append(")d").Append((int)Mathf.Sqrt(best[k]));
            LogLine(sb.ToString());
        }

        /// <summary>Once per frame, after the actors were presented: updates the shader clock and rebuilds the visible batches.</summary>
        public void Tick(float dt)
        {
            _now = Clock();
            Shader.SetGlobalFloat("_RhFxNow", _now);
            Shader.SetGlobalFloat("_RhFxGlisten", AtmosphereQuality.SurfaceGlisten ? 1f : 0f);
            var cam = Camera.main; Vector4 view = default; bool cull = false;
            if (cam != null && cam.orthographic)
            {
                float h = cam.orthographicSize + 1.5f, w = cam.orthographicSize * cam.aspect + 1.5f; var p = cam.transform.position;
                view = new Vector4(p.x - w, p.y - h, p.x + w, p.y + h); cull = true;
            }
            if (_waves != null)
            {
                if (!WavesEnabled) _waves.Clear();
                else if (_haveLocal || cull)
                    _waves.Tick(dt, _haveLocal ? _localX / 32 : cam.transform.position.x,
                        _haveLocal ? _localY / 32 : -cam.transform.position.y / ArenaView.GroundSquash);
                else _waves.Clear();
            }
            _tracks.Flush(_now, view, cull);
            _fluids.Flush(_now, view, cull);
            _strokeTracks?.Flush(_now, view, cull);
            _strokeFluids?.Flush(_now, view, cull);
            if (DebugLog && _now >= _nextBeat) { _nextBeat = _now + 5f; LogLine("beat prints=" + PrintsEmitted + " drawn=" + _tracks.LastDrawn + " cap=" + _tracks.Capacity + " recycled=" + _tracks.Recycled + " ripples=" + RipplesEmitted + " fluidsDrawn=" + _fluids.LastDrawn + " steps=" + StepsPlayed + "/" + StepsRequested + " walkers=" + _tracker.WalkerCount); }
            Census();
        }

        /// <summary>Drops every mark and tracker state (a new match or a clock cut).</summary>
        public void Reset() { _waves?.Clear(); _tracker.Reset(); _tracks.Clear(); _fluids.Clear(); _strokeTracks?.Clear(); _strokeFluids?.Clear(); Array.Clear(_ripples, 0, _ripples.Length); _haveLocal = false; }
    }
}
