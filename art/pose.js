// Turns the one painted picture of Kenzie into a puppet: each leg, the tail and the head bend around a joint.
const PARTS=[ // drawn back to front
 {n:'hindF', j:[610,800], tip:[500,930], from:10, to:110, poly:[[430,835],[560,822],[700,840],[700,900],[600,960],[440,970]]},
 {n:'frontF',j:[1190,800], tip:[1440,970],from:0, to:150, poly:[[1110,900],[1180,740],[1265,715],[1330,790],[1520,920],[1510,1040],[1400,1030],[1260,960]]},
 {n:'tail',  j:[530,520], tip:[420,330], from:-10,to:200, poly:[[360,60],[680,60],[680,250],[545,330],[545,400],[600,490],[500,560],[380,460]]},
 {n:'hindN', j:[440,730], tip:[340,860], from:-10,to:100, poly:[[270,640],[425,630],[432,700],[440,800],[400,900],[270,900]]},
 {n:'body'},
 {n:'head',  j:[1010,680],tip:[1150,560],from:-60,to:120, poly:[[900,560],[975,330],[1420,330],[1460,800],[1200,765],[1040,725],[960,640]]},
 {n:'frontN',j:[950,840], tip:[1230,1080],from:10,to:190, poly:[[850,930],[850,840],[930,790],[1050,835],[1120,905],[1300,1030],[1300,1140],[1170,1140],[1000,1010]]}];
const inside=(p,x,y)=>{let r=false;for(let i=0,j=p.length-1;i<p.length;j=i++){const[a,b]=p[i],[c,d]=p[j];if((b>y)!=(d>y)&&x<(c-a)*(y-b)/(d-b)+a)r=!r}return r};
const smooth=t=>{t=Math.max(0,Math.min(1,t));return t*t*(3-2*t)};
function makeParts(cut,S){ // S = working scale
  const W=Math.round(cut.width*S),H=Math.round(cut.height*S),base=document.createElement('canvas');base.width=W;base.height=H;let g=base.getContext('2d');g.imageSmoothingQuality='high';g.drawImage(cut,0,0,W,H);const src=g.getImageData(0,0,W,H).data,out={};
  for(const P of PARTS){const im=new Float32Array(W*H*4);
    for(let y=0;y<H;y++)for(let x=0;x<W;x++){const i=(y*W+x)*4,a=src[i+3]/255;if(!a)continue;const X=x/S,Y=y/S;let on;
      if(P.poly)on=inside(P.poly,X,Y);else{on=true;for(const Q of PARTS)if(Q.poly&&inside(Q.poly,X,Y)&&along(Q,X,Y)>(Q.n==='head'?.45:.3)){on=false;break}}
      if(on){im[i]=src[i]*a;im[i+1]=src[i+1]*a;im[i+2]=src[i+2]*a;im[i+3]=a*255}}
    out[P.n]=im}
  return {W,H,S,out};
}
const along=(P,X,Y)=>{const dx=P.tip[0]-P.j[0],dy=P.tip[1]-P.j[1],l=Math.hypot(dx,dy),d=((X-P.j[0])*dx+(Y-P.j[1])*dy)/l;return smooth((d-P.from)/(P.to-P.from))};
function pose(K,o){ // o: angles in degrees for each part, plus rot, sx, sy, dx, dy ; result has the paws' baseline at a fixed height
  const {W,H,S}=K,OW=W,OH=Math.round(H*1.12),buf=new Float32Array(OW*OH*4),C=Math.max(3,Math.round(14*S)),cx=880,cy=760;
  const rot=(o.rot||0)*Math.PI/180,cr=Math.cos(rot),sr=Math.sin(rot),sx=o.sx||1,sy=o.sy||1;
  const map=(P,X,Y)=>{let x=X,y=Y;if(P.poly){let w=along(P,X,Y);const a=(o[P.n]||0)*Math.PI/180*w;let dx=X-P.j[0],dy=Y-P.j[1];
      if(P.n==='tail'&&o.curl){const d=Math.max(0,P.j[1]-Y)/400,b=o.curl*Math.PI/180*d*d;const t=dx*Math.cos(b)-dy*Math.sin(b);dy=dx*Math.sin(b)+dy*Math.cos(b);dx=t}
      const k=1-(1-(o[P.n+'L']||1))*w;dx*=k;dy*=k;x=P.j[0]+dx*Math.cos(a)-dy*Math.sin(a);y=P.j[1]+dx*Math.sin(a)+dy*Math.cos(a)}
    x=(x-cx)*sx;y=(y-cy)*sy;return[(x*cr-y*sr+cx+(o.dx||0))*S,(x*sr+y*cr+cy+(o.dy||0)+130)*S]};
  for(const P of PARTS){const im=K.out[P.n];
    for(let gy=0;gy<H;gy+=C)for(let gx=0;gx<W;gx+=C){let any=false;for(let y=gy;y<Math.min(H,gy+C)&&!any;y++)for(let x=gx;x<Math.min(W,gx+C);x++)if(im[(y*W+x)*4+3]){any=true;break}if(!any)continue;
      const q=[[gx,gy],[gx+C,gy],[gx+C,gy+C],[gx,gy+C]],m=q.map(([x,y])=>map(P,x/S,y/S));tri(q[0],q[1],q[2],m[0],m[1],m[2]);tri(q[0],q[2],q[3],m[0],m[2],m[3])}
    function tri(a,b,c,A,B,D){const x0=Math.max(0,Math.floor(Math.min(A[0],B[0],D[0]))),x1=Math.min(OW-1,Math.ceil(Math.max(A[0],B[0],D[0]))),y0=Math.max(0,Math.floor(Math.min(A[1],B[1],D[1]))),y1=Math.min(OH-1,Math.ceil(Math.max(A[1],B[1],D[1])));const den=(B[1]-D[1])*(A[0]-D[0])+(D[0]-B[0])*(A[1]-D[1]);if(Math.abs(den)<1e-6)return;
      for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++){const u=((B[1]-D[1])*(x-D[0])+(D[0]-B[0])*(y-D[1]))/den,v=((D[1]-A[1])*(x-D[0])+(A[0]-D[0])*(y-D[1]))/den,w=1-u-v;
        // half open edges, so a pixel on a shared edge is painted once
        if(u<0||v<0||w<0||(u===0&&den>0)||(v===0&&den>0))continue;const X=u*a[0]+v*b[0]+w*c[0],Y=u*a[1]+v*b[1]+w*c[1],k=X|0,l=Y|0,fx=X-k,fy=Y-l;if(k<0||l<0||k>=W-1||l>=H-1)continue;const i=(l*W+k)*4,o4=(y*OW+x)*4;
        const f=n=>(im[i+n]*(1-fx)+im[i+4+n]*fx)*(1-fy)+(im[i+W*4+n]*(1-fx)+im[i+W*4+4+n]*fx)*fy;const al=f(3)/255;if(al<=0)continue;for(let n=0;n<4;n++)buf[o4+n]=buf[o4+n]*(1-al)+f(n)}}
  }
  const c=document.createElement('canvas');c.width=OW;c.height=OH;const g=c.getContext('2d'),d=g.createImageData(OW,OH);for(let i=0;i<OW*OH;i++){const a=buf[i*4+3];if(a>0){d.data[i*4]=buf[i*4]*255/a;d.data[i*4+1]=buf[i*4+1]*255/a;d.data[i*4+2]=buf[i*4+2]*255/a;d.data[i*4+3]=a}}g.putImageData(d,0,0);return c;
}
// ---- the moves
const mix=(a,b,t)=>{const o={};for(const k of new Set([...Object.keys(a),...Object.keys(b)])){const d=k.endsWith('L')||k==='sx'||k==='sy'?1:0;o[k]=(a[k]??d)*(1-t)+(b[k]??d)*t}return o};
const REACH={rot:-4,tail:-10,frontN:-14,frontF:-10,hindN:14,hindF:12,dy:-30},GATHER={rot:7,tail:22,frontN:78,frontF:84,hindN:-105,hindF:-75,head:-6,sx:.93,dy:0};
const MOVES={
  run:[...Array(8)].map((_,i)=>{const t=(1-Math.cos(i/8*2*Math.PI))/2,o=mix(REACH,GATHER,t),s=Math.sin(i/8*2*Math.PI)*16;o.frontF=(o.frontF||0)+s;o.hindF=(o.hindF||0)+s;return o}),
  idle:[0,1,2,3].map(i=>{const s=Math.sin(i/4*2*Math.PI);return{rot:-7,frontN:50,frontF:46,hindN:-68,hindF:-14,tail:s*7,curl:s*14,head:6+s*1.5,sy:1+s*.008}}),
  jump:[{rot:-24,frontN:-22,frontF:-16,hindN:-6,hindF:4,tail:14}], fall:[{rot:10,frontN:22,frontF:4,hindN:14,hindF:22,tail:-14,curl:-14}],
  glide:[0,1].map(i=>({rot:-10,frontN:-46+i*7,frontF:-38+i*6,hindN:40-i*6,hindF:58-i*6,tail:-34+i*6,curl:-20+i*10,head:-3,sy:.94})),
  slide:[0,1].map(i=>({rot:-12,frontN:-30+i*3,frontF:-22,hindN:44,hindF:62,tail:-62+i*6,curl:-30,head:14,sy:.66,sx:1.06})),
  hurt:[{rot:-22,frontN:-60,frontF:-20,hindN:-30,hindF:-40,tail:30,curl:40,head:-16}] };
