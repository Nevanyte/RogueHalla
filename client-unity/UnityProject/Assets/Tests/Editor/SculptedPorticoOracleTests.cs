using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedPorticoOracleTests
    {
        [Test]
        public void RaisedTempleBasesCanUseTheirOwnPositionWithoutClearingTheRestOfTheSanctum()
        {
            var stone = Resources.Load<Shader>("Relief/Stone");
            Assert.That(stone, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(stone), Is.False);
            int slot = stone.FindPropertyIndex("_TempleBase");
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), "Only the raised base needs this projection rule.");
            Assert.That(stone.GetPropertyDefaultFloatValue(slot), Is.Zero);
            Assert.That(stone.FindPropertyIndex("_People"), Is.GreaterThanOrEqualTo(0));
            Assert.That(stone.FindPropertyIndex("_Footing"), Is.GreaterThanOrEqualTo(0));
        }
    }
}
