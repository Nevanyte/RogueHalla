using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Builds temporary barriers from observed tiles and articulates visible spell cues.</summary>
    internal sealed partial class FieldObjects
    {
        static readonly string[] IceShapes = IceNames();
        static readonly string[] Timber = { "QuestCageRail_0", "QuestCageRail_1", "QuestCageRail_2" };

        static string[] IceNames()
        {
            var keys = new string[64];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = "FrostWall_" + (i / 4).ToString("X") + "_" + (i % 4);
            return keys;
        }

        public void Ice(MapTile tile, int mask, float crack, float fade)
        {
            if (fade <= 0) return;
            float y = tile.Y * 32 + 16;
            var at = ArenaView.WorldPoint(tile.X * 32 + 16, y);
            if (Outside(at)) return;
            int order = Order(y) + 4;
            int variant = (tile.X * 5 ^ tile.Y * 7 ^ (tile.X >> 2) ^ (tile.Y >> 1)) & 3;
            Shade(at, 1.1f, order, .72f * fade, 1.43f);
            Place(IceShapes[mask * 4 + variant], at, Pitch, 1, order,
                1 - .23f * crack, .07f, fade, layer: Glacial, crack: crack);
        }

        public void Cage(in AreaView cage)
        {
            if (cage.Tiles == null) return;
            foreach (var tile in cage.Tiles)
            {
                float x = tile.X * 32 + 16, y = tile.Y * 32 + 16;
                var at = ArenaView.WorldPoint(x, y);
                if (Outside(at)) continue;
                bool vertical = Mathf.Abs(x - cage.X) > Mathf.Abs(y - cage.Y);
                var facing = vertical ? Aim(90) : Pitch;
                int order = Order(y) + 3;
                Place("Shadow", at, facing, 1, order - 7, cover: .78f, layer: Shadow, stretch: .48f);
                int selected = (tile.X + 2 * tile.Y) % 3;
                if (HasForms())
                {
                    var rail = (SpellForms.Shape)((int)SpellForms.Shape.QuestCageRail_0 + selected);
                    Model(rail, at, facing, 1, order, .16f, sampledRow: RailRow(rail, in cage, selected));
                }
                else Place(Timber[selected], at, facing, 1, order);
            }
        }

        // Each pivot is in the author's ground-centred rest frame. Apply the
        // hinge to the part only, then turn the whole figure around its feet.
        void Part(string key, Vector3 at, Quaternion root, Quaternion joint, int order, float scale = 1,
            float light = .12f, int layer = Solid)
        {
            var pivot = _book.Get(key).Pivot * scale;
            var offset = root * pivot;
            Place(key, at + offset, root * joint, scale, order, glow: light, layer: layer, pivotY: offset.y);
        }

        // The Falcon alone has a delivered heading. Hook and bolas have no
        // owner, target, path or velocity. Keep any flourish around the sample.
        public bool Cue(in AreaView cue)
        {
            var at = ArenaView.WorldPoint(cue.X, cue.Y);
            if (Outside(at)) { OutsideMark(in cue); return true; }
            float now = _calm ? 0 : _clock;
            float pulse = Mathf.Sin(now * 3.86f);
            int order = Order(cue.Y) + 4;
            if ((byte)cue.Kind >= (byte)AreaKind.QuestTurret && (byte)cue.Kind <= (byte)AreaKind.QuestSeed &&
                HasForms() && SpellBody(in cue, at, order, pulse)) return true;
            var still = Quaternion.identity;
            var front = Aim(173);
            switch (cue.Kind)
            {
                case AreaKind.QuestTurret:
                    Shade(at, .9f, order);
                    Part("Turret_Pedestal", at, front, still, order);
                    Part("Turret_Spire", at, front, still, order);
                    Part("Turret_Eye", at, front, Quaternion.Euler(0, pulse * 8, 0), order, light: .31f);
                    Part("Turret_Halo", at, front, Quaternion.Euler(0, now * 65, 0), order, light: .22f);
                    return true;
                case AreaKind.QuestWard:
                    Shade(at, .8f, order);
                    Part("LanternWard_Foot", at, front, still, order);
                    Part("LanternWard_CrownFrame", at, front, still, order);
                    Part("LanternWard_LanternCore", at, front, still, order, light: .54f + .18f * pulse);
                    return true;
                case AreaKind.QuestFalcon:
                    float dx = cue.X2 - cue.X, dz = cue.Y - cue.Y2;
                    float yaw = dx == 0 && dz == 0 ? 180 : Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    var aim = Aim(yaw);
                    float flap = Mathf.Sin(now * 11.25f) * 24f;
                    Shade(at, .83f, order, .51f);
                    Part("ScoutFalcon_Body", at, aim, still, order, layer: Air);
                    Part("ScoutFalcon_Tail", at, aim, Quaternion.Euler(5 * pulse, 0, 0), order, layer: Air);
                    Part("ScoutFalcon_Wing_L", at, aim, Quaternion.Euler(0, 0, -flap), order, layer: Air);
                    Part("ScoutFalcon_Wing_R", at, aim, Quaternion.Euler(0, 0, flap), order, layer: Air);
                    return true;
                case AreaKind.QuestHook:
                    var tilt = Aim(161 + 10 * pulse);
                    Part("Hook_Crescent", at, tilt, still, order, .9f, .36f, Air);
                    Part("Hook_InkLinks", at, tilt, still, order, .9f, .13f, Air);
                    return true;
                case AreaKind.QuestBolas:
                    var spin = Aim(now * 269);
                    Part("Bolas_Tether", at, spin, still, order, .87f, .15f, Air);
                    Part("Bolas_Weight_0", at, spin, still, order, .87f, .41f, Air);
                    Part("Bolas_Weight_1", at, spin, still, order, .87f, .41f, Air);
                    Part("Bolas_Weight_2", at, spin, still, order, .87f, .41f, Air);
                    return true;
                case AreaKind.QuestSeed:
                    Shade(at, .64f, order);
                    Part("ForgetMeNotSeed_Sprout", at, front, still, order, 1.19f);
                    Part("ForgetMeNotSeed_Flower", at, front, Quaternion.Euler(0, pulse * 9, 0),
                        order, 1.19f, .45f + .12f * pulse);
                    return true;
                default:
                    // The other cues, including timed tornadoes, use the live brush animation.
                    return false;
            }
        }
    }
}
