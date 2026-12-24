#!/usr/bin/env node
/**
 * Phase 7 Procedural & Synthesized Audio Generator for The Whispering Wilds.
 *
 * Generates genuine, warm multi-harmonic and filtered-noise WAV assets for:
 *   - Cinematic Intro (bronze temple bell, dawn ambience, dawn birds)
 *   - Clean tactile UI feedback (no harsh high-pitched sine beeps)
 *   - Footsteps & temple interactions
 *   - 8 Tamil Nadu regional soundscapes + weather/night layers
 *   - 10 Occupation foley SFX categories
 *   - Localized EN / TA NPC synthesized formant/melodic vocal cues
 *
 * NOTE ON PROVENANCE: All generated files are 100% in-repo procedural/synthesized DSP assets.
 * Do not represent synthesized vocal cues or generated foley as licensed commercial/studio recordings.
 */

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const ROOT = path.resolve(__dirname, '..');
const UNITY_AUDIO = path.join(ROOT, 'unity', 'Assets', '_Project', 'Audio');
const UNITY_RES_AUDIO = path.join(ROOT, 'unity', 'Assets', '_Project', 'Resources', 'Audio');
const SR = 44100;

// Deterministic PRNG so audio builds are reproducible and hash-stable
function createRng(seed) {
  let state = seed >>> 0;
  return () => {
    state = (Math.imul(1664525, state) + 1013904223) >>> 0;
    return state / 4294967296;
  };
}

function writeWav(filePath, samples, sampleRate = SR, peakTarget = 0.72) {
  const n = samples.length;
  let peak = 0;
  for (let i = 0; i < n; i++) {
    const a = Math.abs(samples[i]);
    if (a > peak) peak = a;
  }
  const gain = peak > 1e-6 ? Math.min(peakTarget / peak, 4.0) : 1.0;

  const dataSize = n * 2;
  const buf = Buffer.alloc(44 + dataSize);
  buf.write('RIFF', 0);
  buf.writeUInt32LE(36 + dataSize, 4);
  buf.write('WAVE', 8);
  buf.write('fmt ', 12);
  buf.writeUInt32LE(16, 16);
  buf.writeUInt16LE(1, 20);
  buf.writeUInt16LE(1, 22);
  buf.writeUInt32LE(sampleRate, 24);
  buf.writeUInt32LE(sampleRate * 2, 28);
  buf.writeUInt16LE(2, 32);
  buf.writeUInt16LE(16, 34);
  buf.write('data', 36);
  buf.writeUInt32LE(dataSize, 40);

  for (let i = 0; i < n; i++) {
    let v = samples[i] * gain;
    if (v > 0.99) v = 0.99;
    else if (v < -0.99) v = -0.99;
    const pcm = v < 0 ? Math.round(v * 32768) : Math.round(v * 32767);
    buf.writeInt16LE(pcm, 44 + i * 2);
  }

  fs.mkdirSync(path.dirname(filePath), { recursive: true });
  fs.writeFileSync(filePath, buf);
}

function writeBoth(relFromAudioRoot, samples, sampleRate = SR, peakTarget = 0.72, alsoPutInProjectAudio = true) {
  const resOut = path.join(UNITY_RES_AUDIO, relFromAudioRoot);
  writeWav(resOut, samples, sampleRate, peakTarget);
  if (alsoPutInProjectAudio) {
    const projOut = path.join(UNITY_AUDIO, relFromAudioRoot);
    writeWav(projOut, samples, sampleRate, peakTarget);
  }
}

function mixInto(base, add, startSample, gain = 1.0) {
  const len = add.length;
  for (let i = 0; i < len; i++) {
    const idx = startSample + i;
    if (idx >= 0 && idx < base.length) {
      base[idx] += add[i] * gain;
    }
  }
}

function onePoleLP(arr, cutoffHz, sr = SR) {
  const out = new Float32Array(arr.length);
  const rc = 1 / (2 * Math.PI * cutoffHz);
  const dt = 1 / sr;
  const alpha = dt / (rc + dt);
  out[0] = arr[0] || 0;
  for (let i = 1; i < arr.length; i++) {
    out[i] = out[i - 1] + alpha * (arr[i] - out[i - 1]);
  }
  return out;
}

function onePoleHP(arr, cutoffHz, sr = SR) {
  const out = new Float32Array(arr.length);
  const rc = 1 / (2 * Math.PI * cutoffHz);
  const dt = 1 / sr;
  const alpha = rc / (rc + dt);
  out[0] = arr[0] || 0;
  for (let i = 1; i < arr.length; i++) {
    out[i] = alpha * (out[i - 1] + arr[i] - arr[i - 1]);
  }
  return out;
}

function makeSeamlessLoop(buf, crossfadeSec, sr = SR) {
  const cf = Math.min(Math.floor(sr * crossfadeSec), Math.floor(buf.length / 4));
  const out = new Float32Array(buf.length - cf);
  for (let i = 0; i < out.length; i++) out[i] = buf[i];
  for (let i = 0; i < cf; i++) {
    const t = i / cf;
    const fadeIn = Math.sin(t * Math.PI * 0.5);
    const fadeOut = Math.cos(t * Math.PI * 0.5);
    out[i] = buf[i] * fadeIn + buf[out.length + i] * fadeOut;
  }
  return out;
}

function filteredNoise(len, seed, lpHz, hpHz = 40, sr = SR) {
  const rng = createRng(seed);
  const raw = new Float32Array(len);
  for (let i = 0; i < len; i++) {
    raw[i] = rng() * 2 - 1;
  }
  const lp = onePoleLP(raw, lpHz, sr);
  return hpHz > 0 ? onePoleHP(lp, hpHz, sr) : lp;
}

// ---------- 1. CORE INTRO / UI / INTERACTIONS / FOOTSTEPS ----------

function genTempleBell() {
  const dur = 3.2;
  const len = Math.floor(dur * SR);
  const out = new Float32Array(len);
  const f0 = 392.0; // G4 bronze temple bell
  const partials = [
    [0.5, 0.25, 1.0],
    [1.0, 0.65, 1.3],
    [1.003, 0.28, 1.4], // warm beating
    [1.498, 0.30, 1.8],
    [2.0, 0.32, 2.3],
    [2.756, 0.22, 3.2],
    [4.07, 0.14, 4.8],
    [5.40, 0.08, 6.5],
  ];
  const clapperNoise = filteredNoise(Math.floor(0.04 * SR), 101, 2200, 200);
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const attack = 1 - Math.exp(-t * 280);
    let s = 0;
    for (const [ratio, amp, decay] of partials) {
      s += Math.sin(2 * Math.PI * f0 * ratio * t) * amp * Math.exp(-t * decay);
    }
    if (i < clapperNoise.length) {
      s += clapperNoise[i] * 0.35 * Math.exp(-t * 140);
    }
    out[i] = s * attack;
  }
  return onePoleLP(out, 6500);
}

function genTempleAmbience() {
  const totalSec = 10.0;
  const len = Math.floor(totalSec * SR);
  const out = new Float32Array(len);
  const wind = filteredNoise(len, 202, 520, 70);
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const swell = 0.65 + 0.35 * Math.sin(2 * Math.PI * 0.18 * t);
    // Very soft harmonic tanpura warmth + stone breeze
    const drone =
      Math.sin(2 * Math.PI * 130.81 * t) * 0.045 +
      Math.sin(2 * Math.PI * 196.0 * t) * 0.032 +
      Math.sin(2 * Math.PI * 261.63 * t) * 0.018;
    const chime =
      Math.sin(2 * Math.PI * 523.25 * t) *
      0.015 *
      Math.max(0, Math.sin(2 * Math.PI * 0.25 * t));
    out[i] = wind[i] * 0.38 * swell + drone + chime;
  }
  return makeSeamlessLoop(out, 1.2);
}

function birdCall(baseHz, glideHz, durSec, seed) {
  const len = Math.floor(durSec * SR);
  const out = new Float32Array(len);
  const rng = createRng(seed);
  const vibratoRate = 18 + rng() * 14;
  let phase = 0;
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const u = i / len;
    const env = Math.sin(Math.PI * u) * Math.exp(-t * 3.5);
    const freq = baseHz + glideHz * u + Math.sin(2 * Math.PI * vibratoRate * t) * 35;
    phase += (2 * Math.PI * freq) / SR;
    out[i] = (Math.sin(phase) * 0.8 + Math.sin(phase * 2) * 0.16) * env;
  }
  return out;
}

function genBirds() {
  const totalSec = 7.0;
  const len = Math.floor(totalSec * SR);
  const out = filteredNoise(len, 303, 950, 140);
  for (let i = 0; i < out.length; i++) out[i] *= 0.12;

  const events = [
    [0.35, 1380, 420, 0.22, 1],
    [0.65, 1520, 480, 0.26, 2], // koel-like ascending motif
    [1.65, 2150, -350, 0.12, 3],
    [1.82, 2300, -400, 0.11, 4],
    [2.60, 1420, 460, 0.24, 5],
    [2.95, 1600, 520, 0.28, 6],
    [4.10, 2480, -320, 0.10, 7],
    [4.28, 2550, 260, 0.12, 8],
    [5.35, 1720, -280, 0.16, 9],
  ];
  for (const [at, f0, glide, d, seed] of events) {
    mixInto(out, birdCall(f0, glide, d, seed + 50), Math.floor(at * SR), 0.55);
  }
  return makeSeamlessLoop(onePoleLP(out, 5500), 1.0);
}

function genUiClick() {
  const dur = 0.075;
  const len = Math.floor(dur * SR);
  const out = new Float32Array(len);
  const body = filteredNoise(len, 404, 1800, 180);
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const env = Math.exp(-t * 68) * (1 - Math.exp(-t * 900));
    const wood = Math.sin(2 * Math.PI * 540 * t) * 0.45 + Math.sin(2 * Math.PI * 810 * t) * 0.2;
    out[i] = (wood + body[i] * 0.3) * env;
  }
  return onePoleLP(out, 3200);
}

function genUiHover() {
  const dur = 0.055;
  const len = Math.floor(dur * SR);
  const out = new Float32Array(len);
  const brush = filteredNoise(len, 405, 1400, 250);
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const env = Math.sin((i / len) * Math.PI) * Math.exp(-t * 50);
    out[i] = (Math.sin(2 * Math.PI * 420 * t) * 0.18 + brush[i] * 0.15) * env;
  }
  return onePoleLP(out, 2200, SR);
}

function genFootstep(surface, seed) {
  const dur = surface === 'water' ? 0.28 : 0.18;
  const len = Math.floor(dur * SR);
  const lp = surface === 'water' ? 3800 : surface === 'grass' ? 3200 : surface === 'sand' ? 2800 : surface === 'mud' ? 1100 : 2100;
  const hp = surface === 'mud' ? 90 : 180;
  const n = filteredNoise(len, seed, lp, hp);
  const out = new Float32Array(len);
  const thudFreq = surface === 'stone' ? 165 : surface === 'mud' ? 95 : surface === 'water' ? 240 : 130;
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const atk = 1 - Math.exp(-t * 350);
    const dec = Math.exp(-t * (surface === 'water' ? 14 : 26));
    const thud = Math.sin(2 * Math.PI * thudFreq * Math.exp(-t * 8) * t) * 0.42;
    out[i] = (n[i] * 0.72 + thud) * atk * dec;
  }
  return out;
}

function genInteraction(type) {
  if (type === 'stone_click') {
    const len = Math.floor(0.22 * SR);
    const n = filteredNoise(len, 501, 2400, 300);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      out[i] = (Math.sin(2 * Math.PI * 620 * t) * 0.45 + Math.sin(2 * Math.PI * 980 * t) * 0.25 + n[i] * 0.35) * Math.exp(-t * 28);
    }
    return out;
  }
  if (type === 'wrong_answer') {
    const len = Math.floor(0.32 * SR);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const env = Math.exp(-t * 10) * (1 - Math.exp(-t * 180));
      out[i] = (Math.sin(2 * Math.PI * 164.81 * t) * 0.5 + Math.sin(2 * Math.PI * 155.56 * t) * 0.42) * env;
    }
    return onePoleLP(out, 1200);
  }
  if (type === 'puzzle_success') {
    const len = Math.floor(0.75 * SR);
    const out = new Float32Array(len);
    const notes = [392.0, 493.88, 587.33, 783.99];
    notes.forEach((f, idx) => {
      const start = Math.floor(idx * 0.085 * SR);
      for (let i = 0; i < Math.floor(0.45 * SR); i++) {
        const t = i / SR;
        const pos = start + i;
        if (pos < len) {
          out[pos] += (Math.sin(2 * Math.PI * f * t) * 0.5 + Math.sin(2 * Math.PI * f * 2 * t) * 0.16) * Math.exp(-t * 5.2);
        }
      }
    });
    return onePoleLP(out, 4500);
  }
  // door_open
  const len = Math.floor(0.55 * SR);
  const n = filteredNoise(len, 504, 650, 45);
  const out = new Float32Array(len);
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const env = Math.sin((i / len) * Math.PI);
    out[i] = (n[i] * 0.6 + Math.sin(2 * Math.PI * 75 * t) * 0.42 * Math.exp(-t * 5)) * env;
  }
  return out;
}

// ---------- 2. REGIONAL SOUNDSCAPES & WEATHER LAYERS ----------

function genRegionAmbience(region) {
  const totalSec = 9.0;
  const len = Math.floor(totalSec * SR);
  const seedBase = {
    chennai: 601,
    thanjavur: 602,
    pichavaram: 603,
    chettinad: 604,
    mamallapuram: 605,
    madurai: 606,
    nilgiris: 607,
    kanyakumari: 608,
  }[region] || 609;

  const baseNoise = filteredNoise(len, seedBase, region === 'chennai' || region === 'madurai' ? 1100 : 850, 75);
  const highShimmer = filteredNoise(len, seedBase + 100, 3600, 1200);
  const out = new Float32Array(len);

  for (let i = 0; i < len; i++) {
    const t = i / SR;
    if (region === 'mamallapuram' || region === 'kanyakumari') {
      const waveRate = region === 'kanyakumari' ? 0.24 : 0.19;
      const swell = Math.pow(0.5 + 0.5 * Math.sin(2 * Math.PI * waveRate * t), 1.6);
      const foam = Math.pow(0.5 + 0.5 * Math.sin(2 * Math.PI * waveRate * t - 0.6), 3.0);
      out[i] = baseNoise[i] * (0.25 + 0.65 * swell) + highShimmer[i] * 0.16 * foam;
    } else if (region === 'chennai') {
      const breeze = 0.65 + 0.25 * Math.sin(2 * Math.PI * 0.15 * t);
      const harborHum = Math.sin(2 * Math.PI * 98 * t) * 0.04 + Math.sin(2 * Math.PI * 147 * t) * 0.02;
      out[i] = baseNoise[i] * 0.55 * breeze + highShimmer[i] * 0.08 + harborHum;
    } else if (region === 'pichavaram') {
      const ripple = 0.5 + 0.5 * Math.sin(2 * Math.PI * 0.42 * t);
      const cicada = Math.sin(2 * Math.PI * 3400 * t) * 0.012 * (0.5 + 0.5 * Math.sin(2 * Math.PI * 7.5 * t));
      out[i] = baseNoise[i] * 0.45 + highShimmer[i] * 0.22 * ripple + cicada;
    } else if (region === 'madurai') {
      const marketWash = 0.72 + 0.22 * Math.sin(2 * Math.PI * 0.35 * t);
      const distantChime = Math.sin(2 * Math.PI * 587.33 * t) * 0.022 * Math.exp(-((t % 3.0) * 1.8));
      out[i] = baseNoise[i] * 0.58 * marketWash + highShimmer[i] * 0.14 + distantChime;
    } else if (region === 'nilgiris') {
      const gust = 0.45 + 0.55 * (0.5 + 0.5 * Math.sin(2 * Math.PI * 0.22 * t));
      out[i] = baseNoise[i] * 0.5 * gust + highShimmer[i] * 0.20 * gust;
    } else if (region === 'chettinad') {
      const courtyardBreeze = 0.65 + 0.25 * Math.sin(2 * Math.PI * 0.18 * t);
      out[i] = baseNoise[i] * 0.42 * courtyardBreeze + highShimmer[i] * 0.10;
    } else {
      // thanjavur river/paddy
      const canal = 0.6 + 0.4 * Math.sin(2 * Math.PI * 0.31 * t);
      out[i] = baseNoise[i] * 0.45 + highShimmer[i] * 0.24 * canal;
    }
  }

  // Regional acoustic character motifs
  if (region === 'thanjavur' || region === 'chettinad' || region === 'nilgiris') {
    mixInto(out, birdCall(1450, 420, 0.22, seedBase + 1), Math.floor(1.4 * SR), 0.28);
    mixInto(out, birdCall(1640, 440, 0.24, seedBase + 2), Math.floor(4.8 * SR), 0.26);
  }
  if (region === 'madurai' || region === 'kanyakumari') {
    const bellFade = birdCall(660, -10, 0.45, seedBase + 3);
    mixInto(out, bellFade, Math.floor(2.2 * SR), 0.14);
  }

  return makeSeamlessLoop(onePoleLP(out, 4800), 1.1);
}

function genWeatherRain() {
  const len = Math.floor(8.0 * SR);
  const rainMid = filteredNoise(len, 701, 2800, 320);
  const drops = filteredNoise(len, 702, 5400, 1800);
  const thunder = filteredNoise(len, 703, 180, 32);
  const out = new Float32Array(len);
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const rumbleEnv = Math.exp(-Math.pow((t - 4.0) / 1.1, 2));
    out[i] = rainMid[i] * 0.55 + drops[i] * 0.25 + thunder[i] * 0.35 * rumbleEnv;
  }
  return makeSeamlessLoop(out, 1.0);
}

function genWeatherWind() {
  const len = Math.floor(8.0 * SR);
  const wind = filteredNoise(len, 704, 720, 65);
  const whistle = filteredNoise(len, 705, 1250, 520);
  const out = new Float32Array(len);
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const gust = 0.4 + 0.6 * (0.5 + 0.5 * Math.sin(2 * Math.PI * 0.25 * t));
    out[i] = wind[i] * 0.68 * gust + whistle[i] * 0.24 * gust * gust;
  }
  return makeSeamlessLoop(out, 1.0);
}

function genNightCrickets() {
  const len = Math.floor(6.0 * SR);
  const bed = filteredNoise(len, 706, 620, 80);
  const out = new Float32Array(len);
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const pulse = Math.max(0, Math.sin(2 * Math.PI * 14 * t)) * (Math.sin(2 * Math.PI * 1.5 * t) > 0.1 ? 1 : 0);
    const chirp = (Math.sin(2 * Math.PI * 3750 * t) * 0.12 + Math.sin(2 * Math.PI * 3920 * t) * 0.08) * pulse;
    out[i] = bed[i] * 0.22 + chirp;
  }
  return makeSeamlessLoop(out, 0.8);
}

// ---------- 3. OCCUPATION FOLEY SFX ----------

function genOccupationSfx(kind) {
  if (kind === 'sfx_farm_tool') {
    const len = Math.floor(0.38 * SR);
    const soil = filteredNoise(len, 801, 1600, 140);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const thump = Math.sin(2 * Math.PI * 135 * Math.exp(-t * 10) * t) * 0.55 * Math.exp(-t * 16);
      const scrape = soil[i] * 0.6 * Math.exp(-t * 9);
      out[i] = thump + scrape;
    }
    return out;
  }
  if (kind === 'sfx_crop_harvest') {
    const len = Math.floor(0.32 * SR);
    const rustle = filteredNoise(len, 802, 4200, 900);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const slice = Math.sin(2 * Math.PI * (900 - t * 1400) * t) * 0.25 * Math.exp(-t * 28);
      out[i] = (rustle[i] * 0.7 * Math.sin(Math.PI * (i / len)) + slice);
    }
    return out;
  }
  if (kind === 'sfx_woodcut_chop') {
    const len = Math.floor(0.35 * SR);
    const crack = filteredNoise(len, 803, 2800, 220);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const impact = Math.sin(2 * Math.PI * 210 * Math.exp(-t * 14) * t) * 0.72 * Math.exp(-t * 18);
      const ring = Math.sin(2 * Math.PI * 640 * t) * 0.16 * Math.exp(-t * 24);
      out[i] = impact + ring + crack[i] * 0.45 * Math.exp(-t * 22);
    }
    return out;
  }
  if (kind === 'sfx_woodcut_fell') {
    const len = Math.floor(0.95 * SR);
    const rumble = filteredNoise(len, 804, 650, 45);
    const crack = filteredNoise(len, 805, 3200, 500);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const thud = t > 0.42 ? Math.sin(2 * Math.PI * 78 * Math.exp(-(t - 0.42) * 8) * (t - 0.42)) * 0.8 * Math.exp(-(t - 0.42) * 6) : 0;
      const snap = t < 0.3 ? crack[i] * 0.45 * Math.exp(-t * 7) : 0;
      out[i] = snap + thud + rumble[i] * 0.55 * (t > 0.38 ? Math.exp(-(t - 0.38) * 3.5) : 0.2);
    }
    return out;
  }
  if (kind === 'sfx_fishing_cast') {
    const len = Math.floor(0.55 * SR);
    const whoosh = filteredNoise(len, 806, 2200, 350);
    const splash = filteredNoise(len, 807, 4000, 700);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const wEnv = t < 0.22 ? Math.sin((t / 0.22) * Math.PI) * 0.45 : 0;
      const sEnv = t >= 0.22 ? Math.exp(-(t - 0.22) * 10) * 0.75 : 0;
      const plop = t >= 0.22 ? Math.sin(2 * Math.PI * (220 + (t - 0.22) * 520) * (t - 0.22)) * 0.45 * Math.exp(-(t - 0.22) * 24) : 0;
      out[i] = whoosh[i] * wEnv + splash[i] * sEnv + plop;
    }
    return out;
  }
  if (kind === 'sfx_fishing_reel') {
    const len = Math.floor(0.5 * SR);
    const splash = filteredNoise(len, 808, 3600, 600);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const clicks = Math.max(0, Math.sin(2 * Math.PI * 16 * t)) * Math.sin(2 * Math.PI * 1150 * t) * 0.25;
      out[i] = (splash[i] * 0.55 + clicks) * Math.exp(-t * 3.8);
    }
    return out;
  }
  if (kind === 'sfx_livestock_care') {
    const len = Math.floor(0.55 * SR);
    const liquid = filteredNoise(len, 809, 2600, 500);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const bell = (Math.sin(2 * Math.PI * 698.46 * t) * 0.35 + Math.sin(2 * Math.PI * 1420 * t) * 0.14) * Math.exp(-t * 7);
      const pour = liquid[i] * 0.32 * Math.sin(Math.PI * (i / len));
      out[i] = bell + pour;
    }
    return out;
  }
  if (kind === 'sfx_stone_carve') {
    const len = Math.floor(0.32 * SR);
    const dust = filteredNoise(len, 810, 4500, 900);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const chisel = (Math.sin(2 * Math.PI * 1480 * t) * 0.42 + Math.sin(2 * Math.PI * 2390 * t) * 0.26 + Math.sin(2 * Math.PI * 3810 * t) * 0.12) * Math.exp(-t * 28);
      out[i] = chisel + dust[i] * 0.25 * Math.exp(-t * 16);
    }
    return out;
  }
  if (kind === 'sfx_tile_craft') {
    const len = Math.floor(0.36 * SR);
    const press = filteredNoise(len, 811, 1400, 120);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const slap = Math.sin(2 * Math.PI * 185 * t) * 0.5 * Math.exp(-t * 20);
      const clack = Math.sin(2 * Math.PI * 520 * t) * 0.2 * Math.exp(-t * 32);
      out[i] = slap + clack + press[i] * 0.4 * Math.exp(-t * 11);
    }
    return out;
  }
  if (kind === 'sfx_flower_gather') {
    const len = Math.floor(0.35 * SR);
    const petals = filteredNoise(len, 812, 4800, 1100);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const softBell = Math.sin(2 * Math.PI * 880 * t) * 0.16 * Math.exp(-t * 9);
      out[i] = petals[i] * 0.45 * Math.sin(Math.PI * (i / len)) + softBell;
    }
    return out;
  }
  if (kind === 'sfx_cooking_firewood') {
    const len = Math.floor(0.55 * SR);
    const fire = filteredNoise(len, 813, 3200, 350);
    const thump = filteredNoise(len, 814, 900, 80);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const log = Math.sin(2 * Math.PI * 140 * t) * 0.45 * Math.exp(-t * 22);
      const crackle = (i % 1900 < 90) ? fire[i] * 0.7 : fire[i] * 0.25;
      out[i] = log + thump[i] * 0.3 * Math.exp(-t * 12) + crackle * Math.exp(-t * 3.5);
    }
    return out;
  }
  if (kind === 'sfx_cooking_simmer') {
    const len = Math.floor(0.65 * SR);
    const sizzle = filteredNoise(len, 815, 4800, 1200);
    const out = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      const t = i / SR;
      const bubble = Math.sin(2 * Math.PI * (320 + 180 * Math.sin(2 * Math.PI * 6 * t)) * t) * 0.14;
      out[i] = (sizzle[i] * 0.55 + bubble) * Math.sin(Math.PI * (i / len));
    }
    return out;
  }
  // sfx_market_coin
  const len = Math.floor(0.45 * SR);
  const out = new Float32Array(len);
  const coins = [
    [0.0, 2150],
    [0.07, 2580],
    [0.14, 2940],
  ];
  for (const [at, f] of coins) {
    const start = Math.floor(at * SR);
    for (let i = 0; i < Math.floor(0.28 * SR); i++) {
      const t = i / SR;
      if (start + i < len) {
        out[start + i] += (Math.sin(2 * Math.PI * f * t) * 0.45 + Math.sin(2 * Math.PI * f * 1.49 * t) * 0.22) * Math.exp(-t * 16);
      }
    }
  }
  return out;
}

// ---------- 4. SYNTHESIZED LOCALIZED EN/TA NPC VOCAL CUES ----------

/**
 * Generates a warm vocal-like formant cadence motif (no harsh single sine!).
 * Uses low fundamental + formant resonance band + soft syllable envelope.
 */
function genVocalCue(syllables, pitchBase, seed) {
  const dur = syllables.length * 0.17 + 0.12;
  const len = Math.floor(dur * SR);
  const breath = filteredNoise(len, seed, 1800, 400);
  const out = new Float32Array(len);

  let cursor = 0.03;
  syllables.forEach((syl, idx) => {
    const sLen = Math.floor(syl.d * SR);
    const start = Math.floor(cursor * SR);
    let phase = 0;
    for (let i = 0; i < sLen; i++) {
      const u = i / sLen;
      const t = i / SR;
      const f0 = pitchBase * (syl.f0 + syl.glide * u);
      phase += (2 * Math.PI * f0) / SR;
      const env = Math.sin(Math.PI * u) * (1 - Math.exp(-t * 60));
      // Warm vocal formant blend (fundamental + 2nd + formant harmonic peak)
      const f1Harm = Math.round(syl.formant1 / Math.max(80, f0));
      const f2Harm = Math.round(syl.formant2 / Math.max(80, f0));
      const raw =
        Math.sin(phase) * 0.50 +
        Math.sin(phase * 2) * 0.25 +
        Math.sin(phase * Math.max(3, f1Harm)) * 0.22 +
        Math.sin(phase * Math.max(5, f2Harm)) * 0.10;
      const pos = start + i;
      if (pos < len) {
        out[pos] += (raw + breath[pos] * 0.05) * env;
      }
    }
    cursor += syl.d + (idx === syllables.length - 1 ? 0 : 0.035);
  });

  return onePoleLP(out, 2400);
}

function generateAll() {
  // 1. Replace harsh baseline WAVs in both Audio/ & Resources/Audio/
  writeBoth('Ambience/temple_bell.wav', genTempleBell(), SR, 0.72, true);
  writeBoth('Ambience/temple_ambience.wav', genTempleAmbience(), SR, 0.55, true);
  writeBoth('Ambience/birds.wav', genBirds(), SR, 0.58, true);

  writeBoth('UI/ui_click.wav', genUiClick(), SR, 0.50, false);
  writeBoth('UI/ui_hover.wav', genUiHover(), SR, 0.25, false);

  writeBoth('Interactions/stone_click.wav', genInteraction('stone_click'), SR, 0.60, true);
  writeBoth('Interactions/wrong_answer.wav', genInteraction('wrong_answer'), SR, 0.52, true);
  writeBoth('Interactions/puzzle_success.wav', genInteraction('puzzle_success'), SR, 0.64, true);
  writeBoth('Interactions/door_open.wav', genInteraction('door_open'), SR, 0.62, true);

  writeBoth('Footsteps/footstep_stone.wav', genFootstep('stone', 901), SR, 0.55, false);
  writeBoth('Footsteps/footstep_mud.wav', genFootstep('mud', 902), SR, 0.58, false);
  writeBoth('Footsteps/footstep_grass.wav', genFootstep('grass', 903), SR, 0.50, false);
  writeBoth('Footsteps/footstep_water.wav', genFootstep('water', 904), SR, 0.60, false);
  writeBoth('Footsteps/footstep_sand.wav', genFootstep('sand', 905), SR, 0.52, false);

  // 2. Regional Environmental Audio + Weather/Time Layers (stored in Resources/Audio/Ambience for runtime)
  const regions = ['chennai', 'thanjavur', 'pichavaram', 'chettinad', 'mamallapuram', 'madurai', 'nilgiris', 'kanyakumari'];
  for (const r of regions) {
    writeBoth(`Ambience/env_${r}.wav`, genRegionAmbience(r), SR, 0.55, false);
  }
  writeBoth('Ambience/weather_rain.wav', genWeatherRain(), SR, 0.58, false);
  writeBoth('Ambience/weather_wind.wav', genWeatherWind(), SR, 0.52, false);
  writeBoth('Ambience/env_night_crickets.wav', genNightCrickets(), SR, 0.45, false);

  // 3. Occupation SFX (Resources/Audio/SFX/Occupations)
  const occupationSfx = [
    'sfx_farm_tool',
    'sfx_crop_harvest',
    'sfx_woodcut_chop',
    'sfx_woodcut_fell',
    'sfx_fishing_cast',
    'sfx_fishing_reel',
    'sfx_livestock_care',
    'sfx_stone_carve',
    'sfx_tile_craft',
    'sfx_flower_gather',
    'sfx_cooking_firewood',
    'sfx_cooking_simmer',
    'sfx_market_coin',
  ];
  for (const name of occupationSfx) {
    writeBoth(`SFX/Occupations/${name}.wav`, genOccupationSfx(name), SR, 0.68, false);
  }

  // 4. Localized EN/TA Synthesized Vocal Cues (Resources/Audio/Voice/EN|TA)
  // Tamil cadences ("Va-nak-kam", elders, artisans, rhythmic pair chatter)
  writeBoth('Voice/TA/greet_warm.wav', genVocalCue([
    { f0: 0.96, glide: 0.08, d: 0.13, formant1: 580, formant2: 1150 },
    { f0: 1.05, glide: 0.10, d: 0.15, formant1: 680, formant2: 1200 },
    { f0: 1.12, glide: -0.06, d: 0.18, formant1: 520, formant2: 1050 },
  ], 175, 1101), SR, 0.52, false);
  writeBoth('Voice/TA/dialogue_elder.wav', genVocalCue([
    { f0: 0.95, glide: 0.04, d: 0.16, formant1: 500, formant2: 980 },
    { f0: 1.02, glide: -0.05, d: 0.18, formant1: 620, formant2: 1100 },
    { f0: 0.92, glide: -0.08, d: 0.20, formant1: 480, formant2: 920 },
  ], 145, 1102), SR, 0.52, false);
  writeBoth('Voice/TA/dialogue_artisan.wav', genVocalCue([
    { f0: 1.00, glide: 0.12, d: 0.12, formant1: 640, formant2: 1280 },
    { f0: 1.10, glide: 0.02, d: 0.14, formant1: 560, formant2: 1450 },
    { f0: 1.02, glide: -0.04, d: 0.16, formant1: 610, formant2: 1180 },
  ], 185, 1103), SR, 0.52, false);
  writeBoth('Voice/TA/chatter_murmur.wav', genVocalCue([
    { f0: 0.98, glide: 0.06, d: 0.12, formant1: 560, formant2: 1100 },
    { f0: 1.08, glide: -0.04, d: 0.14, formant1: 620, formant2: 1250 },
    { f0: 0.92, glide: 0.05, d: 0.15, formant1: 520, formant2: 1020 },
  ], 165, 1104), SR, 0.45, false);

  // English cadences
  writeBoth('Voice/EN/greet_warm.wav', genVocalCue([
    { f0: 1.04, glide: 0.10, d: 0.14, formant1: 600, formant2: 1350 },
    { f0: 0.96, glide: -0.08, d: 0.17, formant1: 520, formant2: 1100 },
  ], 178, 1201), SR, 0.52, false);
  writeBoth('Voice/EN/dialogue_elder.wav', genVocalCue([
    { f0: 0.96, glide: -0.04, d: 0.18, formant1: 490, formant2: 960 },
    { f0: 1.00, glide: -0.06, d: 0.19, formant1: 540, formant2: 1040 },
  ], 142, 1202), SR, 0.52, false);
  writeBoth('Voice/EN/dialogue_artisan.wav', genVocalCue([
    { f0: 1.06, glide: 0.08, d: 0.13, formant1: 620, formant2: 1380 },
    { f0: 1.00, glide: 0.04, d: 0.14, formant1: 580, formant2: 1280 },
  ], 188, 1203), SR, 0.52, false);
  writeBoth('Voice/EN/chatter_murmur.wav', genVocalCue([
    { f0: 1.00, glide: 0.05, d: 0.13, formant1: 550, formant2: 1220 },
    { f0: 0.93, glide: -0.05, d: 0.15, formant1: 500, formant2: 1080 },
  ], 168, 1204), SR, 0.45, false);

  // 5. Remove redundant duplicate loose WAVs in Resources/Audio root
  const dupLoose = ['birds', 'temple_ambience', 'temple_bell', 'ui_click', 'ui_hover'];
  for (const name of dupLoose) {
    for (const ext of ['.wav', '.wav.meta']) {
      const p = path.join(UNITY_RES_AUDIO, name + ext);
      if (fs.existsSync(p)) {
        fs.unlinkSync(p);
        console.log('Removed redundant duplicate:', path.relative(ROOT, p));
      }
    }
  }

  // 6. Sync SHA-256 hashes & quality metadata in assets/audio/audio-manifest.json
  const manifestPath = path.join(ROOT, 'assets', 'audio', 'audio-manifest.json');
  const manifest = JSON.parse(fs.readFileSync(manifestPath, 'utf8'));
  const updates = {
    'audio.unity.ambience.temple_ambience': 'Multi-layered procedural temple sanctuary breeze, chimes, and tanpura ambience loop (10s seamless)',
    'audio.unity.ambience.temple_bell': 'Procedural bronze Tamil temple bell with inharmonic partials and wooden clapper strike (3.2s)',
    'audio.unity.ambience.birds': 'Procedural Tamil Nadu dawn birdsong ensemble (koel, bulbul, sparrow) with soft canopy breeze (7s seamless)',
    'audio.unity.footsteps.stone': 'Procedural damped sandal/stone heel foley footstep (no raw sine)',
    'audio.unity.interactions.stone_click': 'Procedural resonant granite stone mechanism click (no raw sine)',
    'audio.unity.interactions.wrong_answer': 'Procedural low wooden/tabla muted thud feedback (no raw sine)',
    'audio.unity.interactions.puzzle_success': 'Procedural 4-note Carnatic stone chime chord progression (no raw sine)',
    'audio.unity.interactions.door_open': 'Procedural carved stone/teakwood sanctuary door slide + thud (no raw sine)',
    'audio.unity.ui.ui_click': 'Procedural soft rosewood tactile UI tap (no harsh 1200 Hz beep)',
    'audio.unity.ui.ui_hover': 'Procedural subtle wood-brush UI hover cue (no harsh 800 Hz beep)',
  };

  for (const entry of manifest.assets) {
    if (entry.filePresent && entry.path) {
      const abs = path.join(ROOT, entry.path);
      if (fs.existsSync(abs)) {
        entry.sha256 = crypto.createHash('sha256').update(fs.readFileSync(abs)).digest('hex').toUpperCase();
        if (updates[entry.id]) {
          entry.quality = updates[entry.id];
          entry.creator = 'generate-phase7-audio.js';
        }
      }
    }
  }
  manifest.lastAudited = new Date().toISOString().slice(0, 10);
  fs.writeFileSync(manifestPath, JSON.stringify(manifest, null, 2) + '\n');

  console.log('Phase 7 audio synthesis + manifest sync complete!');
}

generateAll();
