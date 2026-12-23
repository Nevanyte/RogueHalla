using System.Collections.Generic;
using UnityEngine;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Client
{
    /// <summary>A light site: a cluster of terrain tiles (lava, ice, bog, light) or a single lantern prop (Lantern = true, Kind None).</summary>
    public struct TerrainCluster
    {
        public float X, Y;
        public int Count;
        public TerrainKind Kind;
        public bool Lantern;
        public float Lift;
        public bool TempleLamp, Candle, LandmarkCandle, SteadyGlass, AuthoredLamp;
        public Color LightColor;
        public float LightIntensity, LightRadius, SpillIntensity, LightFlicker;
        internal bool ReliefOwned;
        internal Renderer ReliefOwner;
        internal bool SourceHidden => ReliefOwned && (!ReliefOwner || !ReliefOwner.enabled ||
            ReliefOwner.forceRenderingOff || !ReliefOwner.gameObject.activeInHierarchy);
    }

    /// <summary>
    /// Planner for terrain-generated accent lights. Clusters (one per 8x8-tile cell and terrain kind) are built once at map
    /// load. <see cref="Select"/> culls them against the camera rectangle plus a margin first, then applies the hard cap,
    /// nearest and largest first. No allocation after Build.
    /// </summary>
    public sealed class AccentLightPlanner
    {
        public const int CellTiles = 8, MinTiles = 4;
        readonly List<TerrainCluster> _clusters = new List<TerrainCluster>(256);
        public IList<TerrainCluster> Clusters { get { return _clusters; } }
        public int Count { get { return _clusters.Count; } }

        public void Build(byte[] terrain, int w, int h)
        {
            _clusters.Clear(); if (terrain == null || terrain.Length != w * h) return;
            int cw = (w + CellTiles - 1) / CellTiles, ch = (h + CellTiles - 1) / CellTiles;
            var kinds = new[] { TerrainKind.Lava, TerrainKind.Ice, TerrainKind.Bog, TerrainKind.Light };
            foreach (var kind in kinds)
            {
                if (!RegionAtmosphereTable.AccentFor(kind).Enabled) continue;
                var count = new int[cw * ch]; var sx = new float[cw * ch]; var sy = new float[cw * ch];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    if (terrain[y * w + x] != (byte)kind) continue;
                    int c = (y / CellTiles) * cw + x / CellTiles; count[c]++; sx[c] += x + .5f; sy[c] += y + .5f;
                }
                for (int c = 0; c < count.Length; c++)
                    if (count[c] >= MinTiles)
                    {
                        float x = sx[c] / count[c], y = sy[c] / count[c];
                        // A bent molten stream can surround an island of basalt. Keep the light on its source.
                        if (kind == TerrainKind.Lava && terrain[(int)y * w + (int)x] != (byte)kind)
                        {
                            Vector2 centre = new Vector2(x, y);
                            float best = float.MaxValue;
                            int left = c % cw * CellTiles, top = c / cw * CellTiles;
                            for (int ty = top; ty < Mathf.Min(top + CellTiles, h); ty++)
                            for (int tx = left; tx < Mathf.Min(left + CellTiles, w); tx++)
                            {
                                if (terrain[ty * w + tx] != (byte)kind) continue;
                                var point = new Vector2(tx + .5f, ty + .5f);
                                float distance = (point - centre).sqrMagnitude;
                                if (distance < best) { x = point.x; y = point.y; best = distance; }
                            }
                        }
                        _clusters.Add(new TerrainCluster { X = x, Y = y, Count = count[c], Kind = kind });
                    }
            }
        }

        /// <summary>Add one lantern prop as a light site (tile-space position; <paramref name="lift"/> raises the light to the lamp head, in world units).</summary>
        public void AddLantern(float tx, float ty, float lift) { _clusters.Add(new TerrainCluster { X = tx, Y = ty, Count = 1, Kind = TerrainKind.None, Lantern = true, Lift = lift }); }

        /// <summary>Add a temple lamp stand as a light site (warm gold spec).</summary>
        public void AddTempleLamp(float tx, float ty, float lift) { _clusters.Add(new TerrainCluster { X = tx, Y = ty, Count = 1, Kind = TerrainKind.None, Lantern = true, Lift = lift, TempleLamp = true }); }

        /// <summary>Add one editable authored lamp using the same bounded/paged presentation path as other lamp sites.</summary>
        public void AddAuthoredLamp(float tx, float ty, float lift, Color color, float intensity, float radius, float spill, float flicker)
        {
            _clusters.Add(new TerrainCluster { X = tx, Y = ty, Count = 1, Kind = TerrainKind.None, Lantern = true, TempleLamp = true,
                AuthoredLamp = true, Lift = lift, LightColor = color, LightIntensity = Mathf.Max(.01f, intensity),
                LightRadius = Mathf.Max(.01f, radius), SpillIntensity = Mathf.Max(0f, spill), LightFlicker = Mathf.Clamp01(flicker) });
        }

        public void AddLandmarkCandle(float tx, float ty, float lift, Color color, float intensity, float radius, float spillIntensity, bool steadyGlass = false)
        {
            _clusters.Add(new TerrainCluster { X = tx, Y = ty, Count = 1, Kind = TerrainKind.None, Lantern = true, Lift = lift, Candle = true, LandmarkCandle = true,
                LightColor = color, LightIntensity = intensity, LightRadius = radius, SpillIntensity = spillIntensity, SteadyGlass = steadyGlass });
        }

        internal void RemoveLanterns()
        {
            for (int i = _clusters.Count - 1; i >= 0; i--)
                if (_clusters[i].Lantern) _clusters.RemoveAt(i);
        }

        internal void AddReliefLamp(RegionRelief.GlowSite site)
        {
            var lamp = new TerrainCluster { X = site.Tile.x, Y = site.Tile.y, Count = 1,
                Kind = TerrainKind.None, Lantern = true, TempleLamp = site.Temple, Lift = site.Lift,
                ReliefOwned = true, ReliefOwner = site.Owner };
            if (site.Own.Radius > 0f)
            {
                lamp.AuthoredLamp = true;
                // These stand inside a wall tile or on open floor, so a shadow baked from their tile would be wrong.
                lamp.SteadyGlass = true;
                lamp.LightColor = site.Own.Color; lamp.LightIntensity = site.Own.Strength;
                lamp.LightRadius = site.Own.Radius; lamp.LightFlicker = site.Own.Flicker; lamp.SpillIntensity = .6f;
            }
            _clusters.Add(lamp);
        }

        public void RemoveLandmarkCandles()
        {
            for (int i = _clusters.Count - 1; i >= 0; i--) if (_clusters[i].LandmarkCandle) _clusters.RemoveAt(i);
        }

        /// <summary>Indices of the clusters to light for a tile-space camera rect (x right, y down): inside rect + margin, best first, at most
        /// min(cap, result.Length). Returns how many were written.</summary>
        public int Select(float minTx, float minTy, float maxTx, float maxTy, float margin, int cap, int[] result)
        {
            cap = Mathf.Min(cap, result.Length); if (cap <= 0) return 0;
            float cx = (minTx + maxTx) * .5f, cy = (minTy + maxTy) * .5f; int n = 0;
            var score = _score; if (score.Length < result.Length) score = _score = new float[result.Length];
            for (int i = 0; i < _clusters.Count; i++)
            {
                var c = _clusters[i];
                if (c.X < minTx - margin || c.X > maxTx + margin || c.Y < minTy - margin || c.Y > maxTy + margin) continue;
                if (c.ReliefOwned)
                {
                    if (c.SourceHidden) continue;
                    float radius = c.AuthoredLamp ? c.LightRadius : c.TempleLamp ? RegionAtmosphereTable.TempleLamp.Radius :
                        RegionAtmosphereTable.AccentFor(TerrainKind.None).Radius;
                    float rx = c.X - Mathf.Clamp(c.X, minTx, maxTx);
                    float ry = (c.Y - Mathf.Clamp(c.Y, minTy, maxTy)) * ArenaView.GroundSquash;
                    if (radius <= 0f || rx * rx + ry * ry > radius * radius) continue;
                }
                float dx = c.X - cx, dy = c.Y - cy, s = Mathf.Sqrt(dx * dx + dy * dy) - (c.Lantern ? 1.5f : .6f * Mathf.Sqrt(c.Count));        // lower is better
                int at = n < cap ? n : cap;
                while (at > 0 && score[at - 1] > s) { if (at < cap) { score[at] = score[at - 1]; result[at] = result[at - 1]; } at--; }
                if (at >= cap) continue;
                score[at] = s; result[at] = i; if (n < cap) n++;
            }
            return n;
        }
        float[] _score = new float[8];
    }

    /// <summary>
    /// Pooled terrain and lantern lights placed on the planner's selection (nearest and largest first). Every selected site fades in and out and
    /// flickers; it is written into <see cref="LocalLightField"/> (the analytic lights the ground, walls and props shade with: relief, wall shadows,
    /// cookies) and, for the few best ranked sites, also drives a pooled Light2D that lights actors. While the analytic lights are on the Light2D uses
    /// blend style 2 (ignored by the region shaders, so surfaces are not lit twice); with them off it uses style 0 and everything is lit as before.
    /// </summary>
    public sealed class AccentLights
    {
        const float FadeSeconds = .7f;
        /// <summary>Output gain of an accent light in the analytic field (the Light2D twin keeps the table intensity).</summary>
        public const float AnalyticGain = .62f;
        /// <summary>How many of the nearest analytic lights cast wall shadows (measured: the lantern zone pays for every shadowing light per pixel).</summary>
        public const int ShadowLights = 5;
        /// <summary>How many of the nearest lights carry a cookie pattern.</summary>
        public const int CookieLights = 6;
        sealed class Slot { public ShowcasePointLight Light; public int Cluster = -1, Rank = 99; public float Alpha; public bool Wanted; public int ShadowSlot = -1; public TerrainCluster C; public AccentLightSpec Spec; public float Phase; public Vector3 Pos; }
        readonly Slot[] _slots = new Slot[LocalLightField.Max];
        readonly int[] _pick = new int[LocalLightField.Max];
        readonly AccentLightPlanner _planner = new AccentLightPlanner();
        readonly bool[] _shadowTaken = new bool[LightShadowAtlas.Slots];
        /// <summary>Baked shadows (set by RegionAtmosphere once the map and its wall field exist); null = lights cast no shadows.</summary>
        public LightShadowAtlas ShadowAtlas { get; set; }
        int AllocShadow() { for (int i = 0; i < _shadowTaken.Length; i++) if (!_shadowTaken[i]) { _shadowTaken[i] = true; return i; } return -1; }
        void FreeShadow(Slot s) { if (s.ShadowSlot >= 0) { _shadowTaken[s.ShadowSlot] = false; if (ShadowAtlas != null) ShadowAtlas.Release(s.ShadowSlot); s.ShadowSlot = -1; } }
        Transform _root; LandmarkView _landmarks; int _lastCellX = int.MinValue, _lastCellY = int.MinValue, _lastCap = -1; bool _dirty = true, _lastAnalytic;
        public AccentLightPlanner Planner { get { return _planner; } }
        /// <summary>Lights currently enabled (alpha above zero).</summary>
        public int ActiveCount { get { int n = 0; foreach (var s in _slots) if (s != null && s.Alpha > .01f) n++; return n; } }
        /// <summary>Pooled Light2D twins currently enabled (the actors' lighting; at most <see cref="AtmosphereQuality.EffectiveMaxLights"/>).</summary>
        public int ActiveLight2D { get { int n = 0; foreach (var s in _slots) if (s != null && s.Light != null && s.Light.RequestedVisible) n++; return n; } }
        /// <summary>Blend style of the live Light2D twins (2 while the analytic field is on).</summary>
        public int Light2DBlendStyle { get { foreach (var s in _slots) if (s != null && s.Light != null) return s.Light.BlendStyle; return _lastAnalytic ? 2 : 0; } }
        public const float CullMargin = 6f;
        public void Initialize(Transform parent) { _root = new GameObject("Accent lights").transform; _root.SetParent(parent, false); }
        bool _useSockets;
        float _lastHalfW, _lastHalfH;
        float _checkOwners;

        public void Load(MapBlob map)
        {
            _useSockets = false;
            _planner.Build(RegionMap.EffectiveTerrain(map), map.W, map.H);
            if (RegionAtmosphereTable.AccentFor(TerrainKind.None).Enabled && map.Regions != null)
            {
                var coliseumTorch = ColiseumTorchArt.Load();
                foreach (var pl in RegionProps.Scatter(map))
                {
                    if (pl.Art == "col.torch" && coliseumTorch != null && coliseumTorch.IsReady &&
                        coliseumTorch.TryGetPlacedSocketOffset(pl.Scale, pl.Flip, out var authoredOffset))
                    {
                        _planner.AddAuthoredLamp(pl.X + authoredOffset.x, pl.Y, authoredOffset.y,
                            coliseumTorch.LightColor, coliseumTorch.LightIntensity, coliseumTorch.LightRadius,
                            coliseumTorch.SpillIntensity, coliseumTorch.Flicker);
                        continue;
                    }
                    if (RegionProps.TryFlameSocket(pl.Art, out var socket))
                    {
                        float unit = pl.Scale / RegionPropArt.PixelsPerUnit;
                        float x = pl.X + (pl.Flip ? -socket.x : socket.x) * unit;
                        if (pl.Art == "sent.lantern") _planner.AddLantern(x, pl.Y, socket.y * unit);
                        else _planner.AddTempleLamp(x, pl.Y, socket.y * unit);
                    }
                }
            }
            var temple = TempleLayout.For(map);
            bool inkLamps = temple.IsSignature && Resources.Load<Sprite>("StormInk/Holy/AisleLamp") != null;
            float flameAboveFoot = TempleLayout.LampFlame - TempleLayout.LampFoot;
            foreach (var lamp in temple.Lamps)
                _planner.AddTempleLamp(lamp.x, lamp.y, inkLamps ? TempleLayout.AisleLampHeight * flameAboveFoot : .85f);
            if (inkLamps && Resources.Load<Sprite>("StormInk/Holy/SunShrine") != null)
                foreach (var lamp in temple.ShrineLamps)
                    _planner.AddTempleLamp(lamp.x, lamp.y, TempleLayout.JambLampHeight * flameAboveFoot);
            _dirty = true; _lastCellX = int.MinValue;
        }
        /// <summary>Use the sockets of the meshes actually assembled by the relief renderer.</summary>
        public void UseRelief(RegionRelief relief)
        {
            if (relief == null) return;
            _useSockets = true;
            RegisterLandmarkCandles(null);
            _planner.RemoveLanterns();
            foreach (var site in relief.GlowSites) _planner.AddReliefLamp(site);
            // Rebind surviving sites after row indices change. Preserve their fade and
            // shadow slots across wall refreshes; release only removed sources.
            for (int i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (slot == null || slot.Cluster < 0) continue;
                int found = -1;
                for (int j = 0; j < _planner.Count && found < 0; j++)
                {
                    var c = _planner.Clusters[j];
                    if (c.Candle || slot.C.Candle || c.ReliefOwned != slot.C.ReliefOwned || c.X != slot.C.X || c.Y != slot.C.Y ||
                        c.Kind != slot.C.Kind || c.Lantern != slot.C.Lantern ||
                        c.TempleLamp != slot.C.TempleLamp || c.Lift != slot.C.Lift) continue;
                    bool used = false;
                    for (int k = 0; k < i; k++)
                        if (_slots[k] != null && _slots[k].Cluster == j) { used = true; break; }
                    if (!used) found = j;
                }
                if (found >= 0)
                {
                    slot.Cluster = found; slot.C = _planner.Clusters[found];
                }
                else
                {
                    FreeShadow(slot); slot.Cluster = -1; slot.Rank = 99;
                    slot.Alpha = 0f; slot.Wanted = false; slot.C = default;
                    if (slot.Light != null) slot.Light.SetVisible(false);
                }
            }
            _dirty = true; _lastCellX = int.MinValue;
        }

        public void RegisterLandmarkCandles(LandmarkView landmarks)
        {
            if (_landmarks != null)
                for (int i = 0; i < _landmarks.Count; i++) _landmarks.Get(i).CandleSocketsChanged -= RebuildLandmarkCandles;
            _landmarks = landmarks;
            if (_landmarks != null)
                for (int i = 0; i < _landmarks.Count; i++) _landmarks.Get(i).CandleSocketsChanged += RebuildLandmarkCandles;
            RebuildLandmarkCandles(null);
        }

        void RebuildLandmarkCandles(Landmark _)
        {
            _planner.RemoveLandmarkCandles();
            for (int i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (slot == null || !slot.C.Candle) continue;
                FreeShadow(slot); slot.Cluster = -1; slot.Rank = 99; slot.Alpha = 0f; slot.Wanted = false;
                if (slot.Light != null) slot.Light.SetVisible(false);
            }
            if (_landmarks != null)
                for (int i = 0; i < _landmarks.Count; i++)
                    foreach (var socket in _landmarks.Get(i).CandleSockets)
                        _planner.AddLandmarkCandle(socket.Tile.x, socket.Tile.y, socket.Lift, socket.Color, socket.Intensity, socket.Radius, socket.SpillIntensity, socket.SteadyGlass);
            _dirty = true; _lastCellX = int.MinValue;
        }

        public void MarkDirty() { _dirty = true; }

        /// <summary>Output gain by site kind: lava is huge and already glows through the ground shader (low gain); lanterns and temple lamps need more to read on their floors.</summary>
        public static float GainFor(in TerrainCluster c)
        {
            if (c.Candle) return c.SpillIntensity;
            if (c.AuthoredLamp) return c.SpillIntensity;
            if (c.TempleLamp) return .6f;
            if (c.Lantern) return .6f;
            switch (c.Kind) { case TerrainKind.Lava: return .24f; case TerrainKind.Ice: return .5f; case TerrainKind.Bog: return .45f; case TerrainKind.Light: return .5f; default: return AnalyticGain; }
        }

        /// <summary>Height of the light above the ground (tiles) and its cookie / shadow behaviour, by kind of site.</summary>
        public static void Shape(in TerrainCluster c, out float height, out int cookie, out bool shadow)
        {
            if (c.SteadyGlass) { height = c.Lift; cookie = LocalLightField.CookieGlass; shadow = false; return; }
            if (c.Candle) { height = c.Lift; cookie = LocalLightField.CookieNone; shadow = true; return; }
            if (c.TempleLamp) { height = c.Lift > 0 ? c.Lift : .85f; cookie = LocalLightField.CookieGlass; shadow = true; return; }
            if (c.Lantern) { height = c.Lift > 0 ? c.Lift : 1.05f; cookie = LocalLightField.CookieGrate; shadow = true; return; }
            switch (c.Kind)
            {
                case TerrainKind.Lava: height = .55f; cookie = LocalLightField.CookieNone; shadow = true; return;
                case TerrainKind.Bog: height = .45f; cookie = LocalLightField.CookieDapple; shadow = false; return;
                case TerrainKind.Light: height = .8f; cookie = LocalLightField.CookieDapple; shadow = false; return;
                default: height = .9f; cookie = LocalLightField.CookieNone; shadow = false; return;     // ice glints
            }
        }

        /// <summary>Re-plan by camera cell. For relief, tighter selection also follows zoom and owner visibility.
        /// When the analytic field is on, every live light is also written to <see cref="LocalLightField"/> (call <see cref="LocalLightField.Begin"/> first).</summary>
        public void Tick(float camTx, float camTy, float halfW, float halfH, float dt, float time)
        {
            bool analytic = AtmosphereQuality.AnalyticLights;
            int l2cap = AtmosphereQuality.ActorsAnalytic ? 0 : AtmosphereQuality.EffectiveMaxLights;      // characters take the analytic lights: no Light2D twins needed
            int cap = Mathf.Max(l2cap, analytic ? AtmosphereQuality.EffectiveLocalLights : 0);
            float span = _useSockets ? 1f : AccentLightPlanner.CellTiles;
            int cellX = Mathf.FloorToInt(camTx / span), cellY = Mathf.FloorToInt(camTy / span);
            if (_useSockets && cap > 0)
            {
                // Static sockets can become visible again without the camera changing cell.
                _checkOwners -= dt;
                if (_checkOwners <= 0 || Mathf.Abs(_lastHalfW - halfW) + Mathf.Abs(_lastHalfH - halfH) > .25f)
                    _dirty = true;
            }
            if (_dirty || cellX != _lastCellX || cellY != _lastCellY || cap != _lastCap)
            {
                _dirty = false; _lastCellX = cellX; _lastCellY = cellY; _lastCap = cap;
                _lastHalfW = halfW; _lastHalfH = halfH; _checkOwners = .25f;
                Plan(camTx, camTy, halfW, halfH, cap);
            }
            if (analytic != _lastAnalytic) { _lastAnalytic = analytic; foreach (var s in _slots) if (s != null && s.Light != null) s.Light.SetBlendStyle(analytic ? 2 : 0); }
            for (int i = 0; i < _slots.Length; i++)
            {
                var s = _slots[i]; if (s == null) continue;
                if (s.Cluster >= 0 && s.C.SourceHidden)
                { s.Wanted = false; s.Alpha = 0f; _dirty = true; }
                s.Alpha = Mathf.MoveTowards(s.Alpha, s.Wanted ? 1f : 0f, dt / FadeSeconds);
                if (s.Alpha <= 0f && !s.Wanted) { FreeShadow(s); if (s.Cluster >= 0) { s.Cluster = -1; s.Rank = 99; s.C = default; } if (s.Light != null) s.Light.SetVisible(false); continue; }
                // Layered flicker: slow breathing, mid-rate wobble, and a crackle from smooth noise (fire and lanterns).
                float flick = 1f;
                if (!AtmosphereQuality.ReducedMotion && s.Spec.Flicker > 0f)
                {
                    float crackle = (Mathf.PerlinNoise(time * 3.3f + s.Phase, s.Phase * .37f) - .5f) * .32f;
                    flick += s.Spec.Flicker * (.14f * Mathf.Sin(time * 5.3f + s.Phase) + .09f * Mathf.Sin(time * 11.7f + s.Phase * 2.1f) + .06f * Mathf.Sin(time * 2.1f + s.Phase * .7f) + crackle);
                }
                float radius = s.Spec.Radius * (s.C.Lantern ? 1f : 1f + .06f * Mathf.Sqrt(s.C.Count));
                float intensity = s.Spec.Intensity * s.Alpha * flick;
                if (s.Rank < l2cap)
                {
                    if (s.Light == null) { s.Light = NewLight(s.Pos, analytic); }
                    s.Light.Configure(s.Spec.Color, intensity, radius * .15f, radius, .55f, false);
                    s.Light.SetVisible(true);
                }
                else if (s.Light != null) s.Light.SetVisible(false);
                if (analytic && s.Rank < AtmosphereQuality.EffectiveLocalLights)
                {
                    Shape(s.C, out float h, out int cookie, out bool shadow);
                    if (s.Rank >= CookieLights) cookie = LocalLightField.CookieNone;       // patterns (an atan2 per pixel) only on the nearest lights: far ones are faint anyway
                    int slotArg = -1;
                    if (shadow && s.Rank < ShadowLights && ShadowAtlas != null && AtmosphereQuality.LocalShadows)      // only the nearest few lights cast wall shadows, from the baked atlas
                    {
                        if (s.ShadowSlot < 0) s.ShadowSlot = AllocShadow();
                        if (s.ShadowSlot >= 0) { ShadowAtlas.Request(s.ShadowSlot, s.C.X, s.C.Y, radius / ArenaView.GroundSquash); if (ShadowAtlas.IsBaked(s.ShadowSlot)) slotArg = s.ShadowSlot; }
                    }
                    else FreeShadow(s);
                    float k = intensity * GainFor(s.C);
                    LocalLightField.Add(s.C.X, s.C.Y, h, radius, s.Spec.Color.r * k, s.Spec.Color.g * k, s.Spec.Color.b * k, cookie, slotArg);
                }
            }
        }

        void Plan(float camTx, float camTy, float halfW, float halfH, int cap)
        {
            int n = cap > 0 ? _planner.Select(camTx - halfW, camTy - halfH, camTx + halfW, camTy + halfH, CullMargin, cap, _pick) : 0;
            foreach (var s in _slots) if (s != null) s.Wanted = false;
            for (int p = 0; p < n; p++)
            {
                int ci = _pick[p]; var slot = FindSlot(ci);
                if (slot == null) continue;
                slot.Wanted = true; slot.Rank = p;
            }
        }

        Slot FindSlot(int cluster)
        {
            Slot free = null; int freeAt = -1;
            for (int i = 0; i < _slots.Length; i++)
            {
                var s = _slots[i];
                if (s != null && s.Cluster == cluster) return s;
                if (free == null && (s == null || (!s.Wanted && s.Alpha <= .01f))) { free = s ?? (_slots[i] = new Slot()); freeAt = i; }
            }
            if (free == null) return null;           // every slot busy fading out: pick this cluster up next re-plan
            var c = _planner.Clusters[cluster];
            free.Cluster = cluster; free.C = c;
            free.Spec = c.AuthoredLamp ? new AccentLightSpec { Lantern = true, Color = c.LightColor, Intensity = c.LightIntensity, Radius = c.LightRadius, Flicker = c.LightFlicker }
                : c.Candle ? new AccentLightSpec { Lantern = true, Color = c.LightColor, Intensity = c.LightIntensity, Radius = c.LightRadius, Flicker = c.SteadyGlass ? 0f : .27f }
                : c.TempleLamp ? RegionAtmosphereTable.TempleLamp : RegionAtmosphereTable.AccentFor(c.Kind);
            free.Alpha = 0f; free.Phase = c.X * 1.7f + c.Y * 2.3f;
            float lift = c.ReliefOwned ? c.Lift * Mathf.Sqrt(1 - ArenaView.GroundSquash * ArenaView.GroundSquash) : c.Lift;
            free.Pos = ArenaView.WorldPoint(c.X * 32f, c.Y * 32f) + new Vector3(0, lift, -1);
            if (free.Light != null) free.Light.transform.position = free.Pos;
            return free;
        }

        ShowcasePointLight NewLight(Vector3 pos, bool analytic)
        {
            var light = ShowcaseSprites.CreateLight(_root, "Terrain accent light", pos);
            light.transform.position = pos;
            light.SetBlendStyle(analytic ? 2 : 0);
            light.SetVisible(false);
            return light;
        }

        public void Dispose() { if (_root != null) { if (Application.isPlaying) Object.Destroy(_root.gameObject); else Object.DestroyImmediate(_root.gameObject); } }
    }
}
