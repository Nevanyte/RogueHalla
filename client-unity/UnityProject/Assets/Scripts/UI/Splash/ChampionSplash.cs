using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The chosen champion over the sliding landscape: live, holding the key pose of their signature attack, in the middle of
    /// slowly moving ink. It shows the choice made elsewhere and takes no clicks.</summary>
    [DisallowMultipleComponent]
    public sealed class ChampionSplash : MonoBehaviour
    {
        /// <summary>The part of the stage the picture may use, right of the panel.</summary>
        public RectTransform Frame { get; private set; }
        public int Faction { get; private set; } = 4;
        public bool IsVisible { get; private set; }
        /// <summary>The model that is drawn, by its resource name.</summary>
        public string Champion { get; private set; } = "";
        /// <summary>The live champion, clear around the figure. Null or not created while hidden.</summary>
        public RenderTexture Figure { get; private set; }
        /// <summary>An inked echo of the pose behind the champion, for those who have one. Null or not created while hidden.</summary>
        public RenderTexture Painting { get; private set; }
        /// <summary>True while the live champion performs the attack.</summary>
        public bool Acting { get; private set; }
        /// <summary>For tests: the champion stands in its plain idle stance instead of the held pose.</summary>
        public bool Plain;

        public void Initialize(Transform parent)
        {
            Frame = HudUi.Box(parent, "ChampionSplash", HudAnchor.TopLeft, 0, 0, 100, 100);
        }

        public void ApplyArea(float x, float y, float width, float height) => HudUi.Place(Frame, HudAnchor.TopLeft, x, y, width, height);
        public void SetFaction(int faction) => Faction = Mathf.Clamp(faction, 0, 4);
        public void SetVisible(bool visible) { IsVisible = visible; if (Frame) Frame.gameObject.SetActive(visible); }
        /// <summary>Brings the picture to a moment. The view calls it every frame with unscaled time.</summary>
        public void Draw(float now, bool still) { }
    }
}
