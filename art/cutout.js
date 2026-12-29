// Lifts Kenzie off the pale background of the gameplay picture: anything pale or bluish that touches the edge is background.
async function cutout(src){
  const im=new Image(); im.src=src; await im.decode(); const W=im.naturalWidth,H=im.naturalHeight,c=document.createElement('canvas'); c.width=W;c.height=H; const g=c.getContext('2d'); g.drawImage(im,0,0); const d=g.getImageData(0,0,W,H),p=d.data;
  const bg=new Uint8Array(W*H),q=[]; const pale=i=>p[i*4]-p[i*4+2]<44&&p[i*4]>120; const push=i=>{if(!bg[i]&&pale(i)){bg[i]=1;q.push(i)}};
  for(let x=0;x<W;x++){push(x);push((H-1)*W+x)} for(let y=0;y<H;y++){push(y*W);push(y*W+W-1)}
  while(q.length){const i=q.pop(),x=i%W; if(x>0)push(i-1); if(x<W-1)push(i+1); if(i>=W)push(i-W); if(i<W*(H-1))push(i+W)}
  // keep only the biggest piece, so loose whisker specks go
  const lab=new Int32Array(W*H); let best=0,bn=0,n=0; for(let s=0;s<W*H;s++) if(!bg[s]&&!lab[s]){n++;let k=0;const st=[s];lab[s]=n;while(st.length){const i=st.pop();k++;for(const j of [i-1,i+1,i-W,i+W]) if(j>=0&&j<W*H&&!bg[j]&&!lab[j]){lab[j]=n;st.push(j)}} if(k>bn){bn=k;best=n}}
  const a=new Float32Array(W*H); for(let i=0;i<W*H;i++) a[i]=lab[i]===best?1:0;
  for(let y=2;y<H-2;y++)for(let x=2;x<W-2;x++){const i=y*W+x;let s=0;for(let v=-2;v<=2;v++)for(let u=-2;u<=2;u++)s+=a[i+v*W+u];p[i*4+3]=a[i]?Math.max(0,Math.min(255,(s/25-.45)*2.2*255)):0}
  for(let i=0;i<W*H;i++) if(!a[i]) p[i*4+3]=0; g.putImageData(d,0,0); return c;
}
