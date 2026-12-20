using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Offsets and rotations in parent space, with static flame triangles omitted while moving.</summary>
    public sealed partial class RegionRelief
    {
        static FitSpec[] AmbienceSpecs() => new FitSpec[]
        {
            new FitSpec("Prop/fire.vent", "VentBreath", new Vector3(-.07f, .17f, -.09f), 0f, 0.48f,
                new[] {"Amb_73", "Amb_74", "Amb_75"}, System.Array.Empty<int>()),
            new FitSpec("Prop/fire.emberjet", "VentBreath", new Vector3(0.18542f, 0.575f, 0.0f), 0f, 0.48f,
                new[] {"Amb_73", "Amb_74", "Amb_75"}, System.Array.Empty<int>()),
            new FitSpec("Prop/frost.drift", "SnowSkim", new Vector3(-.36f, .638f, .05f), 0f, 0.74f,
                new[] {"Amb_67", "Amb_68", "Amb_69"}, System.Array.Empty<int>()),
            new FitSpec("Prop/frost.drift2", "SnowSkim", new Vector3(0.1835f, 0.50954f, -0.01369f), 0f, 0.74f,
                new[] {"Amb_67", "Amb_68", "Amb_69"}, System.Array.Empty<int>()),
            new FitSpec("Sanctum/Light", "SunDrift", new Vector3(1.18f, 0.162f, -14.0f), 0f, 0.28f,
                new[] {"Amb_70", "Amb_71", "Amb_72"}, System.Array.Empty<int>()),
            new FitSpec("Warren/Pool0", "BogRipple", new Vector3(9.57151f, 0.0298f, 6.31973f), 0f, 0.42f,
                new[] {"Amb_55", "Amb_56", "Amb_57"}, System.Array.Empty<int>()),
            new FitSpec("Warren/Pool0", "BogRipple", new Vector3(-6.49376f, 0.03035f, 9.58351f), 0f, 0.42f,
                new[] {"Amb_55", "Amb_56", "Amb_57"}, System.Array.Empty<int>()),
            new FitSpec("Warren/Pool0", "BogRipple", new Vector3(7.33285f, 0.02929f, -9.54312f), 0f, 0.42f,
                new[] {"Amb_55", "Amb_56", "Amb_57"}, System.Array.Empty<int>()),
            new FitSpec("Prop/sent.lantern", "GarnetWick", new Vector3(0f, 1.25f, 0.18f), 0f, 0.14f,
                new[] {"Amb_64", "Amb_65", "Amb_66"}, System.Array.Empty<int>()),
            new FitSpec("Grand/Gate_N_Dressing", "BrazierTongue", new Vector3(-2.5f, 2.6f, -17.5f), 0f, 0.2f,
                new[] {"Amb_58", "Amb_59", "Amb_60"}, new[] {168, 169, 170, 171, 172, 173, 174, 175, 176, 177, 178, 179, 180, 181, 182, 183, 184, 185, 186, 187, 188, 189, 190, 191, 192}),
            new FitSpec("Grand/Gate_N_Dressing", "ClothFray", new Vector3(-2.5f, 0.58694f, -17.978f), 0f, 0.13f,
                new[] {"Amb_61", "Amb_62", "Amb_63"}, System.Array.Empty<int>()),
            new FitSpec("Grand/Gate_N_Dressing", "BrazierTongue", new Vector3(2.5f, 2.6f, -17.5f), 0f, 0.2f,
                new[] {"Amb_58", "Amb_59", "Amb_60"}, new[] {469, 470, 471, 472, 473, 474, 475, 476, 477, 478, 479, 480, 481, 482, 483, 484, 485, 486, 487, 488, 489, 490, 491, 492, 493}),
            new FitSpec("Grand/Gate_N_Dressing", "ClothFray", new Vector3(2.5f, 0.58694f, -17.978f), 0f, 0.13f,
                new[] {"Amb_61", "Amb_62", "Amb_63"}, System.Array.Empty<int>()),
            new FitSpec("Grand/Gate_E_Dressing", "BrazierTongue", new Vector3(17.5f, 2.6f, -2.5f), -90f, 0.2f,
                new[] {"Amb_58", "Amb_59", "Amb_60"}, new[] {168, 169, 170, 171, 172, 173, 174, 175, 176, 177, 178, 179, 180, 181, 182, 183, 184, 185, 186, 187, 188, 189, 190, 191, 192}),
            new FitSpec("Grand/Gate_E_Dressing", "ClothFray", new Vector3(17.978f, 0.58694f, -2.5f), -90f, 0.13f,
                new[] {"Amb_61", "Amb_62", "Amb_63"}, System.Array.Empty<int>()),
            new FitSpec("Grand/Gate_E_Dressing", "BrazierTongue", new Vector3(17.5f, 2.6f, 2.5f), -90f, 0.2f,
                new[] {"Amb_58", "Amb_59", "Amb_60"}, new[] {469, 470, 471, 472, 473, 474, 475, 476, 477, 478, 479, 480, 481, 482, 483, 484, 485, 486, 487, 488, 489, 490, 491, 492, 493}),
            new FitSpec("Grand/Gate_E_Dressing", "ClothFray", new Vector3(17.978f, 0.58694f, 2.5f), -90f, 0.13f,
                new[] {"Amb_61", "Amb_62", "Amb_63"}, System.Array.Empty<int>()),
            new FitSpec("Grand/Gate_S_Dressing", "BrazierTongue", new Vector3(2.5f, 2.6f, 17.5f), -180f, 0.2f,
                new[] {"Amb_58", "Amb_59", "Amb_60"}, new[] {168, 169, 170, 171, 172, 173, 174, 175, 176, 177, 178, 179, 180, 181, 182, 183, 184, 185, 186, 187, 188, 189, 190, 191, 192}),
            new FitSpec("Grand/Gate_S_Dressing", "ClothFray", new Vector3(2.5f, 0.58694f, 17.978f), -180f, 0.13f,
                new[] {"Amb_61", "Amb_62", "Amb_63"}, System.Array.Empty<int>()),
            new FitSpec("Grand/Gate_S_Dressing", "BrazierTongue", new Vector3(-2.5f, 2.6f, 17.5f), -180f, 0.2f,
                new[] {"Amb_58", "Amb_59", "Amb_60"}, new[] {469, 470, 471, 472, 473, 474, 475, 476, 477, 478, 479, 480, 481, 482, 483, 484, 485, 486, 487, 488, 489, 490, 491, 492, 493}),
            new FitSpec("Grand/Gate_S_Dressing", "ClothFray", new Vector3(-2.5f, 0.58694f, 17.978f), -180f, 0.13f,
                new[] {"Amb_61", "Amb_62", "Amb_63"}, System.Array.Empty<int>()),
            new FitSpec("Grand/Gate_W_Dressing", "BrazierTongue", new Vector3(-17.5f, 2.6f, 2.5f), -270f, 0.2f,
                new[] {"Amb_58", "Amb_59", "Amb_60"}, new[] {168, 169, 170, 171, 172, 173, 174, 175, 176, 177, 178, 179, 180, 181, 182, 183, 184, 185, 186, 187, 188, 189, 190, 191, 192}),
            new FitSpec("Grand/Gate_W_Dressing", "ClothFray", new Vector3(-17.978f, 0.58694f, 2.5f), -270f, 0.13f,
                new[] {"Amb_61", "Amb_62", "Amb_63"}, System.Array.Empty<int>()),
            new FitSpec("Grand/Gate_W_Dressing", "BrazierTongue", new Vector3(-17.5f, 2.6f, -2.5f), -270f, 0.2f,
                new[] {"Amb_58", "Amb_59", "Amb_60"}, new[] {469, 470, 471, 472, 473, 474, 475, 476, 477, 478, 479, 480, 481, 482, 483, 484, 485, 486, 487, 488, 489, 490, 491, 492, 493}),
            new FitSpec("Grand/Gate_W_Dressing", "ClothFray", new Vector3(-17.978f, 0.58694f, -2.5f), -270f, 0.13f,
                new[] {"Amb_61", "Amb_62", "Amb_63"}, System.Array.Empty<int>()),
        };
    }
}
