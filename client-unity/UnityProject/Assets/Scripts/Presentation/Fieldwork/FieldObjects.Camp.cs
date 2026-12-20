using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Decorates only known camp centres, visible traders and the two delivered missile types.</summary>
    internal sealed partial class FieldObjects
    {
        static readonly string[] Arrow = { "Fire-Arrow", "Sentenced-Arrow", "Plague-Arrow",
            "Frost-Arrow", "Holy-Arrow", "Neutral-Arrow" };
        static readonly string[] Ball = { "Fire-Orb", "Sentenced-Orb", "Plague-Orb",
            "Frost-Orb", "Holy-Orb", "Neutral-Orb" };
        static readonly string[,] Camps = MakeCampKeys();

        readonly List<SculptedActor> _shops = new List<SculptedActor>();
        int _shopCount;
        SculptureCache _traders;

        public void Missile(in NetProjectileView shot, int colour, Vector3 ground, Vector3 raised)
        {
            if (Outside(raised) && Outside(ground)) return;
            bool arrow = shot.Kind == ProjectileKind.Arrow;
            int which = shot.Owner.HasValue && colour >= 0 && colour < 5 ? colour : 5;
            var angle = Aim(90 + shot.Facing * Mathf.Rad2Deg);
            if (shot.Height > 0)
                Place("Shadow", ground, angle, arrow ? .21f : .39f, Order(shot.Y) - 8,
                    cover: .78f, layer: Shadow, stretch: arrow ? 3 : 1.17f);
            // Roll around the path. The forward axis and centre never move sideways.
            if (!arrow && !_calm) angle *= Quaternion.Euler(0, 0, _clock * 257);
            Place(arrow ? Arrow[which] : Ball[which], raised, angle, arrow ? 1 : .87f,
                29000, 1.08f, arrow ? .36f : .58f, layer: Air);
        }

        static string[,] MakeCampKeys()
        {
            var result = new string[5, 4];
            string[] zones = { "fire", "sentenced", "plague", "frost", "holy" };
            for (int z = 0; z < zones.Length; z++)
            {
                result[z, 0] = zones[z] + ".ordinary.camp.layout";
                result[z, 1] = zones[z] + ".elite.camp.layout";
                result[z, 2] = zones[z] + ".ordinary.camp.pennant";
                result[z, 3] = zones[z] + ".elite.camp.pennant";
            }
            return result;
        }

        public void CampsInView(IReadOnlyList<CampView> rows)
        {
            if (_map == null || rows == null || rows.Count != _map.Camps.Length) return;
            for (int i = 0; i < rows.Count; i++)
            {
                MapCamp camp = _map.Camps[i];
                int zone = camp.Zone - 1;
                if (zone < 0 || zone > 4) continue;
                var pos = ArenaView.WorldPoint(camp.X, camp.Y);
                if (Outside(pos) || _visible != null && !_visible(camp.X, camp.Y)) continue;
                int tier = rows[i].Elite.HasValue ? 1 : 0;
                // A few low stones survive the encounter. Keep the route clear.
                // The delivered patience contour alone indicates aggro range.
                Place(Camps[zone, tier], pos, Pitch, 1, 1240, .83f, grey: .2f, layer: Ground);
                if (rows[i].Alive > 0)
                    Place(Camps[zone, tier + 2], pos, Pitch, 1, 1241, .96f, grey: .08f, layer: Ground);
            }
        }

        // Called after WorldMarks checks public availability and sight. Share its
        // lifetime and label clearance, even when merchants trade list positions.
        internal object Welcome;
        internal uint Viewer;
        public float Trader(TradeKind kind, Vector3 feet, int order, TradeView trade = null)
        {
            if (Outside(feet)) return 1.62f;
            _traders ??= new SculptureCache(_root.transform);
            string key = kind == TradeKind.Stats ? "SoulBroker" : "WanderingVillager";
            int k = _shopCount++;
            if (k == _shops.Count) _shops.Add(null);
            if (_shops[k] != null && _shops[k].Key != key)
            {
                _traders.Rest(_shops[k]);
                _shops[k] = null;
            }
            var figure = _shops[k] ??= _traders.Take(_root.transform, key, false);
            Shade(feet, 1.15f, order);
            if (figure != null)
            {
                figure.Root.position = feet;
                figure.SeeShop(trade, kind, Welcome, Viewer, _frame, _clock, _serverMs);
                figure.Present(_clock, 1.24f, null, false, false, _calm, order, 1, 1, Color.white, 0, -1);
            }
            var stock = feet + new Vector3(.64f, -.07f, 0);
            Shade(stock, .54f, order);
            Place(kind == TradeKind.Stats ? "BrokerStock" : "BarterStock", stock, Aim(163), 1.22f, order + 1);
            return 1.62f;
        }

        void RetireTraders()
        {
            for (int i = _shopCount; i < _shops.Count; i++)
            {
                if (_shops[i] == null) continue;
                _traders.Rest(_shops[i]);
                _shops[i] = null;
            }
        }
    }
}
