using Roguehalla.Net.Protocol;

namespace Roguehalla.Client
{
    /// <summary>Selects ordinary walls outside every reserved landmark and special tile.</summary>
    public sealed partial class RegionRelief
    {
        // Zero denotes an ineligible cell. Other values are WallStyle + 1.
        byte[] _naturalStyle, _naturalRank;
        bool[] _naturalCore;

        static bool NaturalWallStyle(WallStyle style) =>
            style == WallStyle.Basalt || style == WallStyle.Glacier ||
            style == WallStyle.Ruin || style == WallStyle.Sandstone;

        void PrepareNatural(TempleLayout temple)
        {
            int count = _w * _h;
            _naturalStyle = new byte[count];
            _naturalRank = new byte[count];
            _naturalCore = new bool[count];
            // Protect authored footprints even when their visual fit was unavailable.
            var reserved = new bool[count];
            void Reserve(int x, int y, int width, int height)
            {
                for (int j = System.Math.Max(0, y); j < System.Math.Min(_h, y + height); j++)
                for (int i = System.Math.Max(0, x); i < System.Math.Min(_w, x + width); i++)
                    reserved[j * _w + i] = true;
            }
            if (_map.Anchors != null)
                foreach (var anchor in _map.Anchors)
                    if (anchor != null)
                    {
                        var box = anchor.Footprint;
                        Reserve(box.X, box.Y, box.W, box.H);
                    }
            if (_map.Coliseum != null)
            {
                var arena = _map.Coliseum;
                Reserve(arena.X, arena.Y, arena.W, arena.H);
            }
            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                int i = y * _w + x;
                int rank = Rank(x, y);
                _naturalRank[i] = (byte)rank;
                if (rank == 0 || reserved[i] || _fitted[i] || _site[i] || _gateCells.Contains(i)) continue;
                if (temple != null && temple.Found && temple.Contains(x, y)) continue;
                if (_terrain != null && _terrain[i] != (byte)TerrainKind.None) continue;
                var style = RegionThemes.Get(_map.Regions == null ? 0 : _map.Regions[i]).Wall;
                if (!NaturalWallStyle(style)) continue;
                _naturalStyle[i] = (byte)((int)style + 1);
            }
            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                int i = y * _w + x;
                if (_naturalStyle[i] == 0) continue;
                int mask = 0;
                for (int side = 0; side < 4; side++)
                    if (Rank(x + StepX[side], y + StepY[side]) < _naturalRank[i]) mask |= 1 << side;
                _naturalCore[i] = CoreSelection.IsCore(x, y, _w, _h, mask, _naturalStyle, _naturalRank);
            }
        }

        string NaturalPrefix(int at) => "Natural/" + ((WallStyle)(_naturalStyle[at] - 1)) + "/";
    }
}
