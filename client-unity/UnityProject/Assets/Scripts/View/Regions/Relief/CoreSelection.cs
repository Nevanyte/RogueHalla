namespace Roguehalla.Client
{
    /// <summary>Identifies a thick interior surrounded by eight stones of the same height and style.</summary>
    internal static class CoreSelection
    {
        internal static bool IsCore(int x, int y, int width, int height,
            int mask, byte[] style, byte[] rank)
        {
            if (mask != 0 || x < 1 || y < 1 || x >= width - 1 || y >= height - 1)
                return false;
            int at = y * width + x;
            if (style[at] == 0 || rank[at] == 0) return false;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                int next = (y + dy) * width + x + dx;
                if (style[next] != style[at] || rank[next] != rank[at]) return false;
            }
            return true;
        }
    }
}
