using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using Motion = Roguehalla.Client.QuestCarving.Motion;

namespace Roguehalla.Client
{
    /// <summary>Shows articulated signs at visible, delivered sites and a short receipt beside the owner.</summary>
    internal sealed partial class FieldObjects
    {
        // The location and the object are separate facts. A sign may point at a
        // tower or a delivery contact. It must never create a pickable item.
        readonly Dictionary<string, QuestCarving> _carvings = new Dictionary<string, QuestCarving>();
        readonly Dictionary<(QuestHandle handle, float x, float y), Vector3> _carved =
            new Dictionary<(QuestHandle, float, float), Vector3>();
        internal List<InterpActor> QuestContacts;
        Mesh _archer;
        bool _triedArcher;

        internal Mesh BarrowArcher(FieldRig.Index rig)
        {
            if (_triedArcher) return _archer;
            _triedArcher = true;
            _archer = QuestCarving.BarrowArcher(rig);
            if (_archer) _book.Add(_archer.name, _archer);
            return _archer;
        }

        float _centreDip = 2.44f;

        // Let a centred stand and its caption fit between the owner's feet
        // and the first-run controls reminder on shallow viewports.
        internal void FitQuestViewport(int height)
        {
            _centreDip = height > 0 ? Mathf.Lerp(2.1f, 2.44f, Mathf.InverseLerp(400, 540, height)) : 2.44f;
        }

        QuestView _lastJournal;
        object _journalWelcome;
        uint _journalViewer, _journalEpoch;
        Vector3? _ownerFeet;
        QuestHandle _newStep;
        float _stepAt, _awardAt;
        int _award = -1;
        const float Rise = .16f, Hold = .4f, Finish = .7f;
        static readonly Quaternion ReadingAngle = Quaternion.Euler(-27, 13, 0);

        internal void QuestOwner(uint epoch, Vector3? feet)
        {
            if (_journalWelcome != Welcome || _journalViewer != Viewer || _journalEpoch != epoch || !feet.HasValue)
                ForgetQuestMotion();
            _journalWelcome = Welcome;
            _journalViewer = Viewer;
            _journalEpoch = epoch;
            _ownerFeet = feet;
        }

        internal void ForgetQuestMotion()
        {
            _lastJournal = null;
            _newStep = default;
            _award = -1;
            _carved.Clear();
        }

        internal bool TrySign(QuestHandle handle, float x, float y, out Vector3 stand) =>
            _carved.TryGetValue((handle, x, y), out stand);

        QuestCarving FormFor(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (!_carvings.TryGetValue(key, out var form))
            {
                form = QuestCarving.Build(_book, key);
                if (form != null) _carvings.Add(key, form);
            }
            return form;
        }

        public void QuestSites(QuestView view)
        {
            _carved.Clear();
            if (view?.Available != true)
            {
                ForgetQuestMotion();
                return;
            }
            bool changed = _lastJournal != null && !ReferenceEquals(_lastJournal, view);
            bool showingAward = DrawAward();
            if (changed && _newStep.IsValid)
            {
                var current = QuestPresentation.FindRow(view, _newStep);
                var prior = QuestPresentation.FindRow(_lastJournal, _newStep);
                if (current == null || !current.OwnerAccepted || current.OwnerCompleted || current.Def != prior?.Def)
                    _newStep = default;
            }
            for (int i = 0; i < view.Rows.Count; i++)
            {
                var row = view.Rows[i];
                if (row.State != QuestRowState.Open || !row.OwnerAccepted || row.OwnerCompleted ||
                    !QuestPresentation.IsBoardRow(row)) continue;
                if (changed && _ownerFeet.HasValue && !showingAward)
                {
                    var prior = QuestPresentation.FindRow(_lastJournal, row.Handle);
                    if (prior != null && prior.Def == row.Def && (!prior.OwnerAccepted ||
                        row.OwnerReady && !prior.OwnerReady || NewDelivery(prior, row) ||
                        row.OwnerProgress > prior.OwnerProgress && QuestTracker.DwellSeconds(row.Def) == 0))
                    {
                        _newStep = row.Handle;
                        _stepAt = _clock;
                    }
                }
                var direction = QuestDirection.Read(view, row);
                bool placed = false;
                if (direction.HasPoint)
                {
                    placed = Site(row, (float)direction.X, (float)direction.Y, true);
                    for (int j = 0; j < view.Objectives.Count; j++)
                    {
                        var o = view.Objectives[j];
                        if (!o.Quest.Equals(row.Handle) || o.X == direction.X && o.Y == direction.Y) continue;
                        Site(row, (float)o.X, (float)o.Y, false);
                    }
                }
                if (!_newStep.Equals(row.Handle) || !_ownerFeet.HasValue || showingAward) continue;
                float age = _clock - _stepAt;
                if (age < 0 || age >= Finish || placed)
                {
                    _newStep = default;
                    continue;
                }
                // A short personal echo when the next site is off screen or undisclosed.
                // It follows the owner and provides no bearing to a hidden target.
                var form = FormFor(QuestCarving.Illustration(row));
                if (form == null) continue;
                Gesture(age, out var offset, out var rotation, out float cover);
                var at = _ownerFeet.Value + offset;
                if (!Outside(at)) Carve(form, at, rotation, 1f, 28120, row, cover, age);
            }
            _lastJournal = view;
        }

        // Choosing a standard and lifting a parcel or crown don't increment a
        // counter. Use the delivered transition, never a key press or a timer.
        static bool NewDelivery(QuestRowView prior, QuestRowView row) =>
            prior.Objective != row.Objective && prior.Objective != "Wait for gates to reopen" && (row.Def, row.Objective) switch
            {
                ("smugglers_run", "Bring parcel to Gallows") or
                ("the_burning_crown", "Bring crown to Scorch") or
                ("two_banners", "Take flag to rival outpost" or "Take the rival banner" or "Bring flag to Gallows") or
                ("gatecrasher", "Hit two different foes") => true,
                _ => false
            };

        bool Site(QuestRowView row, float x, float y, bool primary)
        {
            var at = ArenaView.WorldPoint(x, y);
            if (Outside(at) || _visible != null && !_visible(x, y)) return false;
            var form = FormFor(primary ? QuestCarving.Illustration(row) : QuestCarving.Secondary(row.Def));
            if (form == null) return false;
            int order = Order(y) + 12;
            float scale = primary ? 1.1f : .77f;
            bool occupied = row.OwnerReady || row.Def is "the_warden" or "elite_slayer" or "rime_hunt" or
                "the_burning_crown" or "two_banners" or "feed_or_hunt" or "a_bone_to_pick" or "bounty_hunter"
                or "stay_a_while" or "a_cruel_joke" or "hold_the_fort";
            // Ground contact stays on the point. Lift the moving sign to the side
            // of a body, keeping action telegraphs, nameplates and feet uncovered.
            float clearance = occupied ? 1 : _ownerFeet.HasValue
                ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.85f, 2.35f, Vector3.Distance(_ownerFeet.Value, at))) : 0;
            if (primary) Focus(at, order, 1.12f);
            // When the owner approaches from the right, put the sign on
            // the far side of the contact. Keep the focus ring on the site.
            // Slide below the contact as the player crosses its centreline.
            float delta = _ownerFeet.HasValue ? _ownerFeet.Value.x - at.x : -1;
            // Leave a clear approach from below when looking straight up
            // at a ranged target. Avoid sliding the marker over the owner.
            float below = _ownerFeet.HasValue ? Mathf.InverseLerp(.5f, 1.5f, at.y - _ownerFeet.Value.y) : 0f;
            float side = Mathf.SmoothStep(1, -1, Mathf.InverseLerp(-1, 1, delta - below));
            float dip = (1 - side * side) * _centreDip;
            var rest = at + new Vector3(1.62f * side * clearance, .32f + (.21f - dip) * clearance, 0);
            if (occupied && primary && Mathf.Abs(side) > .01f)
                rest.x += side * ClearNeighbour(rest);
            Carve(form, rest, ReadingAngle, scale, order, row, 1, Finish, primary ? 0 : .71f);
            // Keep lettering with the foot of the sign, away from its moving
            // part. The map and the ground ring use the exact site above.
            _carved[(row.Handle, x, y)] = rest;
            return true;
        }

        // A neighbouring camp guard and its status strip can cover a sign
        // even when the target itself is clear. Use only the currently
        // presented bodies. No names or coordinates survive a visibility cut.
        float ClearNeighbour(Vector3 sign)
        {
            if (QuestContacts == null) return 0;
            float room = 0;
            for (int i = 0; i < QuestContacts.Count; i++)
            {
                var a = QuestContacts[i];
                if (a.Status != ActorStatus.Alive || a.Kind != ActorKind.RegionalMob) continue;
                var d = ArenaView.WorldPoint(a.X, a.Y) - sign;
                if (Mathf.Abs(d.x) >= 1.5f || d.y < -2.8f || d.y > 1.3f) continue;
                if (_visible != null && !_visible(a.X, a.Y)) continue;
                float proximity = 1f - Mathf.SmoothStep(0, 1, Mathf.Abs(d.x) / 1.5f);
                float vertical = Mathf.Clamp01(Mathf.Min(d.y + 2.8f, 1.3f - d.y));
                room = Mathf.Max(room, 1.95f * proximity * vertical);
            }
            return room;
        }

        void Carve(QuestCarving form, Vector3 at, Quaternion root, float size, int order, QuestRowView row,
            float cover, float age, float phase = 0)
        {
            float t = _calm ? 0 : _clock + phase;
            float swing = Mathf.Sin(3.2f * t);
            float roll = 0, yaw = 0, lift = 0, growth = 1;
            var joint = form.Joint;
            switch (form.Movement)
            {
                case Motion.Rock: roll = 16 * swing; yaw = 8 * swing; break;
                case Motion.Turn: yaw = 94 * t; break;
                case Motion.Orbit: roll = 63 * t; break;
                case Motion.Wave: yaw = 22 * swing; roll = 4 * swing; break;
                case Motion.Balance: roll = 15 * Mathf.Sin(2.4f * t); break;
                case Motion.Bell: roll = 18 * swing; lift = .028f * swing; break;
                case Motion.Breathe: growth = 1 + .11f * swing; lift = .075f * swing; break;
                case Motion.Flame:
                    growth = 1 + .1f * Mathf.Sin(6 * t);
                    roll = 11 * Mathf.Sin(4 * t) + 4 * Mathf.Sin(9 * t);
                    yaw = 19 * swing;
                    break;
                case Motion.Gate:
                    float raised = Mathf.Min(row.OwnerProgress, 2);
                    if (!_calm && raised > 0) raised -= 1 - Mathf.SmoothStep(0, 1, age / Hold);
                    // The grille slides into the lintel in two equal steps.
                    lift = .102f * raised + .018f * swing;
                    break;
                default: yaw = 22 * swing; lift = .095f * swing; break;
            }
            // Whole elapsed seconds come from the running attempt. Leave the
            // flag and lotus at their last confirmed height during a pause.
            int seconds = QuestTracker.DwellSeconds(row.Def);
            float held = seconds > 0 ? Mathf.Clamp01((float)row.OwnerProgress / seconds) : 0;
            // Keep the pennant on its pole and the lotus below the monk's eyes.
            if (row.Def == "hold_the_fort") lift += .205f * held - .17f;
            if (row.Def == "stay_a_while") lift += .155f * held;
            var offset = root * (joint + Vector3.up * lift) * size;
            Place(form.Stand, at, root, size, order, 1.06f, .1f, cover, layer: Air);
            Place(form.Token, at + offset, root * Quaternion.Euler(0, yaw, roll), size * growth, order + 1,
                1.12f, .31f + .32f * held + .07f * swing, cover, layer: Air, pivotY: offset.y);
        }

        void Gesture(float age, out Vector3 offset, out Quaternion rotation, out float cover)
        {
            float up = _calm ? 1 : 1 - Mathf.Pow(1 - Mathf.Clamp01(age / Rise), 3);
            float down = _calm ? 0 : Mathf.SmoothStep(0, 1, (age - Hold) / (Finish - Hold));
            offset = new Vector3(.86f + .94f * up - .48f * down, .19f + .68f * up - .35f * down, 0);
            rotation = ReadingAngle * Quaternion.Euler(0, (1 - up) * -61, (1 - up) * 14 - 9 * down);
            // Keep the silhouette in place in reduced motion. A short fade
            // carries confirmation without a sudden flash or a rocking prop.
            cover = _calm ? Mathf.Clamp01(age / Rise) * Mathf.Clamp01((Finish - age) / .2f) : up * (1 - down);
        }

        // Only the reliable owner notice says a grant happened. A row also
        // disappears on abandonment or expiry, neither of which should celebrate.
        internal void AwardNotice(string text, float clock)
        {
            const string prefix = "Reward received: ";
            if (string.IsNullOrEmpty(text) || !text.StartsWith(prefix, System.StringComparison.Ordinal)) return;
            int found = -1;
            if (text == "Reward received: BlindRage and StillMind") found = Rewards.Length;
            else for (byte i = 0; i < Rewards.Length; i++)
            {
                var name = QuestPresentation.RewardName(i);
                if (text.Length == name.Length + prefix.Length &&
                    string.CompareOrdinal(text, prefix.Length, name, 0, name.Length) == 0) { found = i; break; }
            }
            if (found < 0) return;
            _newStep = default;
            _award = found;
            _awardAt = clock;
        }

        bool DrawAward()
        {
            if (_award < 0 || !_ownerFeet.HasValue) return false;
            float age = _clock - _awardAt;
            if (age < 0 || age >= Finish) { _award = -1; return false; }
            if (_award == Rewards.Length)
            {
                Seal(21, age, 0, 1.54f);
                float second = _calm || age >= Hold ? age : (age - .05f) * Hold / (Hold - .05f);
                Seal(22, second, 1.14f, 1.54f);
            }
            else Seal(_award, age, 0, 1.87f);
            return true;
        }

        void Seal(int reward, float age, float spacing, float size)
        {
            if (age < 0) return;
            Gesture(age, out var offset, out var rotation, out var cover);
            // Leave room for the nearby interaction label, including a cannon
            // parked beside a turn-in. Both seals belong to the same grant.
            var at = _ownerFeet.Value + offset + new Vector3((_calm ? 1.15f : .62f + .53f * cover) + spacing, .08f, 0);
            if (Outside(at)) return;
            var grant = QuestCarving.Grant(_book, reward);
            // The original seals lie flat. The new freestanding grants face
            // the camera and need only a slight tilt to reveal their depth.
            rotation *= Quaternion.Euler(grant == null ? -46 : 14, 0, 0);
            Place(grant ?? Rewards[reward], at, rotation, size, 28121, 1.17f, .3f, cover, layer: Air);
        }
    }
}
