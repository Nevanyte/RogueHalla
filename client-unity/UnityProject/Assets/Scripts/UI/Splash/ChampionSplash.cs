using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>The chosen champion over the sliding landscape: the live model held in the middle of its signature ability, with the
    /// ability painted round it in ink. It shows the choice made elsewhere and takes no clicks.
    ///
    /// On a pick the old ink is wiped away, the strokes run along their paths, the champion is brushed on and performs the ability once.
    /// Then the pose holds and breathes, the colours move slowly, and the ability returns every ten to fourteen seconds. Reduced motion
    /// shows the finished picture at once and leaves it still.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ChampionSplash : MonoBehaviour
    {
        const float WipeTime = .16f, FirstAct = .12f, Finished = 99f, TrailTime = .20f;
        const float LowInterval = 1 / 15.5f, MediumInterval = 1 / 31f;

        /// <summary>The part of the stage the picture may use, right of the panel.</summary>
        public RectTransform Frame { get; private set; }
        public int Faction { get; private set; } = 4;
        public bool IsVisible { get; private set; }
        /// <summary>The model that is drawn, by its resource name.</summary>
        public string Champion { get; private set; } = "";
        /// <summary>The live champion, clear around the figure. Null or not created while hidden.</summary>
        public RenderTexture Figure { get; private set; }
        /// <summary>The held pose in ink, close behind the champion, clear around it. Null or not created while hidden.</summary>
        public RenderTexture Painting { get; private set; }
        /// <summary>True while the live champion performs the ability.</summary>
        public bool Acting { get; private set; }
        /// <summary>Shows the champion's plain idle stance instead of the action pose, for comparison.</summary>
        public bool Plain;
        /// <summary>How often the live champion has been drawn.</summary>
        internal int Draws { get; private set; }
        /// <summary>Screen pixels per HUD unit; nothing is sized until the stage has one.</summary>
        internal float PixelsPerUnit;

        static readonly int ClockId = Shader.PropertyToID("_Clock"), WipeId = Shader.PropertyToID("_Wipe"), DriftId = Shader.PropertyToID("_Drift"), LiveId = Shader.PropertyToID("_Live"),
            UnitId = Shader.PropertyToID("_Unit"), PalId = Shader.PropertyToID("_Pal"), ShowId = Shader.PropertyToID("_Show"), WayId = Shader.PropertyToID("_Way"), SoakId = Shader.PropertyToID("_Soak"),
            WetId = Shader.PropertyToID("_Wet"), PaperId = Shader.PropertyToID("_Paper"), ReachId = Shader.PropertyToID("_Reach"), BleedId = Shader.PropertyToID("_Bleed");
        static readonly string[] Names = { "Eldra", "Varr", "Moss", "Torven", "Solvi" };

        RawImage _wash, _echo, _figure;
        InkSheet _back, _burstBack, _trail, _front, _burst, _title, _motto;
        InkSheet[] _sheets = new InkSheet[0];
        TMP_Text _house, _line;
        RectTransform _words;
        Material _marks, _burstMarks, _washInk, _echoInk, _figureInk;
        Texture2D _ink;
        RenderTexture _washPicture;
        SplashStudio _studio;
        int _shown = -1, _acts;
        bool _still, _landed, _failed, _leaving, _stale, _plain;
        float _picked, _left, _act, _landedAt, _drawn = float.NegativeInfinity, _over, _room = 1, _mottoWide, _unit;
        Vector2 _mottoAt;
        readonly List<Vector3> _path = new List<Vector3>();
        readonly InkMark[] _swing = { SplashHand.Stroke(SplashHand.Sweep, SplashHand.Light, SplashHand.Body, .10f, -9, .1f, .25f, 0, 0, 0, 0) };

        public void Initialize(Transform parent)
        {
            Frame = HudUi.Box(parent, "ChampionSplash", HudAnchor.TopLeft, 0, 0, 100, 100);
            var brush = Resources.Load<Shader>("Splash/Brush"); var picture = Resources.Load<Shader>("Splash/Picture");
            _failed = !brush || !brush.isSupported || !picture || !picture.isSupported;
            if (!_failed)
            {
                _marks = new Material(brush) { name = "Splash marks" }; _burstMarks = new Material(brush) { name = "Splash burst" };
                _washInk = new Material(picture) { name = "Splash wash" }; _echoInk = new Material(picture) { name = "Splash echo" }; _figureInk = new Material(picture) { name = "Splash figure" };
                _wash = Picture("Wash", _washInk);
                _motto = InkSheet.Open(Frame, "InkMotto", _marks);
                _back = InkSheet.Open(Frame, "InkBehind", _marks);
                _burstBack = InkSheet.Open(Frame, "InkBurstBehind", _burstMarks);
                _echo = Picture("Echo", _echoInk);
                _trail = InkSheet.Open(Frame, "InkTrail", _marks);
                _figure = Picture("Champion", _figureInk);
                _front = InkSheet.Open(Frame, "InkBefore", _marks);
                _burst = InkSheet.Open(Frame, "InkBurst", _burstMarks);
                _title = InkSheet.Open(Frame, "InkName", _marks);
                _sheets = new[] { _motto, _back, _burstBack, _trail, _front, _burst, _title };
            }
            _words = HudUi.At(Frame, "ChampionWords", 0, 0, 100, 40);
            _house = LaunchUi.Text(_words, "ChampionHouse", 0, 0, 100, 20, "", 17f, Color.white, TextAlignmentOptions.Center, true);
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
            bool relax = still != _still || Plain != _plain; _still = still; _plain = Plain;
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
            _shown = Faction; _leaving = _landed = false; _picked = now; _act = now + FirstAct; _acts = 0; _landedAt = float.PositiveInfinity; Acting = false; _path.Clear();
            var hand = SplashHand.Of(_shown); var info = LaunchCopy.Champions[_shown];
            _house.text = info.House + " · " + info.Weapon; _line.text = info.Line;
            _house.color = hand.Colours[SplashHand.Paper]; _line.color = Color.Lerp(hand.Colours[SplashHand.Paper], hand.Colours[SplashHand.Light], .55f);
            _stale = true;
        }

        /// <summary>Makes whatever is missing: at the first pick, after a resize, after the menu was away.</summary>
        void Prepare()
        {
            var hand = SplashHand.Of(_shown);
            bool low = Quality.Preset == ShowcaseQuality.Low;
            float high = Frame.rect.height, wide = Frame.rect.width + _over;
            float pixels = Mathf.Clamp(high * PixelsPerUnit * (low ? .7f : 1f), 240, 1280); int across = Mathf.RoundToInt(pixels * wide / high), down = Mathf.RoundToInt(pixels);
            // In a low window the wordmark takes a larger share, and the champion stands a little smaller under it.
            _room = Mathf.Clamp((1 + (_mottoAt.y - 12) / high) / .85f, .7f, 1);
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

            _marks.SetVectorArray(PalId, hand.Palette); _burstMarks.SetVectorArray(PalId, hand.Palette);
            _washInk.SetVector(WayId, new Vector2(.9f, .3f)); _echoInk.SetVector(WayId, hand.Flow.normalized); _figureInk.SetVector(WayId, new Vector2(.15f, .95f));
            _echoInk.SetVector(WetId, hand.Palette[SplashHand.Ink]); _figureInk.SetVector(WetId, hand.Palette[SplashHand.Ink]);
            Vector4 paper = hand.Palette[SplashHand.Paper]; paper.w = hand.Bare; _figureInk.SetVector(PaperId, paper); _figureInk.SetFloat(ReachId, .0030f);
            _back.Show(_ink, hand.Back); _burstBack.Show(_ink, hand.BurstBack); _front.Show(_ink, hand.Front); _burst.Show(_ink, hand.Burst); _trail.Show(null, null);
            _title.Show(_ink, hand.Title(_shown)); _motto.Show(_ink, SplashHand.Motto);
            Lay(hand, wide, high);
            _stale = false; _drawn = float.NegativeInfinity;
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
            foreach (var sheet in new[] { _back, _burstBack, _trail, _front, _burst }) sheet.Fit(middle, _unit);
            _motto.Fit(new Vector2(_mottoAt.x, Frame.rect.height + _mottoAt.y), _mottoWide);

            // The name, low on the right: letters on a black stroke, and two lines of type under them.
            float width = Frame.rect.width, name = Mathf.Min(width * .36f, high * .355f), floor = Net.Ui.MapMarkScale.MinLabelPx / PixelsPerUnit + .02f;
            float big = Mathf.Max(floor, name * .052f), small = Mathf.Max(floor, name * .042f), rows = big * 1.35f + small * 1.4f;
            float words = Mathf.Max(name, small * 17f), centre = width - words * .5f - name * .05f, bottom = high * .035f;
            _title.Fit(new Vector2(centre, bottom + rows + name * .1f), name);
            HudUi.Place(_words, HudAnchor.BottomLeft, centre - words * .5f, bottom, words, rows);
            Set(_house, 0, big * 1.35f, words, big); Set(_line, big * 1.35f, small * 1.4f, words, small);
        }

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
                Prepare(); relax = true;
            }
            bool low = Quality.Preset == ShowcaseQuality.Low;
            float clock = _still ? Finished : now - _picked, wipe = _leaving ? Mathf.Clamp01((now - _left) / WipeTime) : 0f, act = Act(now);
            Acting = act >= 0;
            float unit = Frame.lossyScale.x / Mathf.Max(1e-6f, _back.canvas ? _back.canvas.rootCanvas.transform.lossyScale.x : 1);
            foreach (var material in new[] { _marks, _burstMarks })
            {
                material.SetFloat(DriftId, _still || low ? 0 : .012f * Frame.rect.height); material.SetFloat(UnitId, unit); material.SetFloat(LiveId, _still ? 0 : now);
            }
            _marks.SetFloat(ClockId, clock); _burstMarks.SetFloat(ClockId, _still ? Finished : now - _landedAt);
            foreach (var material in new[] { _marks, _washInk, _echoInk, _figureInk }) material.SetFloat(WipeId, wipe);
            // The last splash dries up as the next move begins.
            _burstMarks.SetFloat(WipeId, Mathf.Max(wipe, Acting && !_landed && _acts > 0 ? Mathf.Clamp01(act / .22f) : 0));
            _washInk.SetFloat(ShowId, Step(clock, 0, .34f)); _washInk.SetFloat(BleedId, _still ? .5f : .5f + now / 28f);
            _echoInk.SetFloat(ShowId, Step(clock, .10f, .30f));
            _figureInk.SetFloat(ShowId, Step(clock, .02f, .24f)); _figureInk.SetFloat(SoakId, 1 - Step(clock, .12f, .34f));
            ShowWords(_leaving ? 1 - wipe : Step(clock, .78f, .3f));
            float wait = _still ? float.PositiveInfinity : low ? LowInterval : Acting || Quality.Preset == ShowcaseQuality.High ? 0f : MediumInterval;
            if (!relax && now >= _drawn && now - _drawn < wait) return;
            var tip = _studio.Portrait(Figure, now, act, _still, Plain); _drawn = now; Draws++;
            Trail(now, tip);
        }

        /// <summary>Seconds into the running move, or -1 while the pose is held.</summary>
        float Act(float now)
        {
            if (_still) { _act = now + 6; _landed = false; _landedAt = float.NegativeInfinity; return -1; }
            if (_leaving || now < _act) return -1;
            float act = now - _act;
            if (!_landed && act >= _studio.Lands) { _landed = true; _landedAt = now; }
            if (act < _studio.ActTime) return act;
            _acts++; _landed = false; _act = now + 10.5f + 3f * Mathf.Repeat(_acts * .618f, 1f);
            return -1;
        }

        // The weapon leaves wet paint behind it, newest and thickest at its point.
        void Trail(float now, Vector2 tip)
        {
            _path.RemoveAll(p => now - p.z > TrailTime);
            if (Acting && now - _act > _studio.Gathers) _path.Insert(0, new Vector3((tip.x - .5f) * Figure.width / Figure.height, tip.y - .5f * _room, now));
            float length = 0; for (int i = 1; i < _path.Count; i++) length += Vector2.Distance(_path[i - 1], _path[i]);
            if (_path.Count < 3 || length < .07f) { _trail.Show(null, null); return; }
            float scale = Frame.rect.height / _unit;
            var line = new Vector2[Mathf.Min(6, _path.Count)];
            for (int i = 0; i < line.Length; i++) line[i] = (Vector2)_path[i * (_path.Count - 1) / (line.Length - 1)] * scale;
            _swing[0].Path = line; _swing[0].Width = Mathf.Min(.13f, length * .3f);
            _trail.Show(_ink, _swing);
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
            foreach (var image in new[] { _wash, _echo, _figure }) if (image) { image.texture = null; image.enabled = false; }
            foreach (var sheet in _sheets) if (sheet) sheet.Show(null, null);
            _studio?.Dispose(); _studio = null;
            var figure = Figure; Free(ref figure); Figure = null;
            var painting = Painting; Free(ref painting); Painting = null;
            Free(ref _washPicture);
            if (_ink) Resources.UnloadAsset(_ink); _ink = null;
            _shown = -1; Champion = ""; Acting = _leaving = false; _path.Clear();
        }

        void OnDisable() => Release();

        void OnDestroy()
        {
            Release();
            foreach (var material in new[] { _marks, _burstMarks, _washInk, _echoInk, _figureInk }) SculptureCache.Free(material);
        }
    }
}
