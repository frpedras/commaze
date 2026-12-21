// Render the original Egypt ambient loop. Run from the project root with Node.js.
// The WAV is stereo PCM. Unity imports it as a streaming compressed clip.
const fs = require('fs');
const rate = 24000, seconds = 720, fadeSeconds = 2, total = rate * seconds;
const output = 'Assets/Audio/EgyptSunsetAmbient.wav';
let state = 0x53414e44;
function random() {
  state ^= state << 13; state ^= state >>> 17; state ^= state << 5;
  return (state >>> 0) / 4294967296;
}
const hz = midi => 440 * Math.pow(2, (midi - 69) / 12);
const smooth = x => { x = Math.max(0, Math.min(1, x)); return x*x*(3-2*x); };
const events = [];
function add(start, duration, type, frequency, volume, pan) {
  events.push({start, duration, type, frequency, volume, pan, phase: random()*Math.PI*2});
}
// D Hijaz-inspired phrases over a quiet D/A drone, at 72 beats per minute.
const beat=60/72, phrase=16*beat;
const motifs = [
  [62,63,66,67,69,67,66,62], [69,70,69,67,66,63,62,66],
  [74,72,70,69,67,66,63,62], [66,67,69,72,70,69,66,63],
  [62,66,69,74,72,70,69,67], [67,66,63,62,63,66,67,62]
];
for (let section=0; section<54; section++) {
  const t=section*phrase;
  add(t, phrase+3, 'pad', hz(50), .024, 0);
  add(t+.15, phrase+2.7, 'pad', hz(57), .017, -.35);
  add(t+.35, phrase+2.5, 'pad', hz(section%4===2 ? 55 : 62), .012, .4);
  const motif=motifs[(section*5+Math.floor(section/6))%motifs.length];
  // Leave rests between phrases and add occasional quick ornaments.
  const positions=[0, 1.5, 2, 4, 6, 8, 10.5, 13];
  for (let k=0;k<positions.length;k++) {
    if (k>2 && random()<.22) continue;
    const at=t+(positions[k]+.3)*beat, note=motif[k];
    const pan=-.25+random()*.5;
    if (k===2 || k===6) add(at-.105, 1.4, 'pluck', hz(note-1), .025, pan);
    add(at, 4.2, 'pluck', hz(note), .065+random()*.025, pan);
    add(at+.34, 3.8, 'pluck', hz(note), .012, -pan);
  }
  // Soft, rounded frame-drum accents.
  for (const pos of [0, 3, 6, 8, 11, 14])
    add(t+pos*beat, .55, 'drum', pos%8===0 ? 73 : 105, pos%8===0 ? .032 : .014, .1);
}
// Repeat events around the boundary so sustained notes carry through the loop.
const original = events.slice();
for (const e of original) {
  events.push({...e, start:e.start-seconds});
  events.push({...e, start:e.start+seconds});
}
events.sort((a,b)=>a.start-b.start);
function oscillator(f, phase) {
  const d = 2*Math.PI*f/rate;
  return {s:Math.sin(phase), c:Math.cos(phase), ds:Math.sin(d), dc:Math.cos(d)};
}
function step(o) {
  const s=o.s*o.dc+o.c*o.ds;
  o.c=o.c*o.dc-o.s*o.ds; o.s=s;
}
function voice(e, at) {
  const age = Math.max(0, at-e.start), pad = e.type === 'pad';
  const ratios = pad ? [1, 1.0025, 2] : [1, 2.006, 3.018, 4.11];
  const osc = ratios.map((r,i)=>oscillator(e.frequency*r, e.phase*(i+1)+2*Math.PI*e.frequency*r*age));
  const decayTimes = [1.45, .85, .45, .22];
  return {...e, osc, pad, age, end:e.start+e.duration,
    left:Math.sqrt((1-e.pan)*.5), right:Math.sqrt((1+e.pan)*.5),
    decay:decayTimes.map(d=>Math.exp(-age/d)),
    fall:decayTimes.map(d=>Math.exp(-1/(rate*d)))};
}
const header = Buffer.alloc(44);
header.write('RIFF',0); header.writeUInt32LE(36+total*4,4); header.write('WAVEfmt ',8);
header.writeUInt32LE(16,16); header.writeUInt16LE(1,20); header.writeUInt16LE(2,22);
header.writeUInt32LE(rate,24); header.writeUInt32LE(rate*4,28);
header.writeUInt16LE(4,32); header.writeUInt16LE(16,34); header.write('data',36);
header.writeUInt32LE(total*4,40);
const fd=fs.openSync(output,'w+'); fs.writeSync(fd,header);
let cursor=0, active=[], peak=0;
let tail=null;
for (let second=0; second<seconds+fadeSeconds; second++) {
  const start=second, end=second+1;
  while (cursor<events.length && events[cursor].start<end) {
    const e=events[cursor++];
    if (e.start+e.duration>start) active.push(voice(e, Math.max(start,e.start)));
  }
  const left=new Float32Array(rate), right=new Float32Array(rate);
  for (const v of active) {
    const first=Math.max(0, Math.round((v.start-start)*rate));
    const last=Math.min(rate, Math.ceil((v.end-start)*rate));
    for (let i=first; i<last; i++) {
      const age=start+i/rate-v.start;
      let sample, env;
      if (v.type === 'drum') {
        const phase=2*Math.PI*(v.frequency*age+55/18*(1-Math.exp(-18*age)));
        sample=Math.sin(phase)
          *smooth(age/.008)*Math.exp(-age*9)*smooth((v.duration-age)/.06);
      } else if (v.pad) {
        env=smooth(age/2.7)*smooth((v.duration-age)/4.2);
        sample=(v.osc[0].s*.49+v.osc[1].s*.39+v.osc[2].s*.12)*env;
      } else {
        env=smooth(age/.012)*smooth((v.duration-age)/.4);
        sample=(v.osc[0].s*v.decay[0]+.48*v.osc[1].s*v.decay[1]
          +.22*v.osc[2].s*v.decay[2]+.09*v.osc[3].s*v.decay[3])*env;
        for(let j=0;j<4;j++) v.decay[j]*=v.fall[j];
      }
      sample*=v.volume;
      left[i]+=sample*v.left; right[i]+=sample*v.right;
      if (v.type !== 'drum') for (const o of v.osc) step(o);
    }
  }
  active=active.filter(v=>v.end>end);
  const pcm=Buffer.alloc(rate*4);
  for (let i=0;i<rate;i++) {
    const l=left[i], r=right[i];
    peak=Math.max(peak,Math.abs(l),Math.abs(r));
    pcm.writeInt16LE(Math.round(Math.max(-1,Math.min(1,l))*32767),i*4);
    pcm.writeInt16LE(Math.round(Math.max(-1,Math.min(1,r))*32767),i*4+2);
  }
  if(second<seconds) fs.writeSync(fd,pcm);
  else tail=tail ? Buffer.concat([tail,pcm]) : Buffer.from(pcm);
}
// Crossfade the extra musical tail into the beginning for a seamless loop.
const seam=Buffer.alloc(fadeSeconds*rate*4);
const first=Buffer.alloc(rate*4);
fs.readSync(fd,first,0,first.length,44);
const secondBlock=Buffer.alloc(rate*4);
fs.readSync(fd,secondBlock,0,secondBlock.length,44+rate*4);
const beginning=Buffer.concat([first,secondBlock]);
for(let i=0;i<fadeSeconds*rate;i++) {
  const mix=smooth(i/(fadeSeconds*rate-1));
  for(let ch=0;ch<2;ch++) {
    const p=i*4+ch*2;
    seam.writeInt16LE(Math.round(tail.readInt16LE(p)*(1-mix)+beginning.readInt16LE(p)*mix),p);
  }
}
fs.writeSync(fd,seam,0,seam.length,44); fs.closeSync(fd);
console.log(`Rendered ${seconds}s stereo to ${output}; peak ${peak.toFixed(3)}`);
