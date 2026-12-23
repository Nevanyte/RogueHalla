// Melee warning outlines trace the delivered reach and angle. A brief outer
// stroke replaces them on a delivered swing. Pooled fixed-topology meshes draw
// below actors. Hit and block feedback are handled independently.
using System.Collections.Generic;
using UnityEngine;
using Roguehalla.Net;
using Roguehalla.Net.Ui;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Client
{
    /// <summary>Draws a swing's hit zone (windup telegraph and fan) from delivered weapon shapes and attack events; display only.</summary>
    public sealed class HitZonePresenter
    {
        const int Arc = 24, Rings = 3, Order = 1999; // over the ground, its decor and the temple floor art (1235 vanished on the Holy floor, UI lab), under every actor (2000+)
        /// <summary>Opacity of the dark edge line (the light one is <see cref="HitZoneModel.EdgeAlpha"/>): together they read on every ground (ActorOutlineEditModeTests).</summary>
        public const float EdgeDarkAlpha = .9f;
        const float EdgeLight = 1.3f, EdgeDark = 2.8f; // sim units: narrow light hairline over a dark edge
        const float BrushMs = 88f, RimMs = HitZoneModel.SweepMs;
        // base fan (centre + rings) + 2 outline strips (dark, light) each = arc strip + two side strips
        const int FanVerts = 1 + Rings * (Arc + 1), StripVerts = 2 * (Arc + 1) + 8;
        const int WashSteps = 12, WashCount = 2, WashLanes = 3;
        const int WashStart = FanVerts + 2 * StripVerts, TotalVerts = WashStart + WashCount * (WashSteps + 1) * WashLanes;

        sealed class Zone
        {
            public GameObject Go; public Mesh Mesh; public MeshRenderer Renderer;
            public Vector3[] V = new Vector3[TotalVerts]; public Color32[] C = new Color32[TotalVerts];
            public bool Live, Windup; public uint Owner; public float Start, Px, Py, Ox, Oy, Reach, Half, Angle, Ms;
        }

        readonly Transform _root;
        readonly System.Func<uint, bool> _contains;
        readonly List<Zone> _zones = new List<Zone>(HitZoneModel.MaxZones);
        readonly Stack<Zone> _free = new Stack<Zone>();
        readonly Dictionary<uint, byte> _archetype = new Dictionary<uint, byte>();
        WireArchetype[] _tableArray = System.Array.Empty<WireArchetype>();
        int[] _tris;
        readonly Dictionary<uint, Zone> _windups = new Dictionary<uint, Zone>();
        public delegate bool PositionOf(uint id, out float x, out float y);
        /// <summary>Where a delivered actor stands now, sim units (the windup telegraph follows its attacker).</summary>
        public PositionOf Position;
        public delegate bool RenewedId(uint old, out uint next);
        /// <summary>The id a delivered creature was carried to by the latest observation (SpriteActorPresenter.TryRenewed).</summary>
        public RenewedId Renewed;
        /// <summary>False once a delivered actor is dead; its wind-up will not land.</summary>
        public System.Func<uint, bool> Living;
        // A creature's cancel or stagger names its new id before the snapshot that carries the mark to that id (events, fx,
        // snapshot). Ids are not reused, so the latest unmatched ones can simply be kept.
        readonly uint[] _cancelled = new uint[64];
        int _cancelledAt;
        public bool Enabled { get; private set; }
        public int LiveCount { get { return _zones.Count; } }
        public static bool DemoRequested { get; private set; }

        public HitZonePresenter(Transform root, System.Func<uint, bool> delivered, string search)
        {
            _root = root; _contains = delivered;
            HitZoneModel.ParseFlags(search, out bool on, out bool demo);
            Enabled = on; DemoRequested = demo;
            if (demo) FillDemoShapes();
        }

        /// <summary>Test seam: explicit enable.</summary>
        public void SetEnabled(bool on) { Enabled = on; if (!on) Clear(); }

        /// <summary>Diagnostics only (<c>?hitzone.demo=1</c>): TEST DATA, never on by default. Fills the provider with the Rust values read from
        /// crates/rh-sim/src/content.rs: sword 112 / PI/4 (lines 256-257), shield 96 / PI/3 (283-284), axe 112 / PI/2 (292-293), fists 72 / PI/3 (301-302).
        /// Weapon ids: Sword 0, Bow 1, Wand 2, Shield 3, Axe 4, Fists 5. The coordinator replaces this with the Welcome table via WeaponShapes.Set.</summary>
        static void FillDemoShapes()
        {
            float pi = Mathf.PI;
            WeaponShapes.Set(new List<WeaponShape> {
                new WeaponShape { Weapon = 0, Kind = 1, Reach = 112f, HalfArc = pi / 4f },
                new WeaponShape { Weapon = 1, Kind = 2 }, new WeaponShape { Weapon = 2, Kind = 2 },
                new WeaponShape { Weapon = 3, Kind = 1, Reach = 96f, HalfArc = pi / 3f },
                new WeaponShape { Weapon = 4, Kind = 1, Reach = 112f, HalfArc = pi / 2f },
                new WeaponShape { Weapon = 5, Kind = 1, Reach = 72f, HalfArc = pi / 3f } });
        }

        public void SetTable(WireArchetype[] table) { _tableArray = table ?? System.Array.Empty<WireArchetype>(); }
        public void NoteActor(uint id, byte archetype) { _archetype[id] = archetype; }

        /// <summary>A delivered swing. Returns true when a zone was started.</summary>
        public bool Swing(uint by, byte weapon, float x, float y, float angle, float now)
        {
            float sx = x, sy = y;
            CancelWindup(by);                                  // the swing lands: the telegraph gives way to the swing
            if (!Enabled || _contains == null || !_contains(by)) return false;
            if (!WeaponShapes.TryGet(weapon, out var shape)) return false;
            if (float.IsNaN(x + y + angle) || float.IsInfinity(x + y + angle)) return false;
            if (_zones.Count >= HitZoneModel.MaxZones) return false;
            var z = _free.Count > 0 ? _free.Pop() : Create();
            // Anchored to the attacker: starts at its drawn position (the predicted one for the local player) when it has one, else where the server reported the swing.
            if (Position == null || !Position(by, out x, out y) || float.IsNaN(x + y) || float.IsInfinity(x + y)) { x = sx; y = sy; }
            z.Px = x; z.Py = y; Place(z, by, x, y);
            z.Reach = shape.Reach; z.Half = shape.HalfArc; z.Angle = angle; z.Start = now; z.Live = true; z.Owner = by;
            z.Go.SetActive(true); _zones.Add(z);
            Write(z, 0f, false);
            return true;
        }

        void Place(Zone z, uint by, float x, float y)
        {
            byte hull = 0, chest = 0;
            if (_archetype.TryGetValue(by, out byte id)) { var row = WireArchetype.Find(_tableArray, id); if (row != null) { hull = row.Hull; chest = row.Chest; } }
            HitZoneModel.Origin(x, y, hull, chest, out z.Ox, out z.Oy);
        }

        /// <summary>
        /// The enemy (or own) wind-up telegraph (B13): the weapon's real zone, drawn from the Windup fx until the swing lands, a Cancel or a Stagger.
        /// A faint band marks windup progress inside the high-contrast perimeter. Melee arcs only.
        /// </summary>
        public bool Windup(uint by, byte weapon, float angle, float ms, float now)
        {
            CancelWindup(by); DiagWindupLastWeapon = weapon; DiagWindupLastMs = ms;
            if (!Enabled || !(ms > 0f) || float.IsNaN(angle) || float.IsInfinity(angle) || !WeaponShapes.TryGet(weapon, out _)) { DiagWindupRejected++; return false; }
            if (_contains == null || !_contains(by) || Position == null || !Position(by, out _, out _))
            {
                // A creature's observer handle may arrive a frame after its fx: wait up to a third of a second for the fighter to be drawn.
                DiagWindupWaited++;
                if (_waiting.Count < 16) _waiting.Add(new Waiting { By = by, Weapon = weapon, Angle = angle, Ms = ms, At = now });
                return false;
            }
            return Start(by, weapon, angle, ms, now);
        }

        struct Waiting { public uint By; public byte Weapon; public float Angle, Ms, At; }
        readonly List<Waiting> _waiting = new List<Waiting>();
        public static int DiagWindupsStarted, DiagWindupRejected, DiagWindupWaited; public static int DiagWindupLastWeapon; public static float DiagWindupLastMs;

        bool Start(uint by, byte weapon, float angle, float ms, float now)
        {
            if (!WeaponShapes.TryGet(weapon, out var shape) || _zones.Count >= HitZoneModel.MaxZones || Position == null || !Position(by, out float x, out float y)) return false;
            DiagWindupsStarted++;
            if (_windups.TryGetValue(by, out var old)) Release(_zones.IndexOf(old));   // a newer wind-up carried onto this id
            var z = _free.Count > 0 ? _free.Pop() : Create();
            Place(z, by, x, y);
            z.Reach = shape.Reach; z.Half = shape.HalfArc; z.Angle = angle; z.Start = now; z.Live = true; z.Windup = true; z.Owner = by; z.Ms = ms;
            z.Go.SetActive(true); _zones.Add(z); _windups[by] = z; Write(z, 0f, false);
            return true;
        }

        public void CancelWindup(uint id)
        {
            for (int w = _waiting.Count - 1; w >= 0; w--) if (_waiting[w].By == id) _waiting.RemoveAt(w);
            if (!_windups.TryGetValue(id, out var z))
            {
                if (id != 0) { _cancelled[_cancelledAt] = id; _cancelledAt = (_cancelledAt + 1) % _cancelled.Length; }
                return;
            }
            _windups.Remove(id); int i = _zones.IndexOf(z); if (i >= 0) Release(i);
        }

        /// <summary>Moves each wind-up mark to its attacker's renewed id, or removes it when that id was already cancelled.
        /// Call after every observation that renews ids, with the sprites.</summary>
        public void CarryWindups()
        {
            if (Renewed == null) return;
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var z = _zones[i];
                if (!z.Windup || !Renewed(z.Owner, out uint next)) continue;
                _windups.Remove(z.Owner);
                if (System.Array.IndexOf(_cancelled, next) >= 0) { Release(i); continue; }
                z.Owner = next; _windups[next] = z;
            }
        }

        public bool WindupLive(uint id) { return _windups.ContainsKey(id); }

        public void Tick(float now, bool reduced)
        {
            for (int w = _waiting.Count - 1; w >= 0; w--)
            {
                var q = _waiting[w]; float waited = (now - q.At) * 1000f;
                if (waited > 330f || waited >= q.Ms) { _waiting.RemoveAt(w); continue; }
                if (_contains != null && _contains(q.By) && Position != null && Position(q.By, out _, out _)) { _waiting.RemoveAt(w); Start(q.By, q.Weapon, q.Angle, q.Ms - waited, now); }
            }
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var z = _zones[i]; float age = (now - z.Start) * 1000f;
                if (z.Windup)
                {
                    if (!Indicators.WindupLive(age, z.Ms) || (_contains != null && !_contains(z.Owner)) || (Living != null && !Living(z.Owner))) { _windups.Remove(z.Owner); Release(i); continue; }
                    if (Position != null && Position(z.Owner, out float wx, out float wy)) Place(z, z.Owner, wx, wy);
                    Write(z, Indicators.WindupProgress(age, z.Ms) * HitZoneModel.SweepMs, reduced); continue;
                }
                if (!HitZoneModel.Alive(age)) { Release(i); continue; }
                // Legacy FxView.advance (swing): re-placed at the attacker's drawn position every frame; the angle stays the one at swing time. No anchor keeps the last origin.
                float dx = 0f, dy = 0f; bool drawn = Position != null && Position(z.Owner, out dx, out dy);
                HitZoneFollow.Origin(z.Px, z.Py, drawn, dx, dy, out z.Px, out z.Py); Place(z, z.Owner, z.Px, z.Py);
                Write(z, age, reduced);
            }
        }

        public void Clear() { _windups.Clear(); System.Array.Clear(_cancelled, 0, _cancelled.Length); for (int i = _zones.Count - 1; i >= 0; i--) Release(i); }

        /// <summary>Drops a departed actor's bookkeeping and any zone it started is left to fade (it was drawn while delivered).</summary>
        public void Forget(uint id) { _archetype.Remove(id); }

        void Release(int i) { var z = _zones[i]; _zones.RemoveAt(i); z.Live = false; z.Windup = false; z.Go.SetActive(false); _free.Push(z); }

        Zone Create()
        {
            var z = new Zone();
            z.Go = new GameObject("Melee hit zone"); z.Go.transform.SetParent(_root, false);
            var mf = z.Go.AddComponent<MeshFilter>(); z.Renderer = z.Go.AddComponent<MeshRenderer>();
            ShowcaseSprites.Initialize();
            z.Renderer.sharedMaterial = ShowcaseSprites.Unlit; z.Renderer.sortingOrder = Order;
            z.Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; z.Renderer.receiveShadows = false;
            z.Mesh = new Mesh { name = "Hit zone" }; z.Mesh.MarkDynamic();
            if (_tris == null) _tris = BuildTriangles();
            z.Mesh.SetVertices(z.V); z.Mesh.SetColors(z.C); z.Mesh.SetTriangles(_tris, 0);
            z.Mesh.uv = new Vector2[TotalVerts];
            z.Mesh.bounds = new Bounds(Vector3.zero, new Vector3(4000, 4000, 1));
            mf.sharedMesh = z.Mesh; z.Go.SetActive(false);
            return z;
        }

        static int[] BuildTriangles()
        {
            var t = new List<int>();
            for (int i = 0; i < Arc; i++) { t.Add(0); t.Add(1 + i); t.Add(2 + i); }
            for (int r = 0; r < Rings - 1; r++)
                for (int i = 0; i < Arc; i++)
                {
                    int a = 1 + r * (Arc + 1) + i, b = a + 1, c = 1 + (r + 1) * (Arc + 1) + i, d = c + 1;
                    t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d);
                }
            for (int s = 0; s < 2; s++)
            {
                int o = FanVerts + s * StripVerts;
                for (int i = 0; i < Arc; i++) { int a = o + i * 2; t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a + 2); t.Add(a + 1); t.Add(a + 3); }
                for (int k = 0; k < 2; k++) { int a = o + 2 * (Arc + 1) + k * 4; t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a + 2); t.Add(a + 1); t.Add(a + 3); }
            }
            for (int s = 0; s < WashCount; s++)
            for (int i = 0; i < WashSteps; i++)
            for (int lane = 0; lane < WashLanes - 1; lane++)
            {
                int a = WashStart + (s * (WashSteps + 1) + i) * WashLanes + lane;
                int b = a + WashLanes;
                t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1);
            }
            return t.ToArray();
        }

        static Vector3 P(float x, float y) { return ArenaView.WorldPoint(x, y); }

        void Write(Zone z, float age, bool reduced)
        {
            float brushFade = Mathf.Clamp01(1f - age / BrushMs);
            float bandAge = z.Windup ? age : age * HitZoneModel.SweepMs / BrushMs;
            float centre = HitZoneModel.BandCentre(bandAge, reduced);
            // Keep the confirmed outline readable for the legacy swing window. The separate moving brush still fades quickly.
            float edgeFade = z.Windup ? 1f : Mathf.Clamp01((RimMs - age) / (RimMs - BrushMs));
            int vi = 0;
            z.V[vi] = P(z.Ox, z.Oy); z.C[vi++] = Tint(z.Windup ? .027f : 0f);
            for (int r = 1; r <= Rings; r++)
            {
                // Move the inner edge of the swing stroke near the tip. Its fully
                // transparent inner rings keep the middle clear of stacked wash.
                float rr = z.Windup ? r / (float)Rings : .82f + (r - 1) * .09f;
                float radius = z.Reach * rr;
                for (int i = 0; i <= Arc; i++)
                {
                    float k = i / (float)Arc;
                    HitZoneModel.ArcPoint(z.Ox, z.Oy, radius, z.Half, z.Angle, k, out float px, out float py);
                    z.V[vi] = P(px, py);
                    float band = HitZoneModel.BandWeight(k, centre);
                    float a = z.Windup ? .027f + (.017f + .026f * band) * rr
                        : r == Rings && !reduced ? .36f * brushFade * band : 0f;
                    z.C[vi++] = Tint(a);
                }
            }
            for (int s = 0; s < 2; s++)
            {
                float w = s == 0 ? EdgeDark : EdgeLight;
                Color32 col = s == 0 ? Dark(EdgeDarkAlpha * edgeFade) : White(HitZoneModel.EdgeAlpha * edgeFade);
                for (int i = 0; i <= Arc; i++)
                {
                    float k = i / (float)Arc;
                    HitZoneModel.ArcPoint(z.Ox, z.Oy, z.Reach, z.Half, z.Angle, k, out float ox2, out float oy2);
                    HitZoneModel.ArcPoint(z.Ox, z.Oy, z.Reach - w, z.Half, z.Angle, k, out float ix, out float iy);
                    z.V[vi] = P(ox2, oy2); z.C[vi++] = col; z.V[vi] = P(ix, iy); z.C[vi++] = col;
                }
                for (int side = 0; side < 2; side++)
                {
                    float a = z.Angle + (side == 0 ? -z.Half : z.Half), ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    float inx = -sa * (side == 0 ? 1 : -1), iny = ca * (side == 0 ? 1 : -1); // perpendicular pointing into the sector
                    float ex = z.Ox + ca * z.Reach, ey = z.Oy + sa * z.Reach;
                    z.V[vi] = P(z.Ox, z.Oy); z.C[vi++] = col; z.V[vi] = P(z.Ox + inx * w, z.Oy + iny * w); z.C[vi++] = col;
                    z.V[vi] = P(ex, ey); z.C[vi++] = col; z.V[vi] = P(ex + inx * w, ey + iny * w); z.C[vi++] = col;
                }
            }
            WriteWash(z);
            z.Mesh.SetVertices(z.V); z.Mesh.SetColors(z.C);
        }

        // A dark ink wash and an ivory edge stay legible on snow and black stone.
        // Their peak opacity is under eight percent to protect the central fight.
        // The original fan and both continuous outline strips retain their exact vertices.
        // The transparent fringe and tapered ends never extend beyond the sector.
        static void WriteWash(Zone z)
        {
            int vi = WashStart;
            if (!Bootstrap.UseSculpture || !z.Windup)
            {
                Vector3 origin = P(z.Ox, z.Oy);
                for (; vi < TotalVerts; vi++) { z.V[vi] = origin; z.C[vi] = new Color32(0, 0, 0, 0); }
                return;
            }
            Vector3 centre = P(z.Ox, z.Oy);
            for (int s = 0; s < WashCount; s++)
            for (int i = 0; i <= WashSteps; i++)
            {
                float u = i / (float)WashSteps;
                float k = s == 0 ? .09f + .73f * u : .28f + .63f * u;
                float r = s == 0 ? .36f + .43f * u : .58f + .29f * u;
                float taper = Mathf.Sqrt(Mathf.Max(0f, 4f * u * (1f - u)));
                float nick = 1f - .24f * Mathf.Max(0f, 1f - Mathf.Abs(u - .42f) * 11f);
                float width = (s == 0 ? .064f : .039f) * taper * nick;
                Color32 ink = s == 0 ? new Color32(0x14, 0x0e, 0x29, 255) : new Color32(0xff, 0xf3, 0xd5, 255);
                byte alpha = (byte)Mathf.RoundToInt(20f * taper);
                // Interpolate the already projected outer fan to keep the wash inside
                // its exact polygon and avoid additional trigonometry per zone.
                float along = k * Arc;
                int j = Mathf.Min(Arc - 1, Mathf.FloorToInt(along));
                int rimStart = 1 + (Rings - 1) * (Arc + 1);
                Vector3 rim = Vector3.LerpUnclamped(z.V[rimStart + j], z.V[rimStart + j + 1], along - j);
                for (int lane = 0; lane < WashLanes; lane++)
                {
                    z.V[vi] = centre + (rim - centre) * (r + (lane - 1) * width);
                    ink.a = lane == 1 ? alpha : (byte)0;
                    z.C[vi++] = ink;
                }
            }
        }

        static Color32 Tint(float a) { return new Color32(0x6f, 0x9f, 0xd6, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f)); }
        static Color32 White(float a) { return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f)); }
        static Color32 Dark(float a) { var d = UiTheme.Current.OutlineDark; return new Color32(d.r, d.g, d.b, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f)); }
    }
}
