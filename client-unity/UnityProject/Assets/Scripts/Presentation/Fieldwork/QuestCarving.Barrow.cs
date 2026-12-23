using System.Linq;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>A burial archer for the named Warren hunt. The rig, stance, release, defeat and hit reactions
    /// belong to the confirmed regional bow elite. A single fitted skin changes the appearance only.</summary>
    internal sealed partial class QuestCarving
    {
        // Tools/lore/archer.py writes this figure on the elite's own joints and poses.
        // Only its mesh is kept, so timing and line of fire stay those of the elite.
        // Without a matching figure the elite keeps its usual look.
        internal static Mesh BarrowArcher(FieldRig.Index rig)
        {
            if (rig.id != "RatOgre") return null;
            var source = Resources.Load<TextAsset>("QuestArt/BarrowArcher");
            if (!source) return null;
            FieldRig figure;
            try { figure = new FieldRig(source.bytes); }
            finally { Resources.UnloadAsset(source); }
            var mesh = figure.mesh;
            if (figure.info.id != rig.id || !figure.info.nodes.SequenceEqual(rig.nodes))
            {
                if (Application.isPlaying) Object.Destroy(mesh);
                else Object.DestroyImmediate(mesh);
                return null;
            }
            mesh.name = "The Barrow Archer";
            return mesh;
        }
    }
}
