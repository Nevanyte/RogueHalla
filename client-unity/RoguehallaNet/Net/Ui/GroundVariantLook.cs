namespace Roguehalla.Net.Ui
{
    /// <summary>How a ground-variant cell is tinted over the zone's base ground: colour (sRGB bytes) and strength 0..1 of the blend toward it.</summary>
    public readonly struct GroundVariantTint
    {
        public readonly byte R, G, B;
        public readonly float Strength;
        public GroundVariantTint(byte r, byte g, byte b, float strength) { R = r; G = g; B = b; Strength = strength; }
    }

    /// <summary>How a variant's edge is drawn (P-UNITY-GROUND-BANDS-1): Tile = crisp, per tile (today's drawing; the Sentenced floor's scatter); Soft = the gain fades in across the
    /// band's boundary and the boundary is ragged (the decoration bands: every code the server's rules lay).</summary>
    public enum GroundVariantEdge { Tile, Soft }

    /// <summary>Variant (MapBlob.GroundVariants cell; 1..8 in the shipped rules) to ground look, per region (wire region id 1 fire, 2 sentenced, 3 plague, 4 frost, 5 holy).
    /// 1 and 2 are the zone's fallback rings (darker and lighter), 3-6 the landmark bands (warmer, blue-cooler, teal-cooler, golden), 7 water and 8 mud.
    /// All modulate the base ground (GroundVariantTint is a per-channel gain, byte 128 neutral), so the ground's texture and light stay.</summary>
    public static class GroundVariantLook
    {
        // The look is a gain, not a colour (see GroundTint): texel byte 128 is neutral, and a texel is (gain * 128) per channel at full strength.
        // Rel is each band's relative gain at strength 1 (1 darker, 2 lighter, 3..6 hue bands); Strength[region - 1][variant - 1] scales it per zone,
        // because the zone light and the ground's own brightness make the same gain read very differently (dark Fire about twice Holy). Chosen on rendered pixels.
        static readonly float[][] Rel =
        {
            new[] { .55f, .55f, .55f }, new[] { 1.6f, 1.6f, 1.6f }, new[] { 1.9f, .69f, .42f }, new[] { .50f, .66f, 1.30f }, new[] { .5f, 1.3f, 1.25f }, new[] { 1.42f, 1.12f, .46f },
        };
        // Region 2 (the second row) has fixed tints for its variants 1, 4 and 5 (see TryTint), so those three strengths of that row are not read.
        static readonly float[][] Strength =
        {
            new[] { .50f, .44f, .21f, .26f, .33f, .24f }, new[] { .40f, .34f, .13f, .21f, .17f, .24f }, new[] { .60f, .50f, .26f, .28f, .40f, .40f },
            new[] { .32f, .26f, .15f, .14f, .24f, .14f }, new[] { .30f, .25f, .11f, .16f, .15f, .18f },
        };
        static byte ToByte(float gain) { return (byte)(int)(gain * 128f + .5f); }

        /// <summary>The edge kind of this variant in this region: every code with a look is a band the server's rules lay (rings, landmark bands, marsh bands), so Soft; a code without a look
        /// (0, above 8, or an unknown region) is Tile. The Sentenced scatter has no code: it is client-rolled in GroundTint.Bake and always drawn crisp. A new variant code is one row in TryGet.</summary>
        public static GroundVariantEdge EdgeOf(int region, byte variant) { return TryGet(region, variant, out _) ? GroundVariantEdge.Soft : GroundVariantEdge.Tile; }

        public static bool TryGet(int region, byte variant, out GroundVariantTint tint)
        {
            tint = default(GroundVariantTint);
            if (variant < 1 || variant > 8 || region < 1 || region > 5) return false;
            if (variant == 7) { tint = new GroundVariantTint(ToByte(.6f), ToByte(1.0f), ToByte(1.8f), 1f); return true; }
            if (variant == 8) { tint = new GroundVariantTint(ToByte(1.46f), ToByte(.95f), ToByte(.70f), 1f); return true; }
            if (region == 2 && variant == 1) { tint = new GroundVariantTint(ToByte(.80f), ToByte(.71f), ToByte(.60f), 1f); return true; }
            // No cool band on dead grass: where other lands turn blue or teal, this one shows its earth.
            if (region == 2 && variant == 4) { tint = new GroundVariantTint(ToByte(.87f), ToByte(.80f), ToByte(.72f), 1f); return true; }
            if (region == 2 && variant == 5) { tint = new GroundVariantTint(ToByte(.90f), ToByte(.80f), ToByte(.70f), 1f); return true; }
            var rel = Rel[variant - 1]; float a = Strength[region - 1][variant - 1];
            tint = new GroundVariantTint(ToByte(1 + a * (rel[0] - 1)), ToByte(1 + a * (rel[1] - 1)), ToByte(1 + a * (rel[2] - 1)), 1f);
            return true;
        }
    }
}
