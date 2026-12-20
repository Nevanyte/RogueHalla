using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCartographyOracleTests
    {
        [Test]
        public void LiveTacticalBatchUsesThePaintedMapRatherThanTheGeneratedSheet()
        {
            var art = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var before = art.GetValue(null);
            try
            {
                art.SetValue(null, true);
                var sheet = MapGlyphs.Texture;
                Assert.NotNull(sheet);
                Assert.AreEqual("Assets/Resources/HubMapInk/MapBatch.png", AssetDatabase.GetAssetPath(sheet),
                    "The minimap, planning and expanded tactical draws require the painted batch.");
                Assert.AreEqual(MapGlyphs.AtlasSize, sheet.width);
                Assert.AreEqual(MapGlyphs.AtlasSize, sheet.height);
            }
            finally { art.SetValue(null, before); }
        }
    }
}
