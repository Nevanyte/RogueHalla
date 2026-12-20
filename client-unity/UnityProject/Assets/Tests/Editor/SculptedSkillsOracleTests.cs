using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSkillsOracleTests
    {
        static Vector3[] ReadBottle(bool camp)
        {
            var canvas = new InkCanvas(null, false, 1530);
            try
            {
                canvas.Begin(false, false);
                const BindingFlags access = BindingFlags.NonPublic | BindingFlags.Instance;
                var draw = typeof(InkCanvas).GetMethod("Receipt", access);
                object[] input = { InkMove.Potion, Vector3.zero, 1f, .36f, 57u, null };
                if (draw.GetParameters().Length == input.Length + 1)
                {
                    System.Array.Resize(ref input, input.Length + 1);
                    input[input.Length - 1] = camp;
                }
                draw.Invoke(canvas, input);
                var buffer = (Vector3[])typeof(InkCanvas).GetField("_position", access).GetValue(canvas);
                var points = new Vector3[canvas.Used];
                System.Array.Copy(buffer, points, points.Length);
                return points;
            }
            finally { canvas.Dispose(); }
        }

        [Test]
        public void TwoSuccessfulPotionNoticesHaveDifferentSilhouettes()
        {
            var small = ReadBottle(false);
            var camp = ReadBottle(true);
            Assert.That(small, Is.Not.Empty);
            Assert.That(camp, Is.Not.Empty);
            CollectionAssert.AreNotEqual(small, camp, "Both bottles currently draw the same mark.");
        }
    }
}
