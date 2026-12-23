using System;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>The chosen champion over the sliding landscape: the game's own model, standing still in the key pose of its signature
    /// ability, in the middle of ink that flows slowly in one endless loop. It shows the choice made elsewhere and takes no clicks.
    ///
    /// The model is drawn once for each choice and window size. The ink moves in its shader, by the time within the loop alone. A new
    /// choice fades the whole picture out and in. Reduced motion shows the finished picture at once and leaves it still.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ChampionSplash : MonoBehaviour
    {
        /// <summary>Seconds after which the ink is back where it began.</summary>
        public const float LoopSeconds = 24f;
        /// <summary>How often the ink moves in a second on low quality. A loop holds a whole number of these steps.</summary>
        public const float LowSteps = 15f;
        const float FadeOut = .20f, FadeIn = .38f;

        /// <summary>The part of the stage the picture may use, right of the panel.</summary>
        public RectTransform Frame { get; private set; }
        public int Faction { get; private set; } = 4;
        public bool IsVisible { get; private set; }
        /// <summary>The model that is drawn, by its resource name.</summary>
        public string Champion { get; private set; } = "";
        /// <summary>The champion, clear around the figure. Null or not created while hidden.</summary>
        public RenderTexture Figure { get; private set; }
        /// <summary>The held pose in ink, close behind the champion, clear around it. Null or not created while hidden.</summary>
        public RenderTexture Painting { get; private set; }
        /// <summary>For tests: shows the champion's plain idle stance instead of the action pose, for comparison.</summary>
        public bool Plain;
        /// <summary>Screen pixels per HUD unit; nothing is sized until the stage has one.</summary>
        internal float PixelsPerUnit;

        static readonly int LoopId = Shader.PropertyToID("_Loop"), DriftId = Shader.PropertyToID("_Drift"), UnitId = Shader.PropertyToID("_Unit"), SizeId = Shader.PropertyToID("_Size"), PalId = Shader.PropertyToID("_Pal"),
            PaperId = Shader.PropertyToID("_Paper"), ReachId = Shader.PropertyToID("_Reach"), BleedId = Shader.PropertyToID("_Bleed"), StirId = Shader.PropertyToID("_Stir"), FlameId = Shader.PropertyToID("_Flame");
        static readonly string[] Names = { "Eldra", "Varr", "Moss", "Torven", "Solvi" };

        RawImage _wash, _echo, _figure;
        InkSheet _back, _front, _title, _motto, _under;
        InkSheet[] _sheets = new InkSheet[0];
        TMP_Text _house, _line;
        RectTransform _words;
        CanvasGroup _fade;
        Material _marks, _washInk, _echoInk, _figureInk;
        Material[] _inks = new Material[0];
        Texture2D _ink;
        RenderTexture _washPicture;
        SplashStudio _studio;
        int _shown = -1;
        bool _failed, _stale, _plain, _low;
        float _began, _last, _shade, _over, _room = 1, _mottoWide, _unit;
        Vector2 _mottoAt;

        public void Initialize(Transform parent)
        {
            Frame = HudUi.Box(parent, "ChampionSplash", HudAnchor.TopLeft, 0, 0, 100, 100);
            _fade = Frame.gameObject.AddComponent<CanvasGroup>(); _fade.blocksRaycasts = _fade.interactable = false;
            var brush = Resources.Load<Shader>("Splash/Brush"); var picture = Resources.Load<Shader>("Splash/Picture");
            // Without a graphics device, as in headless tests, the champion's name stands alone.
            _failed = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !brush || !brush.isSupported || !picture || !picture.isSupported;
            if (!_failed)
            {
                _marks = new Material(brush) { name = "Splash marks" };
                _washInk = new Material(picture) { name = "Splash wash" }; _echoInk = new Material(picture) { name = "Splash echo" }; _figureInk = new Material(picture) { name = "Splash figure" };
                _inks = new[] { _marks, _washInk, _echoInk, _figureInk };
                _wash = Picture("Wash", _washInk);
                _motto = InkSheet.Open(Frame, "InkMotto", _marks);
                _back = InkSheet.Open(Frame, "InkBehind", _marks);
                _echo = Picture("Echo", _echoInk);
                _figure = Picture("Champion", _figureInk);
                _front = InkSheet.Open(Frame, "InkBefore", _marks);
                _under = InkSheet.Open(Frame, "InkLine", _marks);
                _title = InkSheet.Open(Frame, "InkName", _marks);
                _sheets = new[] { _motto, _back, _front, _under, _title };
            }
            _words = HudUi.At(Frame, "ChampionWords", 0, 0, 100, 40);
            _house = LaunchUi.Text(_words, "ChampionHouse", 0, 0, 100, 20, "", 17f, UiTheme.Current.TextPrimary, TextAlignmentOptions.Center, true);
            _line = LaunchUi.Text(_words, "ChampionLine", 0, 20, 100, 18, "", 13.5f, UiTheme.Current.TextPrimary, TextAlignmentOptions.Center);
            _line.fontStyle |= FontStyles.Italic;
            foreach (var graphic in Frame.GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = false;
                // The painted layers bring their colours with them; of this one their shaders use the alpha alone.
                if (!(graphic is TMP_Text)) graphic.color = UiTheme.Current.TextPrimary;
            }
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

        /// <summary>How far the picture may reach past the area to the window's right edge, in HUD units.</summary>
        internal void SetBleed(float right) { _over = right; _stale = true; }

        /// <summary>Where the wordmark's motto stands, from the area's upper left (y up), and its width.</summary>
        internal void SetMotto(Vector2 centre, float width) { _mottoAt = centre; _mottoWide = width; _stale = true; }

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
            float gone = Mathf.Max(0, now - _last); _last = now;
            if (_shown < 0) _shade = 0;
            else if (_shown != Faction) _shade -= gone / FadeOut;
            else _shade = Mathf.Min(1, _shade + gone / FadeIn);
            if (_shown != Faction && (_shade <= 0 || still || _failed)) { Begin(now); _shade = 0; }
            if (still || _failed) _shade = 1;
            if (still) _began = now;   // the ink will set off from the picture that is shown
            _fade.alpha = Mathf.SmoothStep(0, 1, _shade);
            if (_failed) { if (_stale) Words(Frame.rect.height); _stale = false; return; }
            float ran = now - _began;
            if (Low) ran = Mathf.Floor(ran * LowSteps) / LowSteps;
            try { Paint(Mathf.Repeat(ran / LoopSeconds, 1)); }
            catch (Exception e)
            {
                _failed = _stale = true; _fade.alpha = 1; Release();
                Debug.LogWarning("The champion splash is shown without its picture. " + e.Message);
            }
        }

        static bool Low => Quality.Preset == ShowcaseQuality.Low;

        void Begin(float now)
        {
            _shown = Faction; _began = now;
            var info = LaunchCopy.Champions[_shown];
            _house.text = info.House + " · " + info.Weapon; _line.text = info.Line;
            _stale = true;
        }

        /// <summary>Makes whatever is missing: at the first pick, after a resize or a change of quality, after the menu was away.</summary>
        void Prepare()
        {
            var hand = SplashHand.Of(_shown);
            bool low = _low = Low;
            float high = Frame.rect.height, wide = Frame.rect.width + _over;
            float pixels = Mathf.Clamp(high * PixelsPerUnit * (low ? .7f : 1f), 240, 1280); int across = Mathf.RoundToInt(pixels * wide / high), down = Mathf.RoundToInt(pixels);
            // In a low window the wordmark takes a larger share, and the champion stands smaller, so that raised weapons and paint stay under it.
            _room = Mathf.Clamp(1 - 1.75f * (1 - (1 + (_mottoAt.y - 12) / high) / .85f), .7f, 1);
            if (_studio == null) _studio = new SplashStudio();
            _studio.Room = _room;
            if (!_ink) _ink = Resources.Load<Texture2D>("Splash/Ink");
            if (!_ink) throw new InvalidOperationException("Missing splash ink");
            bool seat = _studio.Name != Names[_shown];
            if (seat) _studio.Seat(_shown);
            Champion = _studio.Name;
            Figure = Sized(Figure, "Splash figure", across, down, 24, low ? 2 : 4, out _);
            Painting = Sized(Painting, "Splash painting", across * 3 / 4, down * 3 / 4, 0, 1, out bool blank);
            _washPicture = Sized(_washPicture, "Splash wash", 512, 384, 0, 1, out bool dry);
            if (seat || blank || dry) { _studio.Paint(Painting); _studio.Wash(_washPicture); }
            _figure.texture = Figure; _echo.texture = Painting; _wash.texture = _washPicture;
            _figure.enabled = _wash.enabled = true; _echo.enabled = hand.EchoShow > 0;

            _marks.SetVectorArray(PalId, hand.Palette); _marks.SetFloat(DriftId, low ? 0 : .012f);
            _washInk.SetFloat(BleedId, 1); _washInk.SetFloat(StirId, .05f); _echoInk.SetFloat(StirId, .012f);
            Vector4 paper = hand.Palette[SplashHand.Paper]; paper.w = hand.Bare; _figureInk.SetVector(PaperId, paper); _figureInk.SetFloat(ReachId, .0030f);
            _back.Show(_ink, hand.Back, low); _front.Show(_ink, hand.Front, low); _title.Show(_ink, hand.Title(_shown)); _motto.Show(_ink, SplashHand.Motto); _under.Show(_ink, SplashHand.Motto);
            Lay(hand, wide, high);
            _figureInk.SetVector(FlameId, _studio.Portrait(Figure, _plain = Plain));
            _stale = false;
        }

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

        /// <summary>Puts every layer in place. The origin is the middle of the picture; one unit is its height, or less where a narrow
        /// window makes the champion smaller, so that ink and figure stay together.</summary>
        void Lay(SplashHand hand, float wide, float high)
        {
            _unit = high * _room / Mathf.Max(1, SplashHand.Wide * high / wide);
            var middle = new Vector2(wide, high * _room) * .5f;
            void Put(RawImage image, Vector2 at, float w, float h) =>
                HudUi.Place(image.rectTransform, HudAnchor.BottomLeft, middle.x + at.x * _unit - w * .5f, middle.y + at.y * _unit - h * .5f, w, h);
            Vector2 rest = new Vector2(0, high * (1 - _room) * .5f / _unit);
            Put(_figure, rest, wide, high);
            Put(_echo, rest + hand.Echo, wide * hand.EchoSize, high * hand.EchoSize);
            Put(_wash, hand.Wash.position, hand.Wash.width * _unit, hand.Wash.height * _unit);
            _back.Fit(middle, _unit); _front.Fit(middle, _unit);
            _motto.Fit(new Vector2(_mottoAt.x, Frame.rect.height + _mottoAt.y), _mottoWide);
            Words(high);
        }

        /// <summary>The name, low on the right: letters on a black stroke, and two lines of type under them.</summary>
        void Words(float high)
        {
            float width = Frame.rect.width, name = Mathf.Min(width * .36f, high * .355f), floor = Net.Ui.MapMarkScale.MinLabelPx / PixelsPerUnit + .02f;
            float big = Mathf.Max(floor, name * .052f), small = Mathf.Max(floor, name * .042f), rows = big * 1.35f + small * 1.4f;
            float words = Mathf.Max(name, small * 17f), centre = width - words * .5f - name * .05f, bottom = high * .035f;
            if (_title) _title.Fit(new Vector2(centre, bottom + rows + name * .1f), name);
            // The last line stands below the name's stroke, on one of its own.
            if (_under) _under.Fit(new Vector2(centre + small * 2.2f, bottom + small * .75f), small * 18.5f);
            HudUi.Place(_words, HudAnchor.BottomLeft, centre - words * .5f, bottom, words, rows);
            Set(_house, 0, big * 1.35f, words, big); Set(_line, big * 1.35f, small * 1.4f, words, small);
        }

        static void Set(TMP_Text label, float top, float height, float width, float size)
        {
            HudUi.Place((RectTransform)label.transform.parent, HudAnchor.TopLeft, 0, top, width, height);
            var fit = label.GetComponent<MythicTextScale>();
            if (fit) { fit.BaseSize = size; fit.MinSize = Mathf.Min(fit.MinSize, size); fit.Refit(); } else label.fontSize = size;
        }

        void Paint(float loop)
        {
            if (_stale || Plain != _plain || Low != _low || _studio == null || !Figure || !Figure.IsCreated() || !Painting || !Painting.IsCreated() || !_washPicture || !_washPicture.IsCreated()) Prepare();
            float unit = Frame.lossyScale.x / Mathf.Max(1e-6f, _back.canvas ? _back.canvas.rootCanvas.transform.lossyScale.x : 1);
            _marks.SetFloat(UnitId, unit); _marks.SetFloat(SizeId, unit * _unit);
            foreach (var material in _inks) material.SetFloat(LoopId, loop);
        }

        static void Free(ref RenderTexture picture)
        {
            if (!picture) return;
            picture.Release(); SculptureCache.Free(picture); picture = null;
        }

        /// <summary>A match, a hub panel or the hall pays nothing for the splash: all it holds goes with it.</summary>
        void Release()
        {
            foreach (var image in new[] { _wash, _echo, _figure }) if (image) { image.texture = null; image.enabled = false; }
            foreach (var sheet in _sheets) if (sheet) sheet.Show(null, null);
            _studio?.Dispose(); _studio = null;
            var figure = Figure; Free(ref figure); Figure = null;
            var painting = Painting; Free(ref painting); Painting = null;
            Free(ref _washPicture);
            if (_ink) Resources.UnloadAsset(_ink); _ink = null;
            _shown = -1; Champion = "";
        }

        void OnDisable() => Release();

        void OnDestroy()
        {
            Release();
            foreach (var material in _inks) SculptureCache.Free(material);
        }
    }
}
