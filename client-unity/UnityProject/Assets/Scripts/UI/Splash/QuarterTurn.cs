using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Turns a picture a quarter to the left inside its own rect, so its upper edge lies on the left.</summary>
    [DisallowMultipleComponent]
    internal sealed class QuarterTurn : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper mesh)
        {
            var v = UIVertex.simpleVert;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref v, i);
                v.uv0 = new Vector4(v.uv0.y, 1f - v.uv0.x);
                mesh.SetUIVertex(v, i);
            }
        }
    }
}
