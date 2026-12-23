using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>The chosen champion over the sliding landscape: a live idle figure in front of an ink painting of the same champion
    /// in the middle of their signature attack. It shows the choice made elsewhere and takes no clicks.
    ///
    /// After a pick (seconds): the old ink is wiped away, the strokes run along their paths, the painting and the champion are brushed on,
    /// the champion performs the attack once and the splashes burst as it lands. Reduced motion shows the finished picture at once.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ChampionSplash : MonoBehaviour
    {
        const float WipeTime = .20f, RaiseAt = .16f, StrikeAt = .52f, Finished = 99f;
        const float LowInterval = 1 / 15.5f, IdleInterval = 1 / 31f;
        /// <summary>Where the boots stand: share of the area's height above its foot.</summary>
        const float Ground = .055f;
        /// <summary>Below this height of the area (HUD units) the short line under the name is left out.</summary>
        const float RoomForLine = 420f;

        /// <summary>The part of the stage the picture may use, right of the panel.</summary>
        public RectTransform Frame { get; private set; }
        public int Faction { get; private set; } = 4;
        public bool IsVisible { get; private set; }
        /// <summary>The model that is drawn, by its resource name.</summary>
        public string Champion { get; private set; } = "";
        /// <summary>The live champion, clear around the figure. Null or not created while hidden.</summary>
        public RenderTexture Figure { get; private set; }
        /// <summary>The champion in ink at the height of the attack, clear around the figure. Null or not created while hidden.</summary>
        public RenderTexture Painting { get; private set; }
        /// <summary>True while the live champion performs the attack.</summary>
        public bool Acting { get; private set; }
        /// <summary>How often the live champion has been drawn.</summary>
        internal int Draws { get; private set; }

        static readonly int ClockId = Shader.PropertyToID("_Clock"), WipeId = Shader.PropertyToID("_Wipe"), DriftId = Shader.PropertyToID("_Drift"),
            PalId = Shader.PropertyToID("_Pal"), ShowId = Shader.PropertyToID("_Show"), WayId = Shader.PropertyToID("_Way"), SoakId = Shader.PropertyToID("_Soak"),
            WetId = Shader.PropertyToID("_Wet"), PaperId = Shader.PropertyToID("_Paper"), ReachId = Shader.PropertyToID("_Reach");

        RawImage _wash, _painting, _figure;
        InkSheet _back, _mid, _front, _title;
        TMP_Text _house, _line;
        RectTransform _words;
        Material _marks, _washInk, _paintInk, _figureInk;
        Texture2D _ink;
        RenderTexture _washPicture;
        SplashStudio _studio;
        int _shown = -1;
        bool _still, _raised, _struck, _failed, _leaving, _stale;
        float _picked, _left, _drawn = float.NegativeInfinity;
        /// <summary>Screen pixels per HUD unit; nothing is sized until the stage has one.</summary>
        internal float PixelsPerUnit;

        public void Initialize(Transform parent)
        {
            Frame = HudUi.Box(parent, "ChampionSplash", HudAnchor.TopLeft, 0, 0, 100, 100);
            var brush = Resources.Load<Shader>("Splash/Brush"); var picture = Resources.Load<Shader>("Splash/Picture");
            _failed = !brush || !brush.isSupported || !picture || !picture.isSupported;
            if (!_failed)
            {
                _marks = new Material(brush) { name = "Splash marks" };
                _washInk = new Material(picture) { name = "Splash wash" }; _paintInk = new Material(picture) { name = "Splash ink" }; _figureInk = new Material(picture) { name = "Splash figure" };
                _wash = Picture("Wash", _washInk);
                _back = InkSheet.Open(Frame, "InkBehind", _marks);
                _painting = Picture("Painting", _paintInk);
                _mid = InkSheet.Open(Frame, "InkBetween", _marks);
                _figure = Picture("Champion", _figureInk);
                _front = InkSheet.Open(Frame, "InkBefore", _marks);
                _title = InkSheet.Open(Frame, "InkName", _marks);
            }
            _words = HudUi.At(Frame, "ChampionWords", 0, 0, 100, 40);
            _house = LaunchUi.Text(_words, "ChampionName", 0, 0, 100, 20, "", 17f, Color.white, TextAlignmentOptions.Center, true);
            _line = LaunchUi.Text(_words, "ChampionLine", 0, 20, 100, 18, "", 13.5f, Color.white, TextAlignmentOptions.Center);
            _line.fontStyle |= FontStyles.Italic;
            foreach (var graphic in Frame.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            Frame.gameObject.SetActive(false);
        }

        RawImage Picture(string name, Material material)
        {
            var image = HudUi.At(Frame, name, 0, 0, 10, 10).gameObject.AddComponent<RawImage>();
            image.material = material; image.raycastTarget = false; image.enabled = false;
            return image;
        }

        public void ApplyArea(float x, float y, float width, float height)
        {
            HudUi.Place(Frame, HudAnchor.TopLeft, x, y, width, height);
            _stale = true;
        }

        public void SetFaction(int faction) => Faction = Mathf.Clamp(faction, 0, 4);

        public void SetVisible(bool visible)
        {
            if (!Frame) return;
            IsVisible = visible;
            if (Frame.gameObject.activeSelf != visible) Frame.gameObject.SetActive(visible);
            if (!visible) Release();
        }

        /// <summary>Brings the picture to a moment. The view calls it every frame with unscaled time.</summary>
        public void Draw(float now, bool still)
        {
            if (!IsVisible || !Frame || PixelsPerUnit <= 0f) return;
            bool relax = still != _still; _still = still;
            if (_shown != Faction)
            {
                if (_shown < 0 || still || _failed) Begin(now);
                else if (!_leaving) { _leaving = true; _left = now; }
                else if (now - _left >= WipeTime) Begin(now);
            }
            else if (_leaving && now - _left >= WipeTime) Begin(now);   // changed back before the ink was gone
            if (_failed) return;
            try { Paint(now, relax); }
            catch (Exception e)
            {
                _failed = true; Release(); ShowWords(1f);
                Debug.LogWarning("The champion splash is shown without its picture. " + e.Message);
            }
        }

        void Begin(float now)
        {
            _shown = Faction; _leaving = _raised = _struck = false; _picked = now; Acting = false;
            var hand = SplashHand.Of(_shown); var info = LaunchCopy.Champions[_shown];
            _house.text = info.Name + " · " + info.House + " · " + info.Weapon; _line.text = info.Line;
            _house.color = hand.Colours[SplashHand.Paper]; _line.color = Color.Lerp(hand.Colours[SplashHand.Paper], hand.Colours[SplashHand.Light], .55f);
            _stale = true;
        }

        /// <summary>Makes whatever is missing: at the first pick, after a resize, after the menu was away.</summary>
        void Prepare(float now)
        {
            var hand = SplashHand.Of(_shown);
            float unit = Frame.rect.height, pixels = unit * PixelsPerUnit * (Quality.Preset == ShowcaseQuality.Low ? .7f : 1f);
            int high = Mathf.Clamp(Mathf.RoundToInt(pixels * SplashStudio.PictureHigh), 256, 1280), side = Mathf.Clamp(Mathf.RoundToInt(pixels * hand.Size), 256, 1280);
            if (_studio == null) _studio = new SplashStudio();
            if (!_ink) _ink = Resources.Load<Texture2D>("Splash/Ink") ?? throw new InvalidOperationException("Missing splash ink");
            bool seat = _studio.Sitter != Names[_shown];
            if (seat) _studio.Seat(_shown);
            Champion = _studio.Sitter;
            Figure = Sized(Figure, "Splash figure", Mathf.RoundToInt(high * SplashStudio.PictureWide / SplashStudio.PictureHigh), high, 24, Quality.Preset == ShowcaseQuality.Low ? 2 : 4, out _);
            Painting = Sized(Painting, "Splash painting", side, side, 0, 1, out bool blank);
            _washPicture = Sized(_washPicture, "Splash wash", 512, 384, 0, 1, out bool dry);
            if (seat || blank || dry) { _studio.Paint(Painting, now); _studio.Wash(_washPicture); }
            _figure.texture = Figure; _painting.texture = Painting; _wash.texture = _washPicture;
            _figure.enabled = _painting.enabled = _wash.enabled = true;

            _marks.SetVectorArray(PalId, hand.Palette);
            Vector2 way = hand.Flow.normalized; if (hand.Mirror) way.x = -way.x;
            _washInk.SetVector(WayId, new Vector2(.9f, .3f)); _paintInk.SetVector(WayId, way); _figureInk.SetVector(WayId, new Vector2(.15f, .95f));
            _paintInk.SetVector(WetId, hand.Palette[SplashHand.Ink]); _figureInk.SetVector(WetId, hand.Palette[SplashHand.Ink]);
            Vector4 paper = hand.Palette[SplashHand.Paper]; paper.w = hand.Bare; _figureInk.SetVector(PaperId, paper); _figureInk.SetFloat(ReachId, .0052f);
            _back.Show(_ink, hand.Back); _mid.Show(_ink, hand.Mid); _front.Show(_ink, hand.Front); _title.Show(_ink, hand.Title(_shown));
            Lay(hand, unit);
            _stale = false; _drawn = float.NegativeInfinity;
        }

        static readonly string[] Names = { "Eldra", "Varr", "Moss", "Torven", "Solvi" };

        static RenderTexture Sized(RenderTexture picture, string name, int width, int height, int depth, int samples, out bool blank)
        {
            blank = false;
            if (picture && picture.width == width && picture.height == height && picture.antiAliasing == samples)
            {
                if (picture.IsCreated()) return picture;
            }
            else
            {
                Free(ref picture);
                picture = new RenderTexture(width, height, depth, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { name = name, hideFlags = HideFlags.HideAndDontSave, antiAliasing = samples, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false };
            }
            blank = true;
            if (!picture.Create()) throw new InvalidOperationException("No surface for the " + name);
            return picture;
        }

        /// <summary>Puts every layer in place. One unit is the area's height; the champion's feet are the origin.</summary>
        void Lay(SplashHand hand, float unit)
        {
            float width = Frame.rect.width;
            // Room for the cloak on the left; the painting and the name take the rest. A narrow area brings them behind the champion.
            float feet = Mathf.Min(.50f * unit, width * .37f), foot = Ground * unit;
            void Put(RawImage image, float x, float y, float w, float h) =>
                HudUi.Place(image.rectTransform, HudAnchor.BottomLeft, feet + (x - w * .5f) * unit, foot + (y - h * .5f) * unit, w * unit, h * unit);
            Put(_figure, 0, SplashStudio.PictureHigh * .5f - SplashStudio.Feet, SplashStudio.PictureWide, SplashStudio.PictureHigh);
            float near = Mathf.Clamp01((width / unit - .95f) / .55f), reach = Mathf.Lerp(.55f, 1f, near);
            Put(_painting, hand.Centre.x * reach, hand.Centre.y, hand.Size, hand.Size);
            _painting.uvRect = hand.Mirror ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1);
            Put(_wash, hand.Wash.x * reach, hand.Wash.y, hand.Wash.width, hand.Wash.height);
            foreach (var sheet in new[] { _back, _mid, _front }) sheet.Fit(new Vector2(feet, foot), unit);

            // The name, low on the right: letters on a black stroke, and two lines of type under them.
            float wide = Mathf.Min(width * .46f, unit * .66f), high = wide * .2f, floor = MinText;
            bool line = unit >= RoomForLine;
            float big = Mathf.Max(floor, wide * .040f), small = Mathf.Max(floor, wide * .031f), rows = big * 1.35f + (line ? small * 1.4f : 0);
            float left = width - wide - wide * .05f, bottom = foot * .6f + wide * .03f;
            _title.Fit(new Vector2(left + wide * .5f, bottom + rows + high * .5f), wide);
            HudUi.Place(_words, HudAnchor.BottomLeft, left, bottom, wide, rows);
            Set(_house, 0, big * 1.35f, wide, big); Set(_line, big * 1.35f, small * 1.4f, wide, small); _line.enabled = line;
        }

        internal float MinText => Net.Ui.MapMarkScale.MinLabelPx / PixelsPerUnit + .02f;

        static void Set(TMP_Text label, float top, float height, float width, float size)
        {
            HudUi.Place((RectTransform)label.transform.parent, HudAnchor.TopLeft, 0, top, width, height);
            var fit = label.GetComponent<MythicTextScale>();
            if (fit) { fit.BaseSize = size; fit.MinSize = Mathf.Min(fit.MinSize, size); fit.Refit(); } else label.fontSize = size;
        }

        void Paint(float now, bool relax)
        {
            if (_stale || _studio == null || !Figure || !Figure.IsCreated() || !Painting || !Painting.IsCreated() || !_washPicture || !_washPicture.IsCreated())
            {
                // A resize during the wipe keeps the champion that is leaving.
                Prepare(now); relax = true;
            }
            float clock = _still ? Finished : now - _picked, wipe = _leaving ? Mathf.Clamp01((now - _left) / WipeTime) : 0f;
            bool low = Quality.Preset == ShowcaseQuality.Low;
            if (_still) { if (Acting) _studio.Calm(); Acting = false; _raised = _struck = true; }
            else if (!_leaving)
            {
                if (!_raised && clock >= RaiseAt) { _raised = true; _studio.Raise(now, StrikeAt - RaiseAt); }
                if (_raised && !_struck && clock >= StrikeAt) { _struck = true; _studio.Strike(now, _studio.Follow); }
                Acting = _studio.Acting(now);
            }
            _marks.SetFloat(ClockId, clock); _marks.SetFloat(DriftId, _still || low ? 0 : .012f * Frame.rect.height);
            foreach (var material in new[] { _marks, _washInk, _paintInk, _figureInk }) material.SetFloat(WipeId, wipe);
            _washInk.SetFloat(ShowId, Step(clock, 0, .34f)); _paintInk.SetFloat(ShowId, Step(clock, .12f, .34f)); _paintInk.SetFloat(SoakId, 1 - Step(clock, .26f, .34f));
            _figureInk.SetFloat(ShowId, Step(clock, .06f, .26f)); _figureInk.SetFloat(SoakId, 1 - Step(clock, .18f, .34f));
            ShowWords(_leaving ? 1 - wipe : Step(clock, .78f, .3f));
            float wait = _still ? float.PositiveInfinity : low ? LowInterval : Acting || clock < 2f ? 0f : IdleInterval;
            if (!relax && now >= _drawn && now - _drawn < wait) return;
            _studio.Portrait(Figure, now, _still); _drawn = now; Draws++;
        }

        void ShowWords(float alpha) { _house.alpha = _line.alpha = alpha; }
        static float Step(float clock, float start, float time) => Mathf.Clamp01((clock - start) / time);

        static void Free(ref RenderTexture picture)
        {
            if (!picture) return;
            picture.Release(); SculptureCache.Free(picture); picture = null;
        }

        /// <summary>A match, a hub panel or the hall pays nothing for the splash: all it holds goes with it.</summary>
        void Release()
        {
            foreach (var image in new[] { _wash, _painting, _figure }) if (image) { image.texture = null; image.enabled = false; }
            foreach (var sheet in new[] { _back, _mid, _front, _title }) if (sheet) sheet.Show(null, null);
            _studio?.Dispose(); _studio = null;
            var figure = Figure; Free(ref figure); Figure = null;
            var painting = Painting; Free(ref painting); Painting = null;
            Free(ref _washPicture);
            if (_ink) Resources.UnloadAsset(_ink); _ink = null;
            _shown = -1; Champion = ""; Acting = _leaving = false;
        }

        void OnDisable() => Release();

        void OnDestroy()
        {
            Release();
            foreach (var material in new[] { _marks, _washInk, _paintInk, _figureInk }) SculptureCache.Free(material);
        }
    }
}
