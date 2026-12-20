using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Projects each removable roof and pier onto the visible walking surface.</summary>
    public sealed partial class RegionRelief
    {
        // A tower reaches much further north on screen than its footprint. Build
        // a narrow vertical interval per third of a tile from that actual mesh.
        // Extend the interval to the floor below the roof, including the interior.
        // This data only controls visibility. It never participates in movement.
        sealed class Profile
        {
            const int Precision = 3;
            readonly Vector2[] _columns;
            readonly float _left;

            public Profile(int x, int width)
            {
                _left = x - 12;
                _columns = new Vector2[(width + 24) * Precision];
                for (int i = 0; i < _columns.Length; i++)
                    _columns[i] = new Vector2(float.PositiveInfinity, float.NegativeInfinity);
            }

            public Profile(Site site) : this(site.X, site.Width)
            {
                // A split watchtower spans an empty central court. Once inside
                // a small building, clear both halves together. Retain the real
                // notch in each corner of the tower and burrow.
                if (site.IsAnchor) return;
                for (int x = 0; x < site.Width; x++)
                for (int y = 0; y < site.Height; y++)
                {
                    if (site.Fit.Pattern[x + site.Width * y] == '_') continue;
                    int c = Column(site.X + x);
                    for (int n = 0; n < Precision; n++) Mark(c + n, site.Y + y, site.Y + y + 1);
                }
            }

            int Column(float x) => Mathf.FloorToInt((x - _left) * Precision);

            void Mark(int index, float top, float bottom)
            {
                if ((uint)index >= _columns.Length) return;
                ref Vector2 bounds = ref _columns[index];
                bounds.x = Mathf.Min(bounds.x, top);
                bounds.y = Mathf.Max(bounds.y, bottom);
            }

            // Intersect long triangle edges with each column boundary. Empty
            // corners beyond the eaves stay open, even next to a tall spire.
            void Edge(Vector3 a, Vector3 b)
            {
                if (a.x > b.x) { var tmp = a; a = b; b = tmp; }
                int end = Column(b.x);
                for (int i = Column(a.x) + 1; i <= end; i++)
                {
                    float t = (_left + (float)i / Precision - a.x) / (b.x - a.x);
                    float top = Mathf.LerpUnclamped(a.y, b.y, t);
                    float bottom = Mathf.LerpUnclamped(a.z, b.z, t);
                    Mark(i - 1, top, bottom);
                    Mark(i, top, bottom);
                }
            }

            public void Project(RegionRelief world, Entry part, Vector3 foot, Quaternion turn, Vector3 size,
                bool overhead = false)
            {
                int p = part.Offset;
                var points = new Vector3[part.Count];
                for (int i = 0; i < points.Length; i++, p += RecordBytes)
                {
                    var point = new Vector3(
                        part.Low.x + world.Word(p) * part.Step.x,
                        part.Low.y + world.Word(p + 2) * part.Step.y,
                        part.Low.z + world.Word(p + 4) * part.Step.z);
                    point = turn * Vector3.Scale(point, size);
                    float x = foot.x + point.x;
                    float y = -foot.y / ArenaView.GroundSquash + point.z;
                    float top = y - Mathf.Max(point.y, 0) * .80228f;
                    // The open arch must remain complete when the figure is in front of it.
                    float bottom = overhead ? top : y;
                    points[i] = new Vector3(x, top, bottom);
                    Mark(Column(x), top, bottom);
                }
                for (int i = 0; i < part.Indices; i += 3, p += 6)
                {
                    var a = points[world.Word(p)];
                    var b = points[world.Word(p + 2)];
                    var c = points[world.Word(p + 4)];
                    Edge(a, b);
                    Edge(b, c);
                    Edge(c, a);
                }
            }

            public bool Covers(float x, float y)
            {
                int first = Mathf.Max(0, Column(x - .58f));
                int last = Mathf.Min(_columns.Length - 1, Column(x + .58f));
                for (int i = first; i <= last; i++)
                    if (y >= _columns[i].x - .46f && y <= _columns[i].y + 1.72f) return true;
                return false;
            }
        }

        void Include(Roof roof, Site site, Entry part, MeshRenderer renderer, Vector3 foot, Quaternion turn,
            Vector3 scale)
        {
            if (roof.Shape == null) roof.Shape = new Profile(site);
            roof.Shape.Project(this, part, foot, turn, scale);
            roof.Parts.Add(renderer);
        }
    }
}
