using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedShorelineOracleTests
    {
        static string Relief(string file)
        {
            var path = Path.Combine(Application.dataPath, "Resources", "Relief", file);
            string content = Regex.Replace(File.ReadAllText(path), @"//[^\r\n]*|/\*[\s\S]*?\*/", "");
            return Regex.Replace(content, @"\s+", " ");
        }

        [Test]
        public void BankUsesTheGrassWashAndAStillBrokenEdgeForThePool()
        {
            string wash = Regex.Replace(Relief("Landscape.shader"), @"\s+", "");
            StringAssert.Contains("grassCover=smoothstep(", wash,
                "Clay and blades must read separately on the Plague ground.");
            StringAssert.Contains("lerp(reeds.g,reeds.a,", wash);
            StringAssert.Contains("lerp(reeds.r,reeds.b,", wash);
            StringAssert.Contains("bank=4.*reeds.r*(1.-reeds.r)", wash);
            StringAssert.Contains("bank*bankBrush", wash);
            StringAssert.Contains("clayGloss=a.b*(1.-grassCover)*(1.-flow)", wash);
            StringAssert.Contains("clayGloss*(1.-coast)", wash);
        }
    }
}
