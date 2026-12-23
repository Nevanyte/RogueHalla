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
                    z=(float)random.NextDouble()*4-2;
                // The sun's ray over the ground, in tiles per tile of height: it turns with the region.
                var ray=new Vector2((float)random.NextDouble()*2-1,(float)random.NextDouble()*2-1);
                var relative=pitch*new Vector3(x,h,z);
                var projected=(Vector3)project.Invoke(null,new object[] { relative,ray });
                Assert.That(projected.x,Is.EqualTo(x+ray.x*h).Within(.0001f));
                Assert.That(projected.y,Is.EqualTo(z-ray.y*h).Within(.0001f));
                Assert.That(projected.z,Is.EqualTo(h).Within(.0001f));
            }
        }

    }
}

