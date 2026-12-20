using NUnit.Framework;
using System;
using System.Reflection;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedAfterglowOracleTests
    {
        [Test]
        public void OnlyAnUnlitVisibleStatusGetsItsOwnBriefLight()
        {
            var type = typeof(ArenaView).Assembly.GetType("Roguehalla.Client.CombatContactLight");
            Assert.NotNull(type, "The cast spark has no way to yield to an existing contact light.");
            var q = Activator.CreateInstance(type);
            var offer = type.GetMethod("Offer");
            var hit = type.GetMethod("ObserveHit");
            var take = type.GetMethod("TryTake");
            Assert.NotNull(offer);
            Assert.NotNull(hit);
            Assert.NotNull(take);
            var at = new Vector3(14, -18, 0);
            offer.Invoke(q, new object[] { 5u, (byte)1, -1 });
            offer.Invoke(q, new object[] { 7u, (byte)3, -1 });
            hit.Invoke(q, new object[] { 5u, null, at, 2f });
            Assert.IsFalse((bool)take.Invoke(q, new object[] { 2.01f, at, null }));
            Assert.IsTrue((bool)take.Invoke(q, new object[] { 2.01f, at, null }));
            Assert.IsFalse((bool)take.Invoke(q, new object[] { 2.01f, at, null }));
            var apply = typeof(ArenaView).GetMethod("FlushContactLights", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(apply);
        }
    }
}
