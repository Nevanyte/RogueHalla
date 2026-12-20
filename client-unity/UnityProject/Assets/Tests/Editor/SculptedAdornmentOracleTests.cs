using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedAdornmentOracleTests
    {
        [Test]
        public void CompactArtHasOneSampledPoseBankForAllWorldForms()
        {
            var data = Resources.Load<TextAsset>("SpellArt/Forms");
            Assert.IsNotNull(data, "Need the new cannon, cage, moving forms and deployment poses in the player.");
            var bytes = data.bytes;
            Assert.Greater(bytes.Length, 16);
            Assert.AreEqual("RHA1", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.AreEqual(11, bytes[4], "Nine forms including three variants of a cage rail.");
            Assert.IsNotNull(Resources.Load<Shader>("SpellArt/Glaze"));
        }
    }
}
