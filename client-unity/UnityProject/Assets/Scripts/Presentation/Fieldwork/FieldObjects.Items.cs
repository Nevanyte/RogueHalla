using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Places weapon drops and loot, with separate histories for pickup and reward lids.</summary>
    internal sealed partial class FieldObjects
    {
        struct Hinge
        {
            internal uint Frame;
            internal bool Open;
            internal float Raised;
        }

        uint _frame;
        readonly Dictionary<ulong, Hinge> _hinges = new Dictionary<ulong, Hinge>();
        readonly List<ulong> _retired = new List<ulong>();
        static readonly string[] Weapons = { "Sword", "Bow", "Wand", "Shield", "Axe" };
        static readonly string[] Rewards = RewardNames();

        static string[] RewardNames()
        {
            var names = new string[26];
            for (int i = 0; i < names.Length; i++) names[i] = "Seal" + i;
            return names;
        }

        static string QuestItem(in PropView prop, QuestView view)
        {
            if (!prop.QuestRef.IsValid || view == null || !view.Available) return "QuestParcel";
            for (int i = 0; i < view.Rows.Count; i++)
            {
                var row = view.Rows[i];
                if (!row.Handle.Equals(prop.QuestRef)) continue;
                // An offer or a route position alone identifies no object. Require
                // a matching reference on this pickup and the delivered fetch bit.
                switch (row.Def)
                {
                    case "bloom-plague": case "shards-frost": case "ashcap-fire": case "chains-sentenced":
                    case "tithe-holy": case "cache": case "tithe-rim":
                        return prop.QuestFetch ? "QuestParcel" : row.Def;
                    case "banner-fire": case "banner-frost": case "banner-plague":
                    case "banner-sentenced": case "banner-holy": case "long-haul":
                        return prop.QuestFetch ? row.Def : "QuestParcel";
                    default: return "QuestParcel";
                }
            }
            return "QuestParcel";
        }

        public void Item(in PropView item, QuestView quests)
        {
            bool shell = item.Kind == PropAppearance.RebirthEgg;
            bool overFog = shell && item.Hatching;
            var pos = ArenaView.WorldPoint(item.X, item.Y);
            if (Outside(pos) || (!overFog && _visible != null && !_visible(item.X, item.Y))) return;
            int order = overFog ? VisionFog.SortingOrder + 1 : Order(item.Y);
            if (!shell && item.Focused) Focus(pos, order, 1.04f);
            switch (item.Kind)
            {
                case PropAppearance.Chest:
                    Chest(pos, order, item.Handle.Value, false, item.Open, 1, 1);
                    break;
                case PropAppearance.Ground:
                    int i = item.Weapon.HasValue ? (int)item.Weapon.Value : -1;
                    bool valid = i >= 0 && i < Weapons.Length;
                    Shade(pos, valid ? .96f : .48f, order, .53f);
                    Place(valid ? Weapons[i] : "Pebble", pos, Aim(52), .91f, order, 1.22f, valid ? .18f : 0);
                    break;
                case PropAppearance.Body:
                    Shade(pos, .97f, order, .72f);
                    Place("Body", pos, Aim(123), .96f, order);
                    break;
                case PropAppearance.Corpse:
                    Place("Corpse", pos, Pitch, 1, order - 2, 1.1f, .09f, layer: Ground);
                    break;
                case PropAppearance.WindEmblem:
                    Shade(pos, .68f, order);
                    Place("WindEmblem", pos, Aim(202), 1.43f, order, 1.12f, .55f);
                    break;
                case PropAppearance.Cannon:
                    Shade(pos, .92f, order);
                    Place("Cannon", pos, Aim(136), 1.14f, order, item.ReadyAt > _serverMs ? .72f : 1.03f);
                    break;
                case PropAppearance.Heal:
                    bool ready = WorldIndicatorRules.HealReady(item.ReadyAt, _serverMs);
                    Shade(pos, .77f, order);
                    Place("Heal", pos, Pitch, 1.46f, order, ready ? 1.1f : .4f, ready ? .81f : 0,
                        grey: ready ? 0 : .69f);
                    break;
                case PropAppearance.QuestItem:
                    Shade(pos, .71f, order);
                    Place(QuestItem(in item, quests), pos, Aim(164), 1.23f, order, 1.04f, .13f);
                    break;
                case PropAppearance.RebirthEgg:
                    if (overFog)
                    {
                        float size = _calm ? 1 : 1 + .12f * Mathf.Sin((float)(_serverMs * .01));
                        Focus(pos, order + 3, size);
                    }
                    else Shade(pos, .74f, order);
                    var opening = Hatching(item.Handle.Value, overFog);
                    if (HasForms())
                        Model(SpellForms.Shape.RebirthEgg, pos, Aim(154), 1.07f, order + 2,
                            overFog ? .17f : .075f, hatch: opening);
                    else Place("RebirthEgg", pos, Aim(154), 1.32f, order + 2, 1.13f, overFog ? .61f : .07f, hatch: opening);
                    break;
                default:
                    Place("Pebble", pos, Pitch, .92f, order);
                    break;
            }
        }

        readonly Dictionary<(double X, double Y), int> _dropPoints = new Dictionary<(double, double), int>();
        readonly List<(Vector3 At, int Order, string Mark)> _dropForms = new List<(Vector3, int, string)>();

        /// <summary>Share one model at an exact pickup point. Each spell keeps its own server action.</summary>
        public void Dropped(IReadOnlyList<QuestDropView> drops)
        {
            _dropPoints.Clear();
            _dropForms.Clear();
            for (int i = 0; i < drops.Count; i++)
            {
                var drop = drops[i];
                float x = (float)drop.X, y = (float)drop.Y;
                var at = ArenaView.WorldPoint(x, y);
                if (Outside(at) || _visible != null && !_visible(x, y)) continue;

                // Two distinct server points can coincide after conversion to camera floats.
                var point = (drop.X, drop.Y);
                string mark = drop.Reward < Rewards.Length ? Rewards[drop.Reward] : "QuestParcel";
                if (_dropPoints.TryGetValue(point, out int index))
                {
                    var first = _dropForms[index];
                    if (first.Mark != mark) _dropForms[index] = (first.At, first.Order, "QuestParcel");
                    continue;
                }
                _dropPoints.Add(point, _dropForms.Count);
                _dropForms.Add((at, Order(y), mark));
            }

            // Keep the original draw order of distinct, visible points.
            for (int i = 0; i < _dropForms.Count; i++)
            {
                var form = _dropForms[i];
                Shade(form.At, .79f, form.Order);
                Focus(form.At, form.Order, .77f);
                Place(form.Mark, form.At + Vector3.up * .12f, Aim(180), 1, form.Order, 1.13f, .31f);
            }
        }

        public void Reward(RewardChestView item)
        {
            var pos = ArenaView.WorldPoint(item.X, item.Y);
            if (Outside(pos) || _visible != null && !_visible(item.X, item.Y)) return;
            float alpha = WorldIndicatorRules.RewardAlpha((float)((item.ExpiresAt - _serverMs) * .001));
            if (alpha <= 0) return;
            int order = Order(item.Y);
            Chest(pos, order, item.Handle.Value, true, item.Picked, alpha, item.Picked ? .48f : 1.1f);
            if (item.CanChoose)
            {
                Focus(pos, order, 1.18f, alpha);
                Place("Question", pos + Vector3.up * .98f, Aim(180), 1.25f, order + 2, 1.18f, .6f, alpha);
            }
        }

        void Chest(Vector3 pos, int order, uint token, bool reward, bool open, float alpha, float light)
        {
            ulong id = token | (reward ? 1UL << 32 : 0UL);
            bool known = _hinges.TryGetValue(id, out var history);
            if (!known || _calm || token == 0) history.Raised = _clock - 1;
            else if (open && !history.Open) history.Raised = _clock;
            history.Open = open;
            history.Frame = _frame;
            _hinges[id] = history;
            float size = reward ? 1.44f : 1.05f;
            string lid = reward ? "StatCrateLid" : "CofferLid";
            var part = _book.Get(lid);
            var turn = Aim(155);
            var angle = open ? Quaternion.Euler(part.Angle(_clock - history.Raised), 0, 0) : Quaternion.identity;
            Shade(pos, reward ? 1.21f : .98f, order, .79f * alpha);
            Place(reward ? "StatCrate" : "Coffer", pos, turn, size, order, light, 0, alpha);
            var offset = turn * (size * part.Pivot);
            Place(lid, pos + offset, turn * angle, size, order + 1, light, 0, alpha, pivotY: offset.y);
        }

        void CleanHinges()
        {
            _retired.Clear();
            foreach (var pair in _hinges) if (pair.Value.Frame != _frame) _retired.Add(pair.Key);
            foreach (var id in _retired) _hinges.Remove(id);
        }
    }
}
