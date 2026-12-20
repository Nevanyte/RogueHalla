namespace Roguehalla.Client
{
    /// <summary>Forward the current owner's appearance to the renderer for this arena only.</summary>
    public sealed partial class ArenaView
    {
        internal void Wear(WardrobeLook local)
        {
            if (_actors != null) _actors.OwnerLook = local;
        }
    }
}
