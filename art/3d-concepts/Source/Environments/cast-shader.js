export const vertexShader=`
 varying vec3 pigment; varying vec3 N; varying vec3 P;
 void main(){
 pigment=color; N=normalize(normalMatrix*normal); P=position;
 gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);
 }`;
export const fragmentShader=`
 varying vec3 pigment; varying vec3 N; varying vec3 P;
 uniform float warmth; uniform float flatness; uniform float shine; uniform float skin;
 void main(){
 vec3 n=normalize(N)*(gl_FrontFacing?1.:-1.);
 vec3 light=normalize(vec3(-.55,.9,.65));
 float t=dot(n,light);
 // Dry pigment streaks follow object coordinates. Short layers interrupt the
 // transition into shadow, leaving faces soft and large cloth folds legible.
 vec3 q=P*vec3(82.,43.,87.);
 float wash=sin(q.x+.56*q.z+sin(q.y*.4))*cos(.59*q.z-.58*q.y);
 float wide=sin(q.y*.31+q.z*.38+sin(.27*q.x));
 float bristle=sin(q.x*4.56+q.z*4.3+.75*sin(q.y*.8)+wide*2.3);
 float stroke=wash*.041+wide*.026+.017*bristle;
 float slope=t+stroke*(1.-.84*skin);
 float feather=max(.033, fwidth(slope)*.62)+.123*skin;
 float lit=smoothstep(.17-feather,.17+feather,slope);
 float frost=smoothstep(.74-feather,.74+feather,slope);
 float wet=smoothstep(.08,.22,abs(slope-.17));
 vec3 shadow=mix(vec3(.414,.424,.615),vec3(.87,.628,.594),skin);
 vec3 tone=mix(shadow,vec3(1.06,1.016,.984),.66*lit+.34*clamp(slope+.22,0.,1.));
 tone+=vec3(.146,.116,.093)*frost;
 tone+=vec3(.089,.021,.03)*(1.-wet)*(1.-skin);
 vec3 col=pigment*tone;
 float edge=pow(1.-abs(n.z),3.);
 float glow=clamp(dot(n,normalize(vec3(.6,.65,-.6))),0.,1.);
 col+=vec3(.76,.9,1.)*glow*glow*(edge*.305+.035)*smoothstep(.44,.69,n.y+.053*wash);
 col+=vec3(1.,.84,.55)*shine*pow(max(0.,dot(n,normalize(vec3(-.5,.94,1.68)))),18.);
 col*=1.+(wash*.042+wide*.034+bristle*.016)*(1.-skin*.76);
 float bounce=max(0.,1.-length(P-vec3(.48,1.24,.18))*3.85);
 col+=warmth*vec3(1.,.25,.042)*bounce*bounce*.86;
 col=mix(col,pigment*1.05,flatness);
 gl_FragColor=vec4(col,1.);
 #include <colorspace_fragment>
 }`;
