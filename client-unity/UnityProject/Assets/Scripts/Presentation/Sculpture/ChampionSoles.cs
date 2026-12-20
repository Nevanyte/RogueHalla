// Generated from pinned CH01 body meshes by Source/soles.py.
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Defines the sole outline and forward axis for each champion's painted boots.</summary>
    internal static class ChampionSoles
    {
        internal sealed class Sole
        {
            internal readonly Vector3[] points;
            internal readonly Vector3 forward;
            internal Sole(Vector3[] p, Vector3 f) { points = p; forward = f; }
        }
        static readonly Sole EldraR = new Sole(new Vector3[] { new Vector3(-0.0362895f, -0.0928000f, -0.0482852f), new Vector3(0.0355816f, -0.0928000f, -0.0231830f), new Vector3(-0.0430640f, -0.0928000f, 0.0587000f), new Vector3(0.0759360f, -0.0928000f, 0.0587000f), new Vector3(-0.0027096f, -0.0928000f, 0.1405830f), new Vector3(0.0691615f, -0.0928000f, 0.1656852f) }, new Vector3(0.0000000f, 0.0000000f, 1.0000000f));
        static readonly Sole EldraL = new Sole(new Vector3[] { new Vector3(-0.0355816f, -0.0928000f, -0.0231830f), new Vector3(0.0362895f, -0.0928000f, -0.0482852f), new Vector3(-0.0759360f, -0.0928000f, 0.0587000f), new Vector3(0.0430640f, -0.0928000f, 0.0587000f), new Vector3(-0.0691615f, -0.0928000f, 0.1656853f), new Vector3(0.0027096f, -0.0928000f, 0.1405830f) }, new Vector3(0.0000000f, 0.0000000f, 1.0000000f));
        static readonly Sole VarrR = new Sole(new Vector3[] { new Vector3(-0.0418424f, -0.0900000f, -0.0524180f), new Vector3(0.0477183f, -0.0900000f, -0.0162620f), new Vector3(-0.0463112f, -0.1000000f, 0.0370389f), new Vector3(0.0784022f, -0.1000000f, 0.0913251f), new Vector3(-0.0152283f, -0.0900000f, 0.1462220f), new Vector3(0.0743324f, -0.0900000f, 0.1823780f) }, new Vector3(0.0000000f, 0.0000000f, 1.0000000f));
        static readonly Sole VarrL = new Sole(new Vector3[] { new Vector3(-0.0477183f, -0.0900000f, -0.0162620f), new Vector3(0.0418424f, -0.0900000f, -0.0524180f), new Vector3(-0.0784022f, -0.1000000f, 0.0913251f), new Vector3(0.0463112f, -0.1000000f, 0.0370389f), new Vector3(-0.0743324f, -0.0900000f, 0.1823780f), new Vector3(0.0152283f, -0.0900000f, 0.1462220f) }, new Vector3(0.0000000f, 0.0000000f, 1.0000000f));
        static readonly Sole MossR = new Sole(new Vector3[] { new Vector3(-0.0374379f, -0.0778500f, -0.0469004f), new Vector3(0.0426954f, -0.0778500f, -0.0145502f), new Vector3(-0.0414363f, -0.0865000f, 0.0331401f), new Vector3(0.0701493f, -0.0865000f, 0.0817119f), new Vector3(-0.0136254f, -0.0778500f, 0.1308302f), new Vector3(0.0665079f, -0.0778500f, 0.1631804f) }, new Vector3(0.0000000f, 0.0000000f, 1.0000000f));
        static readonly Sole MossL = new Sole(new Vector3[] { new Vector3(-0.0426953f, -0.0778500f, -0.0145502f), new Vector3(0.0374379f, -0.0778500f, -0.0469004f), new Vector3(-0.0701493f, -0.0865000f, 0.0817119f), new Vector3(0.0414363f, -0.0865000f, 0.0331401f), new Vector3(-0.0665079f, -0.0778500f, 0.1631804f), new Vector3(0.0136254f, -0.0778500f, 0.1308302f) }, new Vector3(0.0000000f, 0.0000000f, 1.0000000f));
        static readonly Sole TorvenR = new Sole(new Vector3[] { new Vector3(-0.0651599f, -0.0953568f, -0.0787926f), new Vector3(0.0743104f, -0.0953568f, -0.0244443f), new Vector3(-0.0721191f, -0.1059520f, 0.0556753f), new Vector3(0.1220935f, -0.1059520f, 0.1372761f), new Vector3(-0.0237147f, -0.0953568f, 0.2197947f), new Vector3(0.1157557f, -0.0953568f, 0.2741430f) }, new Vector3(0.0000000f, 0.0000000f, 1.0000000f));
        static readonly Sole TorvenL = new Sole(new Vector3[] { new Vector3(-0.0743104f, -0.0953568f, -0.0244443f), new Vector3(0.0651599f, -0.0953568f, -0.0787926f), new Vector3(-0.1220935f, -0.1059520f, 0.1372761f), new Vector3(0.0721191f, -0.1059520f, 0.0556753f), new Vector3(-0.1157557f, -0.0953568f, 0.2741430f), new Vector3(0.0237147f, -0.0953568f, 0.2197947f) }, new Vector3(0.0000000f, 0.0000000f, 1.0000000f));
        static readonly Sole SolviR = new Sole(new Vector3[] { new Vector3(-0.0367736f, -0.1048500f, -0.0460681f), new Vector3(0.0419377f, -0.1048500f, -0.0142920f), new Vector3(-0.0407010f, -0.1165000f, 0.0325520f), new Vector3(0.0689045f, -0.1165000f, 0.0802619f), new Vector3(-0.0133836f, -0.1048500f, 0.1285086f), new Vector3(0.0653277f, -0.1048500f, 0.1602847f) }, new Vector3(0.0000000f, 0.0000000f, 1.0000000f));
        static readonly Sole SolviL = new Sole(new Vector3[] { new Vector3(-0.0419377f, -0.1048500f, -0.0142920f), new Vector3(0.0367736f, -0.1048500f, -0.0460681f), new Vector3(-0.0689045f, -0.1165000f, 0.0802619f), new Vector3(0.0407010f, -0.1165000f, 0.0325520f), new Vector3(-0.0653277f, -0.1048500f, 0.1602847f), new Vector3(0.0133836f, -0.1048500f, 0.1285086f) }, new Vector3(0.0000000f, 0.0000000f, 1.0000000f));
        internal static Sole Get(int role, bool left)
        {
            switch (role)
            {
                case 0: return left ? EldraL : EldraR;
                case 1: return left ? VarrL : VarrR;
                case 2: return left ? MossL : MossR;
                case 3: return left ? TorvenL : TorvenR;
                case 4: return left ? SolviL : SolviR;
                default: return null;
            }
        }
    }
}
