using NUnit.Framework;
using UnityEditor;

namespace Roguehalla.Client.Tests
{
    /// <summary>Guard the import of the Coliseum banner comparison tests with an independent script.</summary>
    public sealed class SculptedStandardOracleTests
    {
        [Test]
        public void ColiseumStandardChecksAreAnImportedEditorScript()
        {
            const string name = "ColiseumStandardPresentationEditModeTests";
            const string path = "Assets/Tests/Editor/" + name + ".cs";
            var id = AssetDatabase.AssetPathToGUID(path);
            Assert.That(id, Has.Length.EqualTo(32), "Unity ignored the banner regression tests during import.");
            Assert.AreEqual(path, AssetDatabase.GUIDToAssetPath(id));
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            Assert.IsNotNull(script);
            var type = script.GetClass();
            Assert.IsNotNull(type);
            Assert.AreEqual(typeof(SculptedStandardOracleTests).Namespace + "." + name, type.FullName);
        }
    }
}
