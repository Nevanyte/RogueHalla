using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Fits edge motion to the active parent meshes and clears the moving parts near visible actors.</summary>
    public sealed partial class RegionRelief
    {
        sealed class FitSpec
        {
            internal readonly string Parent, Kind;
            internal readonly Vector3 Origin;
            internal readonly float Yaw, Radius;
            internal readonly string[] Keys;
            internal readonly int[] Mask;
            internal FitSpec(string parent, string kind, Vector3 origin, float yaw, float radius, string[] keys, int[] mask)
            { Parent = parent; Kind = kind; Origin = origin; Yaw = yaw; Radius = radius; Keys = keys; Mask = mask; }
        }
        sealed class FitGroup
        {
            internal MeshRenderer Owner;
            internal MeshFilter Filter;
            internal Mesh Original, Masked;
            internal Quaternion Turn;
            internal Vector3 Scale;
            internal List<FitSpec> Specs;
            internal float Distance;
            internal bool Showing, MaskApplied;
        }
        sealed class AmbForm
        {
            internal Transform Root;
            internal MeshFilter Filter;
            internal MeshRenderer Skin;
        }
        static Dictionary<string, List<FitSpec>> MakeAmbienceSpecs()
        {
            var byParent = new Dictionary<string, List<FitSpec>>(StringComparer.Ordinal);
            foreach (var f in AmbienceSpecs())
            {
                if (!byParent.TryGetValue(f.Parent, out var list)) byParent.Add(f.Parent, list = new List<FitSpec>());
                list.Add(f);
            }
            return byParent;
        }
        static readonly Dictionary<string, List<FitSpec>> AmbienceByParent = MakeAmbienceSpecs();
        readonly List<FitGroup> _ambGroups = new List<FitGroup>();
        readonly List<FitGroup> _ambVisible = new List<FitGroup>(48);
        readonly List<AmbForm> _ambForms = new List<AmbForm>(144);
        readonly List<Vector3> _ambActors = new List<Vector3>(96);
        FieldBook _ambBook;
        AmbienceMotion _ambMotion;
        Vector2 _ambCentre, _ambHalf;
        bool _ambViewReady;
        readonly MaterialPropertyBlock _ambCoverage = new MaterialPropertyBlock();
        Func<string, Vector3, float, bool> _ambPermit;
        float _ambTime;
        int _ambAttachFrame;
        const int AmbienceBudget = 24;

        // Call inside Show after assigning the original mesh and renderer.
        void TrackAmbience(Mesh mesh, MeshRenderer owner, Quaternion turn, Vector3 scale)
        {
            if (!AmbienceByParent.TryGetValue(mesh.name, out var specs)) return;
            var group = new FitGroup { Owner = owner, Filter = owner.GetComponent<MeshFilter>(),
                Original = mesh, Turn = turn, Scale = scale, Specs = specs };
            var omit = new HashSet<int>();
            foreach (var f in specs) foreach (int tri in f.Mask) omit.Add(tri);
            if (omit.Count > 0)
                group.Masked = MakeAmbienceMask(_book[mesh.name], omit);
            _ambGroups.Add(group);
        }

        // Decode the pinned source before CloseLibrary releases the RHG1 bytes.
        // A masked copy is used only while all matching replacement fittings are visible.
        Mesh MakeAmbienceMask(Entry entry, HashSet<int> omit)
        {
            int count = entry.Count, p = entry.Offset;
            var points = new Vector3[count]; var normals = new Vector3[count];
            var colors = new Color32[count]; var uv = new Vector2[count];
            for (int i = 0; i < count; i++, p += RecordBytes)
            {
                points[i] = new Vector3(entry.Low.x + Word(p) * entry.Step.x,
                    entry.Low.y + Word(p + 2) * entry.Step.y, entry.Low.z + Word(p + 4) * entry.Step.z);
                normals[i] = new Vector3(unchecked((sbyte)_raw[p + 6]) / 127f,
                    unchecked((sbyte)_raw[p + 7]) / 127f, unchecked((sbyte)_raw[p + 8]) / 127f);
                colors[i] = new Color32(_raw[p + 9], _raw[p + 10], _raw[p + 11], entry.Family);
                uv[i] = new Vector2(_raw[p + 12] / 255f, _raw[p + 13] / 255f);
            }
            var indices = new List<ushort>(entry.Indices);
            for (int i = 0; i < entry.Indices; i += 3)
            {
                if (omit.Contains(i / 3)) continue;
                indices.Add((ushort)Word(p + 2 * i)); indices.Add((ushort)Word(p + 2 * i + 2));
                indices.Add((ushort)Word(p + 2 * i + 4));
            }
            var mesh = Own(new Mesh { name = entry.Id + " ambience cut" });
            mesh.vertices = points; mesh.normals = normals;
            SrgbMeshColors.Upload(mesh, colors, new Color[count], count);
            mesh.uv = uv; mesh.SetTriangles(indices.ToArray(), 0);
            var bounds = mesh.bounds; bounds.Expand(.31f); mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }

        internal void AttachAmbience(FieldBook book, AmbienceMotion motion, bool viewReady, Vector3 centre, Vector2 half,
            Func<string, Vector3, float, bool> permit = null)
        {
            if (_ambBook != book) _ambAttachFrame = Time.frameCount;
            _ambBook = book; _ambMotion = motion; _ambViewReady = viewReady && half.x > 0 && half.y > 0;
            _ambCentre = new Vector2(centre.x, centre.y); _ambHalf = half; _ambPermit = permit;
        }
        // Call from NoteActor for each actually presented actor.
        void NoteAmbienceActor(Vector3 foot)
        {
            if (_ambBook != null) _ambActors.Add(foot);
        }
        bool FitVisible(FitGroup group)
        {
            if (!group.Owner || !group.Owner.enabled || !group.Owner.gameObject.activeInHierarchy || !_ambViewReady) return false;
            group.Owner.GetPropertyBlock(_ambCoverage);
            if (!_ambCoverage.isEmpty && _ambCoverage.GetFloat("_Coverage") < .98f) return false;
            float distance = 0;
            foreach (var f in group.Specs)
            {
                Vector3 at = group.Owner.transform.TransformPoint(f.Origin);
                Vector3 ground = group.Owner.transform.TransformPoint(new Vector3(f.Origin.x, 0, f.Origin.z));
                float radius = f.Radius;
                radius *= Mathf.Max(Mathf.Abs(group.Scale.x), Mathf.Max(Mathf.Abs(group.Scale.y), Mathf.Abs(group.Scale.z)));
                float cx = (at.x - _ambCentre.x) / _ambHalf.x;
                float cy = (at.y - _ambCentre.y) / _ambHalf.y;
                if (Mathf.Abs(cx) > 1.10f || Mathf.Abs(cy) > 1.10f) return false;
                // Ground-plane fits require an explicit check for routes, terrain and interactives.
                if ((f.Kind == "BogRipple" || f.Kind == "SunDrift") && _ambPermit == null) return false;
                if (_ambPermit != null && !_ambPermit(f.Kind, ground, radius)) return false;
                foreach (var actor in _ambActors)
                {
                    float dx = actor.x - ground.x, dy = (actor.y - ground.y) / ArenaView.GroundSquash;
                    float clear = radius + .9f;
                    if (dx * dx + dy * dy < clear * clear) return false;
                }
                distance += cx * cx + cy * cy;
            }
            group.Distance = distance;
            return true;
        }
        static int CompareFits(FitGroup a, FitGroup b) => a.Distance.CompareTo(b.Distance);
        AmbForm AmbienceForm(int index)
        {
            if (index == _ambForms.Count)
            {
                var go = new GameObject("Fitted brush motion");
                var form = new AmbForm { Root = go.transform, Filter = go.AddComponent<MeshFilter>(),
                    Skin = go.AddComponent<MeshRenderer>() };
                form.Skin.sharedMaterial = _stone; form.Skin.sortingOrder = 1100;
                form.Skin.shadowCastingMode = ShadowCastingMode.Off; form.Skin.receiveShadows = false;
                form.Skin.lightProbeUsage = LightProbeUsage.Off; form.Skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
                form.Skin.allowOcclusionWhenDynamic = false;
                _ambForms.Add(form);
            }
            return _ambForms[index];
        }

        // Call at the end of Tick, after roof visibility changes. No map or mesh rebuild.
        void TickAmbience(float dt, bool reduced)
        {
            if (_ambBook == null || _ambMotion == null) { _ambActors.Clear(); return; }
            // Wait until a complete actor-notification frame has passed after attachment.
            if (Time.frameCount <= _ambAttachFrame + 1) { _ambActors.Clear(); return; }
            if (!reduced) _ambTime += Mathf.Max(0, dt);
            _ambVisible.Clear();
            foreach (var g in _ambGroups) if (FitVisible(g)) _ambVisible.Add(g);
            _ambVisible.Sort(CompareFits);
            int used = 0, active = 0;
            foreach (var g in _ambVisible)
            {
                if (active >= AmbienceBudget) break;
                if (used + g.Specs.Count * 3 > 144) continue;
                active++; g.Showing = true;
                foreach (var f in g.Specs)
                {
                    float yaw = f.Yaw;
                    if (f.Kind == "SnowSkim")
                    {
                        Vector3 wind = Quaternion.Inverse(g.Turn) * new Vector3(1, 0, .24f);
                        if (g.Scale.x < 0) wind.x = -wind.x;
                        if (g.Scale.z < 0) wind.z = -wind.z;
                        yaw += (Mathf.Atan2(wind.x, wind.z) - Mathf.Atan2(1, .24f)) * Mathf.Rad2Deg;
                    }
                    var bearing = Quaternion.Euler(0, yaw, 0);
                    float phase = Mathf.Repeat(g.Owner.transform.position.x * .37f + g.Owner.transform.position.y * .13f, 4);
                    foreach (string key in f.Keys)
                    {
                        var model = _ambBook.Get(key);
                        var pose = _ambMotion.Sample(key, _ambTime + phase, reduced);
                        var form = AmbienceForm(used++);
                        if (form.Root.parent != g.Owner.transform) form.Root.SetParent(g.Owner.transform, false);
                        form.Root.localPosition = f.Origin + bearing * (model.Pivot + pose.Delta);
                        form.Root.localRotation = bearing * pose.Turn;
                        form.Root.localScale = pose.Scale;
                        if (form.Filter.sharedMesh != model.Mesh) form.Filter.sharedMesh = model.Mesh;
                        form.Skin.enabled = true;
                    }
                }
            }
            for (int i = used; i < _ambForms.Count; i++) _ambForms[i].Skin.enabled = false;
            foreach (var g in _ambGroups)
            {
                if (g.Masked && g.Filter && g.MaskApplied != g.Showing)
                {
                    g.Filter.sharedMesh = g.Showing ? g.Masked : g.Original;
                    g.MaskApplied = g.Showing;
                }
                g.Showing = false;
            }
            _ambActors.Clear();
        }
        internal void DetachAmbience()
        {
            foreach (var g in _ambGroups)
                if (g.Masked && g.Filter) { g.Filter.sharedMesh = g.Original; g.MaskApplied = false; }
            foreach (var f in _ambForms) if (f.Root) RegionUtil.Kill(f.Root.gameObject);
            _ambForms.Clear(); _ambVisible.Clear(); _ambActors.Clear();
            _ambBook = null; _ambMotion = null; _ambViewReady = false; _ambPermit = null;
        }
    }
}
