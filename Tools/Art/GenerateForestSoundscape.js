// Render the original Forest ambient loop. Run from the project root with Node.js.
// The WAV is stereo PCM. Unity imports it as a streaming compressed clip.
const fs = require('fs');
const rate = 24000, seconds = 720, fadeSeconds = 2, total = rate * seconds;
const output = 'Assets/Audio/ForestRainAmbient.wav';
let state = 0x4f524553;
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
// Twelve-second harmonies, with a slow return to the opening chord.
const chords = [
  [38, 50, 57, 61, 64], [35, 47, 54, 57, 62],
  [31, 47, 55, 59, 62], [33, 45, 52, 57, 61],
  [38, 50, 57, 62, 66], [30, 45, 54, 57, 61],
  [31, 47, 55, 59, 64], [33, 45, 52, 59, 62]
];
const scale = [62, 64, 66, 69, 71, 74, 76, 78];
for (let bar = 0; bar < seconds/12; bar++) {
  const t = bar*12, chord = chords[bar % chords.length];
  add(t, 16, 'pad', hz(chord[0]), .028, 0);
  for (let k=1; k<5; k++)
    add(t + (k-1)*.19, 15.5, 'pad', hz(chord[k]), .018, (k-2.5)*.4);
  // Sparse, varied felt-bell phrases and quiet stereo echoes.
  let beat = 1 + random()*2;
  const count = 2 + Math.floor(random()*3);
  for (let k=0; k<count; k++) {
    const note = random() < .42 ? chord[2 + Math.floor(random()*3)] : scale[Math.floor(random()*scale.length)];
    const pan = random()*1.2-.6, at = t+beat;
    add(at, 5.2, 'bell', hz(note), .075 + random()*.025, pan);
    add(at+.43, 4.8, 'bell', hz(note), .019, -pan);
    beat += 1.7 + random()*2;
    if (beat > 11.3) break;
  }
}
// Distant birds, in occasional short calls above the rain.
for (let t=8; t<seconds-5; t+=18+random()*24) {
  const pitch=1500+random()*650, pan=random()*1.6-.8;
  for (let j=0, count=2+Math.floor(random()*3); j<count; j++)
    add(t+j*.21, .12+random()*.06, 'bird', pitch+j*85, .009+random()*.005, pan);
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
  const decayTimes = [1.9, .92, .48, .24];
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
let cursor=0, active=[], peak=0, lowL=0, lowR=0, midL=0, midR=0, wind=0, dropL=0, dropR=0;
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
      if (v.type === 'bird') {
        const q=age/v.duration;
        const phase=2*Math.PI*(v.frequency*age+550*v.duration*(q*q-q*q*q/3));
        sample=(Math.sin(phase)+.18*Math.sin(2*phase))*Math.sin(Math.PI*q)**2;
      } else if (v.pad) {
        env=smooth(age/2.7)*smooth((v.duration-age)/4.2);
        sample=(v.osc[0].s*.49+v.osc[1].s*.39+v.osc[2].s*.12)*env;
      } else {
        env=smooth(age/.025)*smooth((v.duration-age)/.4);
        sample=(v.osc[0].s*v.decay[0]+.32*v.osc[1].s*v.decay[1]
          +.13*v.osc[2].s*v.decay[2]+.055*v.osc[3].s*v.decay[3])*env;
        for(let j=0;j<4;j++) v.decay[j]*=v.fall[j];
      }
      sample*=v.volume;
      left[i]+=sample*v.left; right[i]+=sample*v.right;
      if (v.type !== 'bird') for (const o of v.osc) step(o);
    }
  }
  active=active.filter(v=>v.end>end);
  const pcm=Buffer.alloc(rate*4);
  for (let i=0;i<rate;i++) {
    const a=random()*2-1, b=random()*2-1, shared=random()*2-1;
    midL=.72*midL+.28*a; midR=.72*midR+.28*b;
    lowL=.986*lowL+.014*a; lowR=.986*lowR+.014*b;
    wind=.9993*wind+.0007*shared;
    if(random()<.0018) dropL+=random()*.35;
    if(random()<.0018) dropR+=random()*.35;
    dropL*=.986; dropR*=.986;
    const l=left[i]+.095*midL+.16*lowL+.45*wind+.07*dropL;
    const r=right[i]+.095*midR+.16*lowR+.45*wind+.07*dropR;
    peak=Math.max(peak,Math.abs(l),Math.abs(r));
    pcm.writeInt16LE(Math.round(Math.max(-1,Math.min(1,l))*32767),i*4);
    pcm.writeInt16LE(Math.round(Math.max(-1,Math.min(1,r))*32767),i*4+2);
  }
  if(second<seconds) fs.writeSync(fd,pcm);
  else tail=tail ? Buffer.concat([tail,pcm]) : Buffer.from(pcm);
}
// Crossfade the extra tail into the beginning, preserving continuous rain at the seam.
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
