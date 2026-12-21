// Generate the original, royalty-free winner chime and soft firework pops.
// Run from the project root with: node Tools/Art/GenerateCelebrationChime.js
const fs = require('fs');
const path = require('path');
const rate = 22050;
const samples = new Float64Array(Math.floor(rate * 3.2));
let seed = 81571;
function noise() {
  seed = (1664525 * seed + 1013904223) >>> 0;
  return seed / 2147483648 - 1;
}
function bell(start, frequency, gain) {
  const offset = Math.floor(start * rate);
  for (let i = 0; i < rate * 1.7 && offset + i < samples.length; i++) {
    const t = i / rate;
    const attack = Math.min(1, t / 0.008);
    const wave = Math.sin(2 * Math.PI * frequency * t)
      + 0.42 * Math.sin(2 * Math.PI * frequency * 2.01 * t) * Math.exp(-3 * t)
      + 0.20 * Math.sin(2 * Math.PI * frequency * 3.98 * t) * Math.exp(-5 * t);
    samples[offset + i] += gain * attack * Math.exp(-3.5 * t) * wave;
  }
}
function pop(start, gain) {
  const offset = Math.floor(start * rate);
  let low = 0;
  for (let i = 0; i < rate * 0.35 && offset + i < samples.length; i++) {
    const t = i / rate;
    low = low * 0.88 + noise() * 0.12;
    samples[offset + i] += gain * Math.min(1, t / 0.003) * Math.exp(-18 * t) * low;
  }
}
[[0, 523.25], [0.13, 659.25], [0.26, 783.99], [0.43, 1046.5]]
  .forEach(([t, f]) => bell(t, f, 0.23));
[0.78, 1.42, 2.12].forEach(t => pop(t, 0.65));
// A quiet echo gives the chime a little space.
const dry = Float64Array.from(samples);
for (let i = Math.floor(rate * 0.085); i < samples.length; i++) {
  samples[i] += 0.16 * dry[i - Math.floor(rate * 0.085)];
  if (i >= rate * 0.17) samples[i] += 0.08 * dry[i - Math.floor(rate * 0.17)];
}
const peak = samples.reduce((max, value) => Math.max(max, Math.abs(value)), 0);
const wav = Buffer.alloc(44 + samples.length * 2);
wav.write('RIFF', 0); wav.writeUInt32LE(wav.length - 8, 4); wav.write('WAVEfmt ', 8);
wav.writeUInt32LE(16, 16); wav.writeUInt16LE(1, 20); wav.writeUInt16LE(1, 22);
wav.writeUInt32LE(rate, 24); wav.writeUInt32LE(rate * 2, 28);
wav.writeUInt16LE(2, 32); wav.writeUInt16LE(16, 34); wav.write('data', 36);
wav.writeUInt32LE(samples.length * 2, 40);
samples.forEach((value, i) => wav.writeInt16LE(Math.round(value / peak * 0.75 * 32767), 44 + i * 2));
const folder = path.join('Assets', 'Audio');
fs.mkdirSync(folder, { recursive: true });
fs.writeFileSync(path.join(folder, 'WinnerChime.wav'), wav);
