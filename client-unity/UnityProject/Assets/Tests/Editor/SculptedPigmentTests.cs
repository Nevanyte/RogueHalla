using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;

public sealed class SculptedPigmentTests
{
    [Test]
    public void ClearCentreAndBoundedEdges()
    {
        Assert.That(PaintedAir.Coverage(0, 0), Is.Zero);
        Assert.That(PaintedAir.Coverage(.65f, -.65f), Is.Zero);
        for (int y = 0; y <= 28; y++)
        for (int x = 0; x <= 48; x++)
        {
            float a = PaintedAir.Coverage(x / 24f - 1f, y / 14f - 1f);
            Assert.That(a, Is.InRange(0f, 1f));
        }
    }

    [TestCase(1.7777778f)]
    [TestCase(.62f)]
    public void TheSameMeshTracksTheViewportAndHoldsItsPhaseDuringReducedMotion(float aspect)
    {
        var root = new GameObject("Wash geometry");
        PaintedAir wash = null;
        try
        {
            var camera = root.AddComponent<Camera>();
            camera.orthographic = true;
            camera.aspect = aspect;
            camera.orthographicSize = 5f;
            wash = new PaintedAir(root.transform);
            var colour = new Color(.2f, .5f, .86f, .4f);
            wash.Follow(camera, colour, true, false, .1f);
            var filter = root.GetComponentInChildren<MeshFilter>();
            var mesh = filter.sharedMesh;
            Assert.AreEqual(49 * 29, mesh.vertexCount);
            Assert.That(mesh.triangles.Length / 3, Is.LessThan(2000));
            var v = mesh.vertices;
            var col = mesh.colors;
            int outside = 0, clear = 0;
            var pigment = SrgbMeshColors.ToLinear((Color32)Color.Lerp(colour, new Color(.88f, .82f, .69f, 1f), .36f));
            for (int i = 0; i < v.Length; i++)
            {
                Assert.That(col[i].a, Is.InRange(0, .102f));
                Assert.AreEqual(pigment.r, col[i].r, .005f);
                if (col[i].a > 0) outside++;
                if (Mathf.Max(Mathf.Abs(v[i].x), Mathf.Abs(v[i].y)) < .33f)
                {
                    Assert.AreEqual(0, col[i].a);
                    clear++;
                }
            }
            Assert.Greater(outside, 500);
            Assert.Greater(clear, 500);
            for (int i = 0; i < 60; i++) wash.Follow(camera, colour, true, true, .1f);
            CollectionAssert.AreEqual(col, mesh.colors);
            Assert.That(filter.transform.localScale.x, Is.EqualTo(10.1f * aspect).Within(.001f));
            for (int i = 0; i < 60; i++) wash.Follow(camera, colour, true, false, .1f);
            Assert.AreSame(mesh, filter.sharedMesh);
            CollectionAssert.AreNotEqual(col, mesh.colors);
            wash.Follow(camera, colour, false, false, .1f);
            Assert.IsFalse(filter.GetComponent<MeshRenderer>().enabled);
            wash.Dispose();
            Assert.IsTrue(filter == null);
            Assert.IsTrue(mesh == null);
        }
        finally { wash?.Dispose(); Object.DestroyImmediate(root); }
    }

    [Test]
    public void OnlyTheScreenGameCameraCanReceivePigment()
    {
        var go = new GameObject("Camera test");
        var target = new RenderTexture(16, 16, 0);
        try
        {
            var camera = go.AddComponent<Camera>();
            go.tag = "MainCamera";
            camera.orthographic = true;
            Assert.That(PaintedAir.AllowsCamera(camera), Is.True);
            camera.targetTexture = target;
            Assert.That(PaintedAir.AllowsCamera(camera), Is.False);
            camera.targetTexture = null;
            go.tag = "Untagged";
            Assert.That(PaintedAir.AllowsCamera(camera), Is.False);
        }
        finally { Object.DestroyImmediate(target); Object.DestroyImmediate(go); }
    }
}
