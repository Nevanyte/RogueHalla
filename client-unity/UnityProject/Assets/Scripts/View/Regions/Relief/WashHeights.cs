namespace Roguehalla.Client
{
    /// <summary>The heights painted into the alpha of the landscape sheets, read where the ground shader reads the drawing:
    /// a drawn crest, its shaded side and its ripples and the hill under them are one thing. Stub of P-WORLD-DEPTH-1.</summary>
    public sealed class WashHeights
    {
        /// <summary>Sheets of the snow and of the sand in the wash book.</summary>
        public const int Snow = 6, Sand = 8;
        /// <summary>Sheets to a tile: one drawing covers about seventeen tiles.</summary>
        public const float SandScale = .0571f, SnowScaleX = .0606f, SnowScaleY = .0728f;

        /// <param name="book">The wash book as loaded, header included.</param>
        public WashHeights(byte[] book, int header, int side) { }

        /// <summary>Height of the drawn hill at a place, 0 in the hollows and 1 on the crests.</summary>
        public float Drawn(int sheet, float x, float y) => 0;
    }
}
