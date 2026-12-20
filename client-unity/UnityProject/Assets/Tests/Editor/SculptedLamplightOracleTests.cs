using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLamplightOracleTests
    {
        [Test]
        public void AStagedTorchReachesTheCellBesideTheFighter()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
            bool before = (bool)mode.GetValue(null);
            try
            {
                mode.SetValue(null, true);
                LocalLightField.Clear();
                LocalLightField.SetView(110, 79, 18, 13);
                LocalLightField.Begin(12);
                Assert.True(LocalLightField.Add(110, 79, 1.6f, 3.5f, 1, .35f, .08f));
                LocalLightField.Push(true, false, false, true, true);
                var info = Shader.GetGlobalVector("_RhSculptGridInfo");
                Assert.Greater(info.w, 0, "A visible lamp needs a non-empty list on the sculpted surfaces.");
                var sheet = (Texture2D)Shader.GetGlobalTexture("_RhSculptGrid");
                int x = Mathf.FloorToInt((110 - info.x) * info.z), y = Mathf.FloorToInt((79 - info.y) * info.z);
                Assert.AreEqual(1, sheet.GetRawTextureData<byte>()[8 * (y * 32 + x)]);
                LocalLightField.Clear();
                Assert.AreEqual(0, Shader.GetGlobalVector("_RhSculptGridInfo").w);
            }
            finally
            {
                LocalLightField.Clear();
                LocalLightField.ClearView();
                mode.SetValue(null, before);
            }
        }
    }
}

