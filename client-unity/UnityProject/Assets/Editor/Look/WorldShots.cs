// Renders chosen spots of exported maps with the 3D art, for before/after pictures.
//   -shots "name:mapfile:tx:ty:ortho;..." -shotOut dir [-shotW 1600 -shotH 900] [-shotQuality high] [-shotUrl "?.."]
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Roguehalla.Client;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using ArenaView = Roguehalla.Client.ArenaView;

namespace Roguehalla.Editor
{
    /// <summary>Renders chosen spots of exported maps with the 3D art, for before and after pictures (arguments above).</summary>
    public static class WorldShots
    {
        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        static string Arg(string name, string fallback)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return fallback;
        }
        static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        public static void Run()
        {
            try { Inner(); }
            catch (Exception e) { Debug.LogError("WorldShots failed: " + e); EditorApplication.Exit(1); return; }
            EditorApplication.Exit(0);
        }
        // The sun shadow picture as colours: red shadow, green shadow height, blue blocked sky.
        static void SaveShade(Texture shade, string file)
        {
            var copy = RenderTexture.GetTemporary(shade.width, shade.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(shade, copy); RenderTexture.active = copy;
            var tex = new Texture2D(shade.width, shade.height, TextureFormat.RGBA32, false, true);
            tex.ReadPixels(new Rect(0, 0, shade.width, shade.height), 0, 0); RenderTexture.active = null; RenderTexture.ReleaseTemporary(copy);
            var px = tex.GetPixels(); var flip = new Color[px.Length]; int w = shade.width, h = shade.height;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var c = px[y * w + x]; flip[(h - 1 - y) * w + x] = new Color(c.r, Mathf.Min(1, c.a * 3), c.b, 1); }
            tex.SetPixels(flip); File.WriteAllBytes(file, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
        }
        /// <summary>The target a picture is drawn into.</summary>
        public static RenderTexture Picture(int w, int h) => new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf)
            { antiAliasing = ((UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline).msaaSampleCount };
        static void Inner()
        {
            typeof(Bootstrap).GetProperty("UseSculpture", Any).SetValue(null, true);
            string dir = Arg("-shotOut", ""); Directory.CreateDirectory(dir);
            int w = int.Parse(Arg("-shotW", "1600")), h = int.Parse(Arg("-shotH", "900"));
            var camGo = new GameObject("Camera"); var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(0x14, 0x17, 0x1b, 255);
            cam.allowHDR = true; camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            PictureSharpness.Apply((UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline, cam,
                QualityTable.For((ShowcaseQuality)Enum.Parse(typeof(ShowcaseQuality), Arg("-shotQuality", "High"), true)));
            var rt = Picture(w, h);
            string loaded = null; ArenaView arena = null; GameObject arenaGo = null;
            foreach (var shot in Arg("-shots", "").Split(';'))
            {
                var p = shot.Split(':'); if (p.Length < 5) continue;
                if (p[1] != loaded)
                {
                    if (arenaGo != null) UnityEngine.Object.DestroyImmediate(arenaGo);
                    var r = new Reader(File.ReadAllBytes(p[1])); var map = MapBlob.Read(ref r);
                    arenaGo = new GameObject("Arena"); arena = arenaGo.AddComponent<ArenaView>();
                    if (typeof(ArenaView).GetField("_actors", Any).GetValue(arena) == null) typeof(ArenaView).GetMethod("Awake", Any).Invoke(arena, null); arena.EnableSculpture();
                    AtmosphereQuality.SetUrl(Arg("-shotUrl", ""));
                    AtmosphereQuality.ApplyPreset((ShowcaseQuality)Enum.Parse(typeof(ShowcaseQuality), Arg("-shotQuality", "High"), true), false);
                    arena.Build(map); loaded = p[1];
                    var relief = typeof(ArenaView).GetField("_relief", Any).GetValue(arena) as RegionRelief;
                    if (relief != null && relief.SunShade != null && Arg("-shotShade", "") != "") SaveShade(relief.SunShade, Path.Combine(dir, p[0] + "-shade.png"));
                    Debug.Log("WorldShots relief=" + (typeof(ArenaView).GetField("_relief", Any).GetValue(arena) != null));
                }
                float tx = F(p[2]), ty = F(p[3]); cam.orthographicSize = F(p[4]);
                arena.Regions.SnapLocal(tx * 32f, ty * 32f);
                var remote = new List<InterpActor>();
                for (int i = 0; i < 3; i++)
                    remote.Add(new InterpActor { Id = (uint)(10 + i), Faction = (FactionId)((i + 1) % 5), Status = ActorStatus.Alive, Weapon = WeaponId.Sword, HpPct = (byte)(90 - i * 25),
                        X = (tx + 3.5f - i * 2.6f) * 32f, Y = (ty + 2.2f + i * .8f) * 32f, Facing = i * 1.2f, Kind = ActorKind.Player });
                var me = new SelfView { Id = 1, Faction = FactionId.Fire, X = tx * 32f, Y = ty * 32f, Hp = 900, MaxHp = 985, Weapon = WeaponId.Sword, Status = ActorStatus.Alive };
                for (int k = 0; k < 8; k++) arena.Present(remote, me, null, 0.4f);     // roofs finish fading
                arena.Follow(cam, tx * 32f, ty * 32f);
                for (int k = 0; k < 8; k++) arena.Atmosphere.OnFollow(cam, 1f);
                cam.targetTexture = rt; for (int k = 0; k < 2; k++) cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                // ARGBHalf target is linear: encode to display values.
                var px = tex.GetPixels(); for (int i = 0; i < px.Length; i++) { px[i] = px[i].gamma; px[i].a = 1; } tex.SetPixels(px);
                File.WriteAllBytes(Path.Combine(dir, p[0] + ".png"), tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex); RenderTexture.active = null; cam.targetTexture = null;
                Debug.Log("WorldShots " + p[0] + " lights=" + arena.Atmosphere.Lights.ActiveCount);
            }
        }
    }
}
