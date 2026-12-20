namespace Roguehalla.Client
{
    /// <summary>Chooses shared edge profiles from canonical tile endpoints.</summary>
    internal static class NaturalSelection
    {
        static int Lattice(int x, int y)
        {
            unchecked
            {
                uint z = (uint)x * 73856093u ^ (uint)y * 19349663u ^ 83492791u;
                z ^= z >> 16;
                z *= 0x7feb352du;
                z ^= z >> 15;
                return (int)(z & 255u);
            }
        }

        static int EdgeState(int a, int b, int axis)
        {
            // axis 0 means horizontal edge, axis 1 means vertical edge.
            int x = 2 * a + (axis == 0 ? 1 : 0);
            int y = 2 * b + (axis == 1 ? 1 : 0);
            // Public map coordinates and these canonical endpoints are nonnegative.
            int ix = x / 8, iy = y / 8, fx = x % 8, fy = y % 8;
            int value = Lattice(ix, iy) * (8 - fx) * (8 - fy)
                + Lattice(ix + 1, iy) * fx * (8 - fy)
                + Lattice(ix, iy + 1) * (8 - fx) * fy
                + Lattice(ix + 1, iy + 1) * fx * fy;
            return value >= 8192 ? 1 : 0;
        }

        internal static int Edges(int x, int y, int mask)
        {
            int e = 0;
            if ((mask & 1) == 0 && EdgeState(x, y, 0) != 0) e |= 1;
            if ((mask & 2) == 0 && EdgeState(x + 1, y, 1) != 0) e |= 2;
            if ((mask & 4) == 0 && EdgeState(x, y + 1, 0) != 0) e |= 4;
            if ((mask & 8) == 0 && EdgeState(x, y, 1) != 0) e |= 8;
            return e;
        }

        internal static int Variant(int x, int y) => ((3 * x + 2 * y) / 5) % 3;
    }
}
