using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The one sun of the world. It always stands in the same part of the sky, north-west of the map. The region
    /// the player is in turns it a little, raises or lowers it and colours its light and the sky that fills the shadows,
    /// so every region has its own hour of the same day. Presentation only.</summary>
    public static class WorldSun
    {
        /// <summary>Direction in which shadows fall, in degrees south of east, and the most a region may turn it.</summary>
        public const float HomeBearing = 34f, MaxSwing = 13f;

        static readonly int IdWay = Shader.PropertyToID("_RhSunWay"), IdSun = Shader.PropertyToID("_RhSunHue"), IdSky = Shader.PropertyToID("_RhSkyHue");

        /// <summary>Tiles a shadow moves east (x) and south (y) for each tile of height, right now.</summary>
        public static Vector2 Ray { get; private set; } = Still;
        // The flat art and its baked shadows keep the sun they were painted under.
        static Vector2 Still => new Vector2(RegionShadowMap.ShadowPerHeight.x, -RegionShadowMap.ShadowPerHeight.y / ArenaView.GroundSquash);

        /// <summary>The way a shadow falls on screen, per unit of height.</summary>
        public static Vector2 OnScreen => new Vector2(Ray.x, -Ray.y * ArenaView.GroundSquash);

        public static Vector2 RayOf(float bearing, float reach)
        {
            float r = bearing * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * reach;
        }

        /// <summary>Unit vector from the ground to the sun: tiles east, tiles south, height.</summary>
        public static Vector3 Toward(Vector2 ray) { return new Vector3(-ray.x, -ray.y, 1f).normalized; }

        /// <summary>Writes one region's hour into its light settings.</summary>
        internal static void Place(ref AtmosphereParams p, RegionId region)
        {
            switch (region)
            {
                // A low ember sun behind the ash.
                case RegionId.Fire: Set(ref p, 27f, 1.22f, new Color(1.22f, .93f, .70f), new Color(1.00f, .90f, 1.14f)); break;
                // The last pale light, almost a moon.
                case RegionId.Sentenced: Set(ref p, 22f, 1.45f, new Color(1.00f, .95f, 1.12f), new Color(.88f, .92f, 1.26f)); break;
                // High sun strained through a canopy.
                case RegionId.Plague: Set(ref p, 41f, .92f, new Color(1.08f, 1.05f, .74f), new Color(.84f, 1.03f, 1.10f)); break;
                // A winter sun: low, clear and pale gold over blue shadow.
                case RegionId.Frost: Set(ref p, 30f, 1.50f, new Color(1.10f, 1.00f, .86f), new Color(.78f, .97f, 1.28f)); break;
                // Late morning over sand and marble.
                case RegionId.Holy: Set(ref p, 45f, .86f, new Color(1.13f, 1.00f, .78f), new Color(.92f, .96f, 1.18f)); break;
                default: Set(ref p, HomeBearing, 1f, new Color(1.06f, 1.00f, .89f), new Color(.92f, .98f, 1.13f)); break;
            }
        }

        static void Set(ref AtmosphereParams p, float bearing, float reach, Color sun, Color sky)
        {
            p.SunBearing = bearing; p.SunReach = reach; p.SunHue = sun; p.SkyHue = sky;
        }

        /// <summary>Moves the sun to the blended light under the camera.</summary>
        internal static void Follow(in AtmosphereParams p)
        {
            Ray = RayOf(p.SunBearing, p.SunReach);
            var way = Toward(Ray);
            Shader.SetGlobalVector(IdWay, new Vector4(way.x, way.y, way.z, 1f));
            Shader.SetGlobalVector(IdSun, new Vector4(p.SunHue.r, p.SunHue.g, p.SunHue.b, 1f));
            Shader.SetGlobalVector(IdSky, new Vector4(p.SkyHue.r, p.SkyHue.g, p.SkyHue.b, 1f));
        }

        /// <summary>Clockwise lean, in degrees, of a shaft of this region's light as the camera sees it: down from the sun, never across it.</summary>
        internal static float ShaftLean(RegionId region)
        {
            var p = new AtmosphereParams(); Place(ref p, region);
            var ray = RayOf(p.SunBearing, p.SunReach);
            float up = Mathf.Sqrt(1 - ArenaView.GroundSquash * ArenaView.GroundSquash);
            return -Mathf.Atan2(ray.x, ray.y * ArenaView.GroundSquash + up) * Mathf.Rad2Deg;
        }

        internal static void Clear() { Ray = Still; Shader.SetGlobalVector(IdWay, Vector4.zero); }
    }
}
