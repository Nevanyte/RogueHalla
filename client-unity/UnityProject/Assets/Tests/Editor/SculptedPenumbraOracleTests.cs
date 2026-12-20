using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>A posed silhouette projects back to the ground through the figure pitch.</summary>
    public sealed class SculptedPenumbraOracleTests
    {
        static readonly Assembly Client = typeof(ArenaView).Assembly;
        const BindingFlags Flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void ProjectionRecoversFloorAndSunFromFigurePitch()
        {
            var type = Client.GetType("Roguehalla.Client.ProjectedFigureShadow", false);
            Assert.IsNotNull(type, "The current 3D body needs a sun projection independent of the contact ellipse.");
            var project = type.GetMethod("Project", Flags);
            var pitch = Quaternion.Euler(-Mathf.Asin(.78f) * Mathf.Rad2Deg, 0, 0);
            var random = new System.Random(7261);
            for (int i=0;i<1000;i++)
            {
                float x=(float)random.NextDouble()*4-2, h=(float)random.NextDouble()*3,
                    z=(float)random.NextDouble()*4-2, length=(float)random.NextDouble()*1.5f;
                var relative=pitch*new Vector3(x,h,z);
                var projected=(Vector3)project.Invoke(null,new object[] { relative,length });
                Assert.That(projected.x,Is.EqualTo(x+.85f*h*length).Within(.0001f));
                Assert.That(projected.y,Is.EqualTo(z-(.45f/.78f)*h*length).Within(.0001f));
                Assert.That(projected.z,Is.EqualTo(h).Within(.0001f));
            }
        }

    }
}

