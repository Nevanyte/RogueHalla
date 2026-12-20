using System.Collections.Generic;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Cuts observed breaches through existing scenery without replacing a landmark during play.</summary>
    public sealed partial class RegionRelief
    {
        // A room can send a fresh MapBlob for an ordinary destroyed wall or fence.
        // Cut only the announced cells. Re-running landmark recognition with a door
        // knocked out would replace a whole structure in the middle of a fight.
        readonly Dictionary<string, Mesh> _reveals = new Dictionary<string, Mesh>();
        readonly List<MeshRenderer> _sides = new List<MeshRenderer>();
        readonly List<int> _open = new List<int>();
        MapBlob _original;
        Texture2D _holes;
        byte[] _cut;
        public int OpenCells => _open.Count;

        void PrepareChanges(RegionGround ground)
        {
            _original = _map;
            _holes = Own(new Texture2D(_w, _h, TextureFormat.R8, false, true)
            {
                name = "Observed openings", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            });
            _cut = new byte[_w * _h];
            UpdateField(_holes, _cut);
            _stone.SetTexture("_Openings", _holes);
            _contactReceiver = ground.Material;
            _contactReceiver.SetTexture("_Openings", _holes);
            _withoutStone = _shade;
            _shade = _underStone = new byte[_withoutStone.Length];
            PaintWallContacts();
            foreach (string prefix in StoneKeys)
            {
                foreach (var face in new[] { "FaceHigh", "FaceLow" })
                {
                    var entry = _book[prefix + face];
                    var mesh = Template(entry);
                    mesh.UploadMeshData(true);
                    _reveals.Add(prefix + face, mesh);
                }
            }
            foreach (var style in new[] { WallStyle.Basalt, WallStyle.Glacier, WallStyle.Ruin, WallStyle.Sandstone })
            {
                string prefix = "Natural/" + style + "/";
                foreach (var face in new[] { "FaceHigh", "FaceLow", "RevealCap_0", "RevealCap_1" })
                {
                    var mesh = Template(_book[prefix + face]);
                    mesh.UploadMeshData(true);
                    _reveals.Add(prefix + face, mesh);
                }
            }
        }

        void ShowSide(ref int used, Mesh mesh, Vector3 point, Quaternion turn, Vector3 scale)
        {
            if (used == _sides.Count) _sides.Add(Show(mesh, point, turn, scale, _stone));
            else
            {
                var r = _sides[used];
                r.GetComponent<MeshFilter>().sharedMesh = mesh;
                r.transform.localPosition = point;
                r.transform.localRotation = Pitch * turn;
                r.transform.localScale = scale;
                r.enabled = true;
            }
            used++;
        }

        public bool Refresh(MapBlob map)
        {
            if (map == null || _original == null || _w != map.W || _h != map.H ||
                _original.TerrainMode != map.TerrainMode ||
                !ReferenceEquals(_original.Regions, map.Regions) ||
                !ReferenceEquals(_original.Anchors, map.Anchors) ||
                !ReferenceEquals(_original.Bushes, map.Bushes) ||
                !ReferenceEquals(_original.Camps, map.Camps) ||
                !ReferenceEquals(_original.Coliseum, map.Coliseum) ||
                !ReferenceEquals(_original.Props, map.Props) ||
                !ReferenceEquals(_original.GroundVariants, map.GroundVariants)) return false;

            bool changed = false;
            for (int i = 0; i < _cut.Length; i++)
            {
                byte before = _original.Tiles[i], after = map.Tiles[i];
                byte oldKind = _original.Terrain?[i] ?? 0, kind = map.Terrain?[i] ?? 0;
                if ((_cut[i] != 0) != (before != after)) changed = true;
                if (before == after && oldKind == kind) continue;
                bool ordinary = before == MapBlob.Wall && oldKind == 0 ||
                    before == MapBlob.Low && (oldKind == 0 || oldKind == (byte)TerrainKind.Fence);
                if (!ordinary || after != MapBlob.Floor || kind != 0) return false;
            }

            if (!changed) return true;
            foreach (int old in _open) _cut[old] = 0;
            _open.Clear();
            for (int i = 0; i < _cut.Length; i++)
            {
                if (_original.Tiles[i] == map.Tiles[i]) continue;
                _open.Add(i);
                _cut[i] = 255;
            }
            UpdateField(_holes, _cut);
            MarkFooting(map);
            PaintWallContacts();
            UpdateField((Texture2D)_contactReceiver.GetTexture("_Contact"), _underStone);

            // Reuse the side meshes. The exposed wall edges need a visible return
            // where the initial joined cap had no vertical face.
            int used = 0;
            foreach (int hole in _open)
            {
                int x = hole % _w, y = hole / _w;
                for (int side = 0; side < 4; side++)
                {
                    int a = x + StepX[side], b = y + StepY[side];
                    if ((uint)a >= (uint)_w || (uint)b >= (uint)_h) continue;
                    int at = b * _w + a;
                    byte tile = map.Tiles[at];
                    if (tile == MapBlob.Floor || _gateCells.Contains(at)) continue;
                    var kind = (TerrainKind)(map.Terrain?[at] ?? 0);
                    if (kind == TerrainKind.Lava || kind == TerrainKind.Crevasse) continue;
                    var style = kind == TerrainKind.Fence ? WallStyle.Timber :
                        RegionThemes.Get(map.Regions?[at] ?? 0).Wall;
                    string prefix = _naturalStyle[at] != 0 ? NaturalPrefix(at) : StoneKeys[(int)style];
                    var mesh = _reveals[prefix + (tile == MapBlob.Wall ? "FaceHigh" : "FaceLow")];
                    var turn = Direction(side);
                    Vector3 half = new Vector3(.5f, 0, .5f);
                    var offset = half - turn * half;
                    var point = Foot(a + offset.x, b + offset.z);
                    ShowSide(ref used, mesh, point, turn, Vector3.one);
                    if (_naturalCore[at])
                    {
                        // The survivor's edge faces the hole, opposite the loop direction.
                        int edge = (side + 2) & 3;
                        int state = (NaturalSelection.Edges(a, b, 0) >> edge) & 1;
                        var cap = _reveals[prefix + "RevealCap_" + state];
                        float height = tile == MapBlob.Wall ? 1f : .44f / 1.07f;
                        ShowSide(ref used, cap, point, turn, new Vector3(1, height, 1));
                    }
                }
            }
            for (int j = used; j < _sides.Count; j++) _sides[j].enabled = false;
            return true;
        }
    }
}
