#if UNITY_EDITOR
using System; using System.IO; using UnityEngine;
namespace Roguehalla.Client {
    public static class TempExplorer {
        public static void Hand(string file, int faction, string joint, float span, int size, float now, float act) {
            float view=0; if(joint[0]=='!'){ view=140; joint=joint.Substring(1); } var hand=SplashHand.Of(faction); hand.View+=view; var rt=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4}; var flat=new RenderTexture(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var mat=new Material(Resources.Load<Shader>("Splash/Picture")); var tex=new Texture2D(size,size,TextureFormat.RGB24,false); float a=hand.Span,l=hand.Lens,t=hand.Tilt; var m=hand.Middle;
            using(var studio=new SplashStudio()){ studio.Seat(faction); studio.Portrait(rt,now,act,false);
                var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; var sitter=(SplashSitter)typeof(SplashStudio).GetField("_sitter",f).GetValue(studio); var cam=(Camera)typeof(SplashStudio).GetField("_camera",f).GetValue(studio);
                Transform q=null; foreach(var c in sitter.Root.GetComponentsInChildren<Transform>(true)) if(c.name==joint) q=c;
                var v=q.position-cam.transform.position; hand.Lean=0; hand.Tilt=0;
                hand.Span=span/SplashHand.Wide; hand.Middle=new Vector2(q.position.x,q.position.y); hand.Lens=8; studio.Portrait(rt,now,act,false); }
            RenderTexture.active=flat; GL.Clear(true,true,new Color(.62f,.58f,.55f,1)); mat.SetFloat("_Show",1); Graphics.Blit(rt,flat,mat); RenderTexture.active=flat; tex.ReadPixels(new Rect(0,0,size,size),0,0); tex.Apply(); RenderTexture.active=null; File.WriteAllBytes(file,tex.EncodeToPNG()); hand.View-=view; hand.Span=a;hand.Lens=l;hand.Tilt=t;hand.Middle=m;
        }
        // variants: clip,frame,view,tilt,lean,lens,span,mx,my,now,act[,joint,x,y,z]* / ...   joint "@" is the hips shift, "+" sets Stride
        public static void Poses(string file, int faction, string variants, int cols, int w, int h) {
            var list=variants.Split('/'); int rows=(list.Length+cols-1)/cols; var sheet=new Texture2D(w*cols,h*rows,TextureFormat.RGB24,false);
            var hand=SplashHand.Of(faction); var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4}; var flat=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var mat=new Material(Resources.Load<Shader>("Splash/Picture"));
            using(var studio=new SplashStudio()){
            for(int i=0;i<list.Length;i++){ var q=list[i].Split(','); float V(int k)=>float.Parse(q[k],System.Globalization.CultureInfo.InvariantCulture);
                hand.Clip=q[0];hand.Frame=V(1);hand.View=V(2);hand.Tilt=V(3);hand.Lean=V(4);hand.Lens=V(5);hand.Span=V(6);hand.Middle=new Vector2(V(7),V(8));
                hand.Sink=Vector3.zero; hand.Stride=false; var bends=new System.Collections.Generic.List<(string,Vector3)>();
                for(int k=11;k+3<q.Length;k+=4){ var v=new Vector3(V(k+1),V(k+2),V(k+3)); if(q[k]=="@") hand.Sink=v; else if(q[k]=="+") hand.Stride=true; else if(q[k]=="A") hand.Carries[0].At=v; else if(q[k]=="D") hand.Carries[0].Along=v; else if(q[k]=="E") hand.Carries[0].Elbow=v; else if(q[k]=="O") hand.Carries[0].Other=v; else bends.Add((q[k],v)); }
                hand.Bends=bends.ToArray();
                studio.Seat(faction); studio.Portrait(rt,V(9),V(10),false);
                RenderTexture.active=flat; GL.Clear(true,true,new Color(.62f,.58f,.55f,1)); Graphics.Blit(rt,flat,mat);
                RenderTexture.active=flat; sheet.ReadPixels(new Rect(0,0,w,h),i%cols*w,(rows-1-i/cols)*h); RenderTexture.active=null; } }
            sheet.Apply(); File.WriteAllBytes(file,sheet.EncodeToPNG());
        }
    }
}
#endif
