using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedRipplesOracleTests
    {
        [Test]
        public void ATravellingFrontSeparatesFromTheFootWithoutAnotherSheet()
        {
            var type = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceWaves", true);
            const BindingFlags inner = BindingFlags.NonPublic | BindingFlags.Instance;
            var old = Shader.GetGlobalTexture("_RhWakeSheet");
            var rect = Shader.GetGlobalVector("_RhWakeRect");
            Func<float, float, SurfaceKind> sample = (x, y) => SurfaceKind.ShallowWater;
            var water = Activator.CreateInstance(type, inner, null, new object[] { sample }, null);
            try
            {
                type.GetMethod("Push", inner).Invoke(water, new object[] { 10.5f, 10.5f, 1f, 0f, 1f, 1f });
                for (int k = 0; k < 6; k++)
                    type.GetMethod("Tick", inner).Invoke(water, new object[] { 1f / 24, 10.5f, 10.5f });
                var sheet = (Texture2D)Shader.GetGlobalTexture("_RhWakeSheet");
                Assert.NotNull(sheet);
                var colours = sheet.GetPixels32();
                Assert.AreEqual(10000, colours.Length);
                Assert.AreEqual(0, colours[10 * 100 + 10].a, "Still water has no crest.");
                int raised = 0;
                for (int y = 42; y < 63; y++)
                for (int x = 42; x < 63; x++)
                {
                    if ((x - 52) * (x - 52) + (y - 52) * (y - 52) < 9) continue;
                    if (colours[100 * y + x].a > 10) raised++;
                }
                Assert.Greater(raised, 8, "The wake should travel beyond the initial sole.");
            }
            finally
            {
                ((IDisposable)water).Dispose();
                Shader.SetGlobalTexture("_RhWakeSheet", old);
                Shader.SetGlobalVector("_RhWakeRect", rect);
            }
        }
    }
}
