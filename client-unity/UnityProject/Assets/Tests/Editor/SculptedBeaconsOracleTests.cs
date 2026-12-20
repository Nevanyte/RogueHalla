using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedBeaconsOracleTests
    {
        [Test]
        public void AColdBankAndANinthHotLightStillShareTheGrid()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var previous = mode.GetValue(null);
            try
            {
                mode.SetValue(null, true);
                LocalLightField.SetView(14, 11, 7, 6);
                LocalLightField.Begin(12);
                for (int k = 0; k < 8; k++)
                    Assert.True(LocalLightField.Add(14, 11, 1, 4, .08f, .59f, .85f));
                LocalLightField.Push(true, true, true, true, true);
                Assert.AreEqual(1f, Shader.GetGlobalVector("_RhSculptGridInfo").w);
                Assert.True(LocalLightField.Add(14, 11, 1, 4, .8f, .11f, .04f));
                LocalLightField.Push(true, true, true, true, true);
                var info = Shader.GetGlobalVector("_RhSculptGridInfo");
                Assert.AreEqual(9f, info.w, "A full cell needs the field length to recover the omitted lamp.");
                var page = (Texture2D)Shader.GetGlobalTexture("_RhSculptGrid");
                Assert.AreEqual(8192, page.GetRawTextureData<byte>().Length);
            }
            finally
            {
                LocalLightField.Clear();
                LocalLightField.ClearView();
                LocalLightField.Begin(24);
                mode.SetValue(null, previous);
            }
        }
    }
}
