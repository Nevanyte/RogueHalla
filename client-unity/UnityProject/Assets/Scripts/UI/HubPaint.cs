using Roguehalla.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Paint only. Native controls retain their colors, input, text and focus.</summary>
    internal static class HubPaint
    {
        internal static bool Enabled => Bootstrap.UseSculpture;

        internal static Sprite Portrait(int faction, bool guide = false)
        {
            if (Enabled)
            {
                var painting = HubInkPortraits.Get(faction);
                if (painting != null) return painting;
            }
            return guide ? HubArtworkAssets.FactionPortrait(faction) : PaperHallArt.Portrait(faction);
        }

        internal static Sprite Weapon(WeaponId weapon)
        {
            if (!Enabled) return null;
            switch (weapon)
            {
                case WeaponId.Sword: return PaperHallArt.Get("G.icon.weapon.sword");
                case WeaponId.Bow: return PaperHallArt.Get("G.icon.weapon.bow");
                case WeaponId.Wand: return PaperHallArt.Get("G.icon.weapon.wand");
                case WeaponId.Shield: return PaperHallArt.Get("G.icon.weapon.shield");
                case WeaponId.Axe: return PaperHallArt.Get("G.icon.weapon.axe");
                case WeaponId.Fists: return PaperHallArt.Get("G.icon.weapon.fists");
                default: return null;
            }
        }

        internal static Sprite HouseWeapon(int faction)
        {
            switch (faction)
            {
                case 0: return Weapon(WeaponId.Axe);
                case 1: return Weapon(WeaponId.Sword);
                case 2: return Weapon(WeaponId.Bow);
                case 3: return Weapon(WeaponId.Shield);
                case 4: return Weapon(WeaponId.Wand);
                default: return null;
            }
        }

        static Sprite _edges, _seal;
        static bool _edgeRead, _sealRead;

        static Sprite Ink(bool seal)
        {
            if (seal ? _sealRead : _edgeRead) return seal ? _seal : _edges;
            if (seal) _sealRead = true; else _edgeRead = true;
            var texture = Resources.Load<Texture2D>(seal ? "HubPaint/Seal" : "HubPaint/Edges");
            if (texture == null || texture.width != (seal ? 64 : 512) || texture.height != (seal ? 64 : 256))
                return null;
            var border = seal ? Vector4.zero : new Vector4(44, 36, 44, 36);
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f), 400f, 0, SpriteMeshType.FullRect, border);
            sprite.name = seal ? "Hub vermilion seal" : "Hub dry gold edge";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            if (seal) _seal = sprite; else _edges = sprite;
            return sprite;
        }

        internal static bool Edge(RectTransform rect, float strength)
        {
            if (!Enabled || rect == null) return false;
            var sprite = Ink(false);
            if (sprite == null) return false;
            var child = rect.Find("__HubEdge");
            var image = child == null ? HudUi.Fill(rect, "__HubEdge", Color.white) : child.GetComponent<Image>();
            if (image == null) return false;
            if (child == null) image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            image.sprite = sprite; image.type = Image.Type.Sliced; image.raycastTarget = false;
            image.color = new Color(1, 1, 1, Mathf.Clamp01(strength));
            image.transform.SetAsLastSibling();
            return true;
        }

        static void Stamp(RectTransform rect, bool visible, bool role)
        {
            if (rect == null) return;
            var child = rect.Find("__HubSeal");
            if (!visible) { if (child != null) child.gameObject.SetActive(false); return; }
            var sprite = Ink(true);
            if (sprite == null) return;
            Image image;
            if (child == null)
            {
                var mark = role ? HudUi.At(rect, "__HubSeal", 173, 5, 18, 18) :
                    HudUi.Box(rect, "__HubSeal", HudAnchor.TopRight, 3, 3, 17, 17);
                mark.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                image = mark.gameObject.AddComponent<Image>();
            }
            else image = child.GetComponent<Image>();
            if (image == null) return;
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            image.gameObject.SetActive(true);
        }

        internal static void Selection(Selectable control, bool selected, bool role = false)
        {
            if (!Enabled || control == null) return;
            var rect = control.transform as RectTransform;
            if (Edge(rect, selected ? 1f : .42f)) HudUi.SetFrame(rect, Color.clear);
            Stamp(rect, selected && role, role);
        }

        internal static void Control(Selectable control, bool primary = false)
        {
            if (!Enabled || control == null) return;
            // Preserve the native fill and its contrast in every selectable state. Only the edge receives ink.
            var rect = control.transform as RectTransform;
            if (Edge(rect, primary ? 1f : .42f)) HudUi.SetFrame(rect, Color.clear);
            if (primary) Stamp(rect, true, false);
        }

        internal static void Card(RectTransform rect)
        {
            if (!Enabled || rect == null) return;
            PaperHallArt.Plate(rect.GetComponent<Image>(), "paper:plate.card");
            // Generated gloss and frame children are artwork. A vertical layout would size
            // them like text rows and draw thin stripes through the first line.
            ExcludeFromLayout(rect.Find("Gloss"));
            ExcludeFromLayout(rect.Find("Frame"));
        }

        static void ExcludeFromLayout(Transform child)
        {
            if (child == null) return;
            var item = child.GetComponent<LayoutElement>() ?? child.gameObject.AddComponent<LayoutElement>();
            item.ignoreLayout = true;
        }

        // The wash is decoration behind the native frame, labels and controls.
        internal static void Wash(RectTransform rect, string key)
        {
            if (!Enabled || rect == null) return;
            var sprite = PaperHallArt.Get(key);
            var existing = rect.Find("__HubPaint");
            if (sprite == null)
            {
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }
            Image image;
            if (existing == null)
            {
                image = HudUi.Fill(rect, "__HubPaint", Color.white);
                var child = image.rectTransform;
                child.anchorMin = Vector2.zero; child.anchorMax = Vector2.one;
                child.offsetMin = child.offsetMax = Vector2.zero;
                child.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                child.SetAsFirstSibling();
            }
            else image = existing.GetComponent<Image>();
            if (image == null) return;
            image.gameObject.SetActive(true);
            image.sprite = sprite; image.type = Image.Type.Sliced;
            // Only the ivory plates need a dark tint. Leave the original blue gradients visible.
            bool ivory = key == "screen:plate.profile" || key == "screen:plate.shop" ||
                key == "screen:plate.account.recovery";
            image.color = ivory ? new Color(.125f, .17f, .265f) : Color.white;
            image.raycastTarget = false;
            if (Edge(rect, .9f)) HudUi.SetFrame(rect, Color.clear);
        }

        internal static void PaintIcon(Image image, Sprite sprite)
        {
            if (image == null || sprite == null) return;
            image.sprite = sprite;
            var color = image.color;
            color.r = color.g = color.b = 1f;
            image.color = color;
            image.preserveAspect = true;
        }

        internal static void LaunchMark(Image image, LaunchIcon icon)
        {
            if (!Enabled) return;
            PaintIcon(image, PaperHallArt.Get("launch:" + icon));
        }

        // Only known catalog IDs receive art. Unknown or unavailable records stay text-only.
        internal static void AchievementMark(TMPro.TMP_Text text, string id)
        {
            if (!Enabled || text == null) return;
            var sprite = string.IsNullOrEmpty(id) ? null : PaperHallArt.Get("G.award." + id.Replace('_', '.'));
            var parent = text.transform.parent;
            var existing = parent.Find("__AchievementPaint");
            Image image = existing == null ? null : existing.GetComponent<Image>();
            if (sprite != null && image == null)
            {
                var rect = HudUi.Box(parent, "__AchievementPaint", HudAnchor.TopLeft, 10, 7, 42, 42);
                rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                image = rect.gameObject.AddComponent<Image>();
                image.raycastTarget = false; image.preserveAspect = true;
            }
            if (image != null) { image.sprite = sprite; image.gameObject.SetActive(sprite != null); }
            var margin = text.margin;
            margin.x = sprite == null ? 0 : 48;
            text.margin = margin;
        }

        internal static void InsetLabel(Button button)
        {
            if (!Enabled || button == null) return;
            var label = button.GetComponentInChildren<TMPro.TMP_Text>();
            if (label == null) return;
            label.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
            var offset = label.rectTransform.offsetMin;
            offset.x = 48f;
            label.rectTransform.offsetMin = offset;
        }

        internal static void WeaponChoice(Button button, string id)
        {
            WeaponId weapon;
            switch (id)
            {
                case "sword": weapon = WeaponId.Sword; break;
                case "bow": weapon = WeaponId.Bow; break;
                case "wand": weapon = WeaponId.Wand; break;
                case "shield": weapon = WeaponId.Shield; break;
                case "axe": weapon = WeaponId.Axe; break;
                case "fists": weapon = WeaponId.Fists; break;
                default: return;
            }
            var sprite = Weapon(weapon);
            if (sprite == null || button == null) return;
            var rect = HudUi.Box(button.transform, "WeaponPaint", HudAnchor.MiddleLeft, 4f, 0f, 40f, 40f);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            InsetLabel(button);
        }

        // Keep the original horizontal picker in classic mode. Only narrow sculpture
        // panels use multiple rows, and the existing scroll view owns their scrolling.
        internal static void Choices(RectTransform row, int count, float scale)
        {
            if (!Enabled || row == null || count < 1) return;
            // The guide lives on the parent canvas. Its units differ from the launch stage.
            float width = Mathf.Max(100f, row.rect.width);
            float minCellWidth = (count == 5 ? 185 : 154) * Mathf.Max(scale, 1f);
            int capacity = Mathf.Max(1, Mathf.FloorToInt((width - 2f) / (minCellWidth + 6f)));
            int columns = capacity >= count ? count : Mathf.Min(3, capacity);
            var layout = row.GetComponent<GridLayoutGroup>() ?? row.gameObject.AddComponent<GridLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.spacing = new Vector2(6, 6);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = columns;
            float cellHeight = (count == 5 ? 60f : 50f) * Mathf.Max(1f, scale * .8f);
            layout.cellSize = new Vector2((width - 8 - 6 * (columns - 1)) / columns, cellHeight);
            Height(row, 8 + Mathf.CeilToInt((float)count / columns) * (cellHeight + 6) - 6);
        }

        internal static void Height(RectTransform row, float height)
        {
            row.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            var element = row.GetComponent<LayoutElement>();
            if (element != null) { element.minHeight = height; element.preferredHeight = height; }
        }
    }
}
