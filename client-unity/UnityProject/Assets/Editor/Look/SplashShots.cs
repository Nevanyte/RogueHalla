// Pictures of the real launch screen over the real sliding landscape, for judging the champion splash.
//   -shots "name:champion:width:height:seconds[:from[:length:rate]];..." -shotOut dir [-shotFps 60] [-shotStill 1] [-shotLow 1] [-shotHall 1] [-shotVeil 1] [-shotCard 1] [-shotLand 1] [-shotTime 1]
//   champion and from: Eldra, Varr, Moss, Torven, Solvi. seconds: time after the pick. from: the champion shown before it.
//   With a length and a rate it saves a film from that moment on as name-000.jpg and so on.
//   still, low: reduced motion, low quality. hall: the hall is open. veil: no landscape, as while a join is pending. card: with the
//   online-players card. time: also log how long one drawing takes. land: also save the bare landscape as <name>-land.png.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Roguehalla.Client;
using Roguehalla.Net;
using ArenaView = Roguehalla.Client.ArenaView;
using Object = UnityEngine.Object;

namespace Roguehalla.Editor
{
    /// <summary>Saves the launch screen with the champion splash at chosen moments and window sizes (arguments above).</summary>
    public static class SplashShots
    {
        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        static readonly string[] Names = { "Eldra", "Varr", "Moss", "Torven", "Solvi" };

        static string Arg(string name, string fallback)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return fallback;
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static int Who(string name) => Mathf.Max(0, Array.FindIndex(Names, n => n.Equals(name, StringComparison.OrdinalIgnoreCase)));

        public static void Run()
        {
            try { Inner(); }
            catch (Exception e) { Debug.LogError("SplashShots failed: " + e); EditorApplication.Exit(1); return; }
            EditorApplication.Exit(0);
        }

        static ArenaView Arena(string name)
        {
            var arena = new GameObject(name).AddComponent<ArenaView>();
            if (typeof(ArenaView).GetField("_actors", Any).GetValue(arena) == null) typeof(ArenaView).GetMethod("Awake", Any).Invoke(arena, null);
            arena.EnableSculpture();
            return arena;
        }

        static void Global(ArenaView arena, bool on)
        {
            foreach (var l in arena.GetComponentsInChildren<Light2D>(true)) if (l.lightType == Light2D.LightType.Global) l.enabled = on;
        }

        static void Inner()
        {
            typeof(Bootstrap).GetProperty("UseSculpture", Any).SetValue(null, true);
            string dir = Arg("-shotOut", ""); Directory.CreateDirectory(dir);
            bool still = Arg("-shotStill", "0") == "1", hall = Arg("-shotHall", "0") == "1"; float fps = F(Arg("-shotFps", "60"));
            var quality = Arg("-shotLow", "0") == "1" ? ShowcaseQuality.Low : ShowcaseQuality.High;
            Quality.Set(quality, default(QualityOverrides)); AtmosphereQuality.ApplyPreset(quality, still);

            // As in the game: the pre-match arena carries the one global light, the landscape's own stays off.
            var host = Arena("Arena"); Global(host, false);
            var land = Arena("Launch backdrop"); land.Build(LaunchBackdrop.BuildMap());
            Global(land, false); Global(host, true);
            var game = new GameObject("Camera").AddComponent<Camera>();
            game.orthographic = true; game.orthographicSize = 10f; game.clearFlags = CameraClearFlags.SolidColor;
            game.backgroundColor = new Color32(0x14, 0x17, 0x1b, 255); game.allowHDR = true;
            game.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            game.enabled = false;

            foreach (var shot in Arg("-shots", "").Split(';'))
            {
                var p = shot.Split(':');
                if (p.Length < 5) continue;
                Take(dir, p[0], Who(p[1]), int.Parse(p[2]), int.Parse(p[3]), F(p[4]), p.Length > 5 && p[5] != "" ? Who(p[5]) : -1, still, hall, fps, game, land, p.Length > 7 ? F(p[6]) : 0, p.Length > 7 ? F(p[7]) : 1);
            }
        }

        static void Take(string dir, string name, int faction, int width, int height, float seconds, int from, bool still, bool hall, float fps, Camera game, ArenaView land, float length, float rate)
        {
            var canvas = new GameObject("Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            // The game's own scaling: the lobby card works out its smallest text from it.
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var root = (RectTransform)canvas.transform; root.position = new Vector3(0, 0, 500);
            var behind = HudUi.Inset(root, "Landscape", 0, 0, 0, 0).gameObject.AddComponent<RawImage>();
            var menu = HudUi.Inset(root, "JoinMenu", 0, 0, 0, 0);
            var owner = new GameObject("Launch"); var view = owner.AddComponent<LaunchScreenView>();
            view.Build(menu);
            float factor = HudLayout.CanvasScalerFactor(width, height);
            root.sizeDelta = new Vector2(width / factor, height / factor);
            view.StageScaler.Apply(width, height, factor);
            view.SetVeil(Arg("-shotVeil", "0") == "1" ? 1 : 0); view.SetPlay("START RUN", true, false); view.SetRecordEmpty("Choose a callsign.\nThen select Start Run.");
            view.SetMessages("", "Training is a private practice room. Nothing is recorded.");

            if (Arg("-shotCard", "0") == "1")
            {
                var card = owner.AddComponent<HubLobbyActivityView>(); card.Initialize(menu, null); card.ApplyViewport(view.StageScaler.Viewport);
                typeof(HubLobbyActivityView).GetField("_model", Any).SetValue(card, Roguehalla.Net.Ui.LobbyActivity.Parse("{\"serverNow\":1,\"rooms\":[],\"waiting\":[],\"onlineCount\":3,\"arenaLimit\":16,\"arenaRoomCount\":1,\"arenaAvailable\":true}"));
                typeof(HubLobbyActivityView).GetField("_receivedAt", Any).SetValue(card, Time.realtimeSinceStartup);
                card.SetHub(true, true); typeof(HubLobbyActivityView).GetMethod("LateUpdate", Any).Invoke(card, null);
            }

            float now = 100; int before = from < 0 ? faction : from; Vector2 at = LaunchBackdrop.FocusTile(before), speed = Vector2.zero;
            view.SetFaction(before); view.ShowArea(true);
            if (hall && view.HallToggle) view.HallToggle.onClick.Invoke();
            void Play(float time, int who)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(time * fps));
                for (int i = 0; i < n; i++)
                {
                    now += 1f / fps; view.Splash.Draw(now, still);
                    var goal = LaunchBackdrop.DriftTile(who, now - 100, !still);
                    at = still ? goal : LaunchBackdrop.Glide(at, goal, ref speed, 1f / fps);
                }
            }
            if (from >= 0) { Play(3.5f, from); view.SetFaction(faction); }
            Play(seconds, faction);

            var sky = new RenderTexture(width, height, 24, RenderTextureFormat.ARGBHalf);
            var flat = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            behind.texture = flat; behind.color = Color.white;
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.enabled = false; eye.orthographic = true; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Color.black; eye.allowHDR = false;
            eye.transform.position = new Vector3(0, 0, 400); eye.nearClipPlane = 1; eye.farClipPlane = 300;
            eye.orthographicSize = root.sizeDelta.y / 2; eye.aspect = width / (float)height;
            eye.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            void Save(string file, RenderTexture from_)
            {
                RenderTexture.active = from_; picture.ReadPixels(new Rect(0, 0, width, height), 0, 0); picture.Apply(); RenderTexture.active = null;
                if (length > 0) File.WriteAllBytes(Path.Combine(dir, file + ".jpg"), picture.EncodeToJPG(96)); else File.WriteAllBytes(Path.Combine(dir, file + ".png"), picture.EncodeToPNG());
            }
            int frames = length > 0 ? Mathf.RoundToInt(length * rate) : 1;
            for (int f = 0; f < frames; f++)
            {
                if (f > 0) Play(1 / rate, faction);
                game.aspect = width / (float)height; game.targetTexture = sky;
                land.Regions.SnapLocal(at.x * 32f, at.y * 32f);
                for (int k = 0; k < (f == 0 ? 6 : 1); k++) land.Follow(game, at.x * 32f, at.y * 32f);
                for (int k = 0; k < (f == 0 ? 8 : 1); k++) land.Atmosphere.OnFollow(game, f == 0 ? 1f : 1 / rate);
                // The menu stands in the world here, so the landscape's camera must not see it.
                canvas.GetComponent<Canvas>().enabled = false;
                game.Render(); if (f == 0) game.Render(); game.targetTexture = null;
                canvas.GetComponent<Canvas>().enabled = true;
                Graphics.Blit(sky, flat);
                Canvas.ForceUpdateCanvases();
                eye.targetTexture = target; eye.Render(); if (f == 0) eye.Render(); eye.targetTexture = null;
                Save(length > 0 ? name + "-" + f.ToString("000") : name, target);
            }
            if (Arg("-shotLand", "0") == "1") Save(name + "-land", flat);
            if (Arg("-shotTime", "0") == "1")
            {
                // A frame only moves the ink. The champion is drawn again when the choice or the window changes; that figure waits for the picture.
                var frame = new List<double>(); var whole = new List<double>(); var watch = new System.Diagnostics.Stopwatch(); var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                for (int i = 0; i < 90; i++) { now += 1 / 30f; watch.Restart(); view.Splash.Draw(now, still); frame.Add(watch.Elapsed.TotalMilliseconds); }
                for (int i = 0; i < 20; i++)
                {
                    view.Splash.Plain = i % 2 == 0; watch.Restart(); view.Splash.Draw(now, still);
                    RenderTexture.active = view.Splash.Figure; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; whole.Add(watch.Elapsed.TotalMilliseconds);
                }
                frame.Sort(); whole.Sort(); Object.DestroyImmediate(pixel);
                Debug.Log($"SplashShots time {name}: a frame of ink {frame[45]:F3} ms, the champion drawn anew {whole[10]:F2} ms (medians), figure {view.Splash.Figure.width}x{view.Splash.Figure.height}");
            }
            foreach (var o in new Object[] { picture, owner, canvas, eye.gameObject, target, flat, sky }) Object.DestroyImmediate(o);
            Debug.Log("SplashShots saved " + name);
        }
    }
}
