#if UNITY_EDITOR
using System; using System.IO; using UnityEngine; using UnityEngine.Rendering.Universal; using Roguehalla.Net;
namespace Roguehalla.Client {
    public static class TempExplorer {
        // variants: blow,frame,view,tilt,lean,lens,span,mx,my / ...
        public static void Paintings(string file, int faction, string variants, int cols, int cell) {
            var list=variants.Split('/'); int rows=(list.Length+cols-1)/cols; var sheet=new Texture2D(cell*cols,cell*rows,TextureFormat.RGB24,false);
            var hand=SplashHand.Of(faction); var rt=new RenderTexture(cell,cell,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); var flat=new RenderTexture(cell,cell,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var mat=new Material(Resources.Load<Shader>("Splash/Picture"));
            using(var studio=new SplashStudio()){ studio.Seat(faction);
            for(int i=0;i<list.Length;i++){ var v=Array.ConvertAll(list[i].Split(','),q=>float.Parse(q,System.Globalization.CultureInfo.InvariantCulture));
                hand.Blow=(int)v[0];hand.Frame=v[1];hand.View=v[2];hand.Tilt=v[3];hand.Lean=v[4];hand.Lens=v[5];hand.Span=v[6];hand.Middle=new Vector2(v[7],v[8]);
                studio.Paint(rt,1000+i*5);
                RenderTexture.active=flat; GL.Clear(true,true,new Color(.62f,.58f,.55f,1)); 
                Graphics.Blit(rt,flat,mat);
                RenderTexture.active=flat; sheet.ReadPixels(new Rect(0,0,cell,cell),i%cols*cell,(rows-1-i/cols)*cell); RenderTexture.active=null; } }
            sheet.Apply(); File.WriteAllBytes(file,sheet.EncodeToPNG());
        }
        // frames: list of tick numbers; heads: list of degrees
        public static void Sheet(string file, int faction, string weapon, string clip, float[] frames, float[] heads, float tilt, float fov, int cell) {
            var root = new GameObject("X"); var seat = new GameObject("seat").transform; seat.SetParent(root.transform,false);
            var pitch = Quaternion.Euler(-Mathf.Asin(ArenaView.GroundSquash)*Mathf.Rad2Deg,0,0);
            seat.localRotation = Quaternion.Inverse(pitch);
            var cache = new SculptureCache(root.transform); var skin=new Material(Resources.Load<Shader>("Splash/Portrait")); skin.SetVector("_Key",new Vector4(-.5f,.65f,-.6f)); skin.SetColor("_Edge",new Color(1,.8f,.5f,.5f)); var clips=clip.Split('/'); var key = SculptureCache.Key(ActorKind.Player,(FactionId)faction,null,null);
            foreach (var n in new[]{"_RhSwitch","_RhLI","_RhSculptGridInfo"}) Shader.SetGlobalVector(n, Vector4.zero);
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=fov; cam.nearClipPlane=.5f; cam.farClipPlane=90; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.55f,.6f,.65f,0); cam.allowHDR=false; cam.allowMSAA=true; cam.cullingMask=1<<30;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing=false;
            float dist = 2.7f/(2*Mathf.Tan(fov*.5f*Mathf.Deg2Rad));
            var look = Quaternion.Euler(tilt,0,0); cam.transform.rotation=look; cam.transform.position=new Vector3(0,1.05f,0)-look*Vector3.forward*(dist); 
            var rt=new RenderTexture(cell,cell,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4}; cam.targetTexture=rt; cam.aspect=1;
            var sheet=new Texture2D(cell*heads.Length,cell*frames.Length*clips.Length,TextureFormat.RGB24,false);
            float now=10;
            for(int r=0;r<frames.Length*clips.Length;r++) for(int c=0;c<heads.Length;c++){
                var a=cache.Take(seat,key,true); foreach(var t in a.Root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=30;
                var brush=a.GetType().GetField("_hero",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(a) as BrushFighter;
                WeaponId? held = weapon=="" ? (WeaponId?)null : (WeaponId)Enum.Parse(typeof(WeaponId),weapon);
                a.Present(now,heads[c]*Mathf.Deg2Rad,held,false,false,false,4,1,1,Color.white,0,-1);
                if(clip!=""){ brush.Show(brush.Find(clips[r/frames.Length]),frames[r%frames.Length]/30f); }
                else { a.Present(now+.02f,heads[c]*Mathf.Deg2Rad,held,false,false,false,4,1,1,Color.white,0,-1);} 
                foreach(var s in root.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender=true;
                foreach(var q in a.Root.GetComponentsInChildren<Renderer>(true)) if(!(q is ParticleSystemRenderer)) q.sharedMaterial=skin; cam.Render(); RenderTexture.active=rt; sheet.ReadPixels(new Rect(0,0,cell,cell),c*cell,(frames.Length*clips.Length-1-r)*cell); RenderTexture.active=null; cache.Rest(a); now+=5;
            }
            sheet.Apply(); File.WriteAllBytes(file,sheet.EncodeToPNG());
            cam.targetTexture=null; UnityEngine.Object.DestroyImmediate(cam.gameObject); cache.Dispose(); UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(sheet);
        }
    }
}
#endif
