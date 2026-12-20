// Generated from Understory/Checks/Bindings.json by Atlas/Source/meshbook.py.
namespace Roguehalla.Client
{
    /// <summary>Maps decoration names to the authored set of 3D models.</summary>
    public sealed partial class RegionRelief
    {
        static string ModelKey(string key)
        {
            switch (key)
            {
                case "fire.basalt": return "fire.basalt.ledge";
                case "fire.rocks": return "fire.scree";
                case "frost.crag": return "frost.rock2";
                case "frost.flurry": return "frost.drift";
                case "frost.shelf": return "frost.rock";
                case "frost.snowbank": return "frost.drift";
                case "holy.brazier": return "temple.brazier";
                case "holy.hedge": return "holy.shrub";
                case "holy.turf": return "holy.grass";
                case "plague.bush": return "plague.willow.bush";
                case "plague.fungus": return "plague.mushroom";
                case "plague.reed": return "plague.fern";
                case "plague.root": return "plague.root.fan";
                case "plague.sedge": return "plague.fern";
                case "plague.tree": return "plague.tree.ink";
                case "sent.grave": return "sent.tomb";
                case "sent.lamp": return "sent.lantern";
                case "sent.stump": return "sent.deadtree";
                default: return key;
            }
        }
    }
}
