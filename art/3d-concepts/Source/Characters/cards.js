// For build-time proof and local selector portraits, captured from the same geometry.
window.reviewFrame = (y,p,center,span,x,w,h,style='paint')=>{
 let restore=[];
 if(style==='shape'){
  scene.traverse(o=>{
   if(o.isMesh){
    restore.push([o,o.material,o.visible]);
    o.material=new T.MeshBasicMaterial({color:0x242032,side:T.DoubleSide});
    if(o.geometry.type==='PlaneGeometry')o.visible=false;
   }
  })
 }
 renderer.setPixelRatio(1);renderer.setSize(w,h);
 camera.left=-(camera.right=span*w/h/2);camera.bottom=-(camera.top=span/2);
 const t=new T.Vector3(x,center,0);
 camera.position.setFromSphericalCoords(5,Math.PI/2-p,y).add(t);camera.lookAt(t);
 camera.updateProjectionMatrix();renderer.render(scene,camera);
 const uri=canvas.toDataURL(style==='icon'?'image/webp':'image/png',.96);
 for(const [o,m,v] of restore){o.material.dispose();o.material=m;o.visible=v}
 return uri
}
