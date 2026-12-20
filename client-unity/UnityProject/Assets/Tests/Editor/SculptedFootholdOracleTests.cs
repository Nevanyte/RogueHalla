using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedFootholdOracleTests
    {
        [Test]
        public void StoneCanDistinguishFloorAtTheFeetFromTheRaisedWallThatProjectsOverIt()
        {
            var shader = Resources.Load<Shader>("Relief/Stone");
            Assert.IsNotNull(shader);
            var names = Enumerable.Range(0, ShaderUtil.GetPropertyCount(shader))
                .Where(i => ShaderUtil.GetPropertyType(shader, i) == ShaderUtil.ShaderPropertyType.TexEnv)
                .Select(i => ShaderUtil.GetPropertyName(shader, i)).ToList();
            Assert.Contains("_People", names);
            Assert.Contains("_Openings", names);
            Assert.Contains("_Footing", names, "An actor clearing alone cannot tell which side owns the wall.");
        }
    }
}
