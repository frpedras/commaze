// Generate seamless color/height maps for the Pyramid level.
// Run from the project root with: node Tools/Art/GeneratePyramidTextures.js
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');
const size = 512;
const folder = path.join('Assets', 'Materials', 'Pyramid');
fs.mkdirSync(folder, { recursive: true });
const clamp = x => Math.max(0, Math.min(1, x));
const smooth = (a, b, x) => { const t = clamp((x-a)/(b-a)); return t*t*(3-2*t); };
const mix = (a,b,t) => a+(b-a)*t;
const mod = (x,n) => ((x%n)+n)%n;
function hash(x,y,seed) {
  let h = Math.imul(x ^ seed, 374761393) + Math.imul(y, 668265263);
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}
function noise(u,v,n,seed) {
  let x=u*n, y=v*n, ix=Math.floor(x), iy=Math.floor(y);
  let fx=x-ix, fy=y-iy; fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy);
  const h=(a,b)=>hash(mod(a,n),mod(b,n),seed);
  return mix(mix(h(ix,iy),h(ix+1,iy),fx),mix(h(ix,iy+1),h(ix+1,iy+1),fx),fy);
}
function fbm(u,v,s) {
  return noise(u,v,4,s)*.43+noise(u,v,9,s+1)*.27+noise(u,v,21,s+2)*.17+
    noise(u,v,48,s+3)*.09+noise(u,v,113,s+4)*.04;
}
const color = (a,b,t) => a.map((v,i)=>mix(v,b[i],t));
function crc32(buf) {
  let c=0xffffffff;
  for (const b of buf) { c ^= b; for(let j=0;j<8;j++) c=(c>>>1)^((c&1)?0xedb88320:0); }
  return (c^0xffffffff)>>>0;
}
function chunk(type,data) {
  const tag=Buffer.from(type), out=Buffer.alloc(data.length+12);
  out.writeUInt32BE(data.length); tag.copy(out,4); data.copy(out,8);
  out.writeUInt32BE(crc32(Buffer.concat([tag,data])),8+data.length); return out;
}
function writeMap(name, sample) {
  const raw=Buffer.alloc((size*4+1)*size);
  for(let y=0;y<size;y++) for(let x=0;x<size;x++) {
    const p=sample(x/size,y/size,x,y), o=y*(size*4+1)+1+x*4;
    for(let i=0;i<4;i++) raw[o+i]=Math.round(clamp(p[i])*255);
  }
  const hdr=Buffer.alloc(13); hdr.writeUInt32BE(size,0); hdr.writeUInt32BE(size,4); hdr[8]=8; hdr[9]=6;
  fs.writeFileSync(path.join(folder,name+'.png'),Buffer.concat([
    Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',hdr),
    chunk('IDAT',zlib.deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))
  ]));
}

// Massive limestone courses, softened by age and fine sand.
writeMap('PyramidLimestone',(u,v,x,y)=>{
  const grain=hash(x,y,307), n=fbm(u,v,311);
  const yy=v*4+(noise(u,v,21,313)-.5)*.045, row=Math.floor(yy), fy=yy-row;
  const xx=u*3+((row&1)? .5:0)+(noise(u,v,21,317)-.5)*.035;
  const col=Math.floor(xx), fx=xx-col;
  const edge=smooth(.008,.045,Math.min(fx,1-fx,fy*.8,(1-fy)*.8));
  const stone=hash(mod(col,3),mod(row,4),331);
  let rgb=color([.56,.36,.19],[.82,.64,.40],stone*.30+n*.70);
  rgb=rgb.map(c=>c*(.95+.10*grain));
  rgb=color([.36,.22,.11],rgb,edge);
  return [...rgb,.22+edge*.38+n*.09+grain*.025];
});
// Broad sandstone paving with small inset corner stones.
writeMap('PyramidPaving',(u,v,x,y)=>{
  const xx=u*3, yy=v*3, ix=Math.floor(xx), iy=Math.floor(yy), fx=xx-ix, fy=yy-iy;
  const edge=smooth(.008,.04,Math.min(fx,1-fx,fy,1-fy));
  const n=fbm(u,v,337), grain=hash(x,y,347), tile=hash(ix,iy,349);
  let rgb=color([.56,.38,.22],[.80,.61,.37],n*.74+tile*.26);
  const corner=1-smooth(.09,.12,Math.min(fx+fy,1-fx+fy,fx+1-fy,2-fx-fy));
  rgb=color(rgb,[.39,.25,.13],corner*.65);
  rgb=color([.36,.24,.14],rgb,edge).map(c=>c*(.96+grain*.08));
  return [...rgb,.25+edge*.32+n*.09-corner*.045];
});
