// ============================================================================
// THE WHISPERING WILDS — AMBIENT MUSIC GENERATOR
// ============================================================================
// Generates royalty-free ambient background music WAV files for all 7 Tamil
// Nadu biomes. Each track is a loopable 60-second ambient soundscape using
// synthesized tones that evoke the character of each region.
// ============================================================================

const fs = require('fs');
const path = require('path');

// ─── WAV Encoding ───────────────────────────────────────────────────────────

function writeWavFile(filePath, samples, sampleRate, channels = 1, bitsPerSample = 16) {
  const numSamples = samples.length;
  const byteRate = sampleRate * channels * (bitsPerSample / 8);
  const blockAlign = channels * (bitsPerSample / 8);
  const dataSize = numSamples * (bitsPerSample / 8);
  const bufferSize = 44 + dataSize;

  const buffer = Buffer.alloc(bufferSize);

  // RIFF header
  buffer.write('RIFF', 0);
  buffer.writeUInt32LE(bufferSize - 8, 4);
  buffer.write('WAVE', 8);

  // fmt chunk
  buffer.write('fmt ', 12);
  buffer.writeUInt32LE(16, 16); // chunk size
  buffer.writeUInt16LE(1, 20);  // audio format (PCM)
  buffer.writeUInt16LE(channels, 22);
  buffer.writeUInt32LE(sampleRate, 24);
  buffer.writeUInt32LE(byteRate, 28);
  buffer.writeUInt16LE(blockAlign, 32);
  buffer.writeUInt16LE(bitsPerSample, 34);

  // data chunk
  buffer.write('data', 36);
  buffer.writeUInt32LE(dataSize, 40);

  // Write samples
  for (let i = 0; i < numSamples; i++) {
    const sample = Math.max(-1, Math.min(1, samples[i]));
    const intSample = sample < 0 ? sample * 0x8000 : sample * 0x7FFF;
    buffer.writeInt16LE(intSample, 44 + i * 2);
  }

  fs.writeFileSync(filePath, buffer);
  console.log(`  ✓ Written: ${path.basename(filePath)} (${(numSamples / sampleRate / 60).toFixed(1)} min)`);
}

// ─── Audio Synthesis Helpers ────────────────────────────────────────────────

function sineWave(freq, duration, sampleRate) {
  const numSamples = Math.floor(duration * sampleRate);
  const samples = new Float32Array(numSamples);
  for (let i = 0; i < numSamples; i++) {
    samples[i] = Math.sin(2 * Math.PI * freq * (i / sampleRate));
  }
  return samples;
}

function addSamples(base, overlay, gain) {
  const len = Math.min(base.length, overlay.length);
  const result = new Float32Array(base.length);
  for (let i = 0; i < base.length; i++) {
    result[i] = base[i] + (i < len ? overlay[i] * gain : 0);
  }
  return result;
}

function applyEnvelope(samples, attack, sustain, release, duration, sampleRate) {
  const result = new Float32Array(samples.length);
  const attackSamples = Math.floor(attack * sampleRate);
  const releaseSamples = Math.floor(release * sampleRate);
  const totalSamples = samples.length;

  for (let i = 0; i < totalSamples; i++) {
    let envelope;
    if (i < attackSamples) {
      envelope = i / attackSamples;
    } else if (i < totalSamples - releaseSamples) {
      envelope = sustain;
    } else {
      envelope = sustain * (1 - (i - (totalSamples - releaseSamples)) / releaseSamples);
    }
    result[i] = samples[i] * envelope;
  }
  return result;
}

function addNoise(samples, noiseLevel) {
  const result = new Float32Array(samples.length);
  for (let i = 0; i < samples.length; i++) {
    result[i] = samples[i] + (Math.random() * 2 - 1) * noiseLevel;
  }
  return result;
}

function lowPassFilter(samples, cutoff, sampleRate) {
  const result = new Float32Array(samples.length);
  const rc = 1.0 / (2 * Math.PI * cutoff);
  const dt = 1.0 / sampleRate;
  const alpha = dt / (rc + dt);
  result[0] = samples[0];
  for (let i = 1; i < samples.length; i++) {
    result[i] = result[i - 1] + alpha * (samples[i] - result[i - 1]);
  }
  return result;
}

// ─── Region Music Generators ────────────────────────────────────────────────

const SAMPLE_RATE = 44100;
const DURATION = 60; // 60 seconds loopable
const NUM_SAMPLES = SAMPLE_RATE * DURATION;

function generateChennai() {
  // Urban coastal city: gentle tanpura drone + subtle city ambience + distant waves
  console.log('Generating Chennai (Urban Coastal City)...');
  let samples = new Float32Array(NUM_SAMPLES);

  // Tanpura-like drone (Sa-Pa: 130.81 Hz + 196.00 Hz)
  samples = addSamples(samples, sineWave(130.81, DURATION, SAMPLE_RATE), 0.15);
  samples = addSamples(samples, sineWave(196.00, DURATION, SAMPLE_RATE), 0.10);
  samples = addSamples(samples, sineWave(261.63, DURATION, SAMPLE_RATE), 0.06); // Ma

  // Subtle rhythmic pulse (tabla-like: 2 Hz pulse)
  for (let i = 0; i < NUM_SAMPLES; i++) {
    const t = i / SAMPLE_RATE;
    const pulse = Math.exp(-((t % 0.5) * 8)) * 0.04;
    samples[i] += pulse * Math.sin(2 * Math.PI * 200 * t);
  }

  // Distant wave-like noise
  samples = addNoise(samples, 0.015);
  samples = lowPassFilter(samples, 400, SAMPLE_RATE);

  // Gentle fade in/out for loopability
  samples = applyEnvelope(samples, 2, 1.0, 2, DURATION, SAMPLE_RATE);

  return samples;
}

function generatePichavaram() {
  // Mangrove wetlands: water sounds + bird calls + gentle wind
  console.log('Generating Pichavaram (Mangrove Wetlands)...');
  let samples = new Float32Array(NUM_SAMPLES);

  // Water ripple (filtered noise)
  for (let i = 0; i < NUM_SAMPLES; i++) {
    const t = i / SAMPLE_RATE;
    const wave = Math.sin(2 * Math.PI * 0.3 * t) * 0.5 + 0.5;
    samples[i] = (Math.random() * 2 - 1) * 0.03 * wave;
  }
  samples = lowPassFilter(samples, 600, SAMPLE_RATE);

  // Bird-like chirps (periodic high-pitched tones)
  for (let cycle = 0; cycle < 20; cycle++) {
    const startTime = 2 + cycle * 3 + Math.random() * 2;
    const chirpDuration = 0.1 + Math.random() * 0.2;
    const chirpFreq = 1800 + Math.random() * 1200;
    const chirpSamples = sineWave(chirpFreq, chirpDuration, SAMPLE_RATE);
    const chirpStart = Math.floor(startTime * SAMPLE_RATE);

    for (let i = 0; i < chirpSamples.length && chirpStart + i < NUM_SAMPLES; i++) {
      const env = Math.exp(-i / (SAMPLE_RATE * 0.05)) * 0.08;
      samples[chirpStart + i] += chirpSamples[i] * env;
    }
  }

  // Gentle wind drone
  samples = addSamples(samples, sineWave(80, DURATION, SAMPLE_RATE), 0.04);

  samples = applyEnvelope(samples, 2, 1.0, 2, DURATION, SAMPLE_RATE);
  return samples;
}

function generateThanjavur() {
  // Cauvery Delta: agricultural fields + nadaswaram-like drone + temple bells
  console.log('Generating Thanjavur (Cauvery Delta Agriculture)...');
  let samples = new Float32Array(NUM_SAMPLES);

  // Nadaswaram-like drone (warm, reedy tone)
  samples = addSamples(samples, sineWave(110, DURATION, SAMPLE_RATE), 0.12);
  samples = addSamples(samples, sineWave(165, DURATION, SAMPLE_RATE), 0.08);
  samples = addSamples(samples, sineWave(220, DURATION, SAMPLE_RATE), 0.05);

  // Harmonic overtones for reedy character
  samples = addSamples(samples, sineWave(330, DURATION, SAMPLE_RATE), 0.03);
  samples = addSamples(samples, sineWave(440, DURATION, SAMPLE_RATE), 0.02);

  // Temple bell (periodic)
  for (let bell = 0; bell < 8; bell++) {
    const bellTime = 5 + bell * 7 + Math.random() * 3;
    const bellDuration = 3;
    const bellSamples = sineWave(800, bellDuration, SAMPLE_RATE);
    const bellStart = Math.floor(bellTime * SAMPLE_RATE);

    for (let i = 0; i < bellSamples.length && bellStart + i < NUM_SAMPLES; i++) {
      const env = Math.exp(-i / (SAMPLE_RATE * 1.5)) * 0.06;
      samples[bellStart + i] += bellSamples[i] * env;
      // Add harmonic
      samples[bellStart + i] += Math.sin(2 * Math.PI * 1200 * (i / SAMPLE_RATE)) * env * 0.5;
    }
  }

  // Field ambience (insect hum)
  samples = addNoise(samples, 0.01);
  samples = lowPassFilter(samples, 800, SAMPLE_RATE);
  samples = applyEnvelope(samples, 2, 1.0, 2, DURATION, SAMPLE_RATE);

  return samples;
}

function generateChettinad() {
  // Historic mansions: sitar-like plucked strings + gentle tabla rhythm
  console.log('Generating Chettinad (Historic Mansions & Crafts)...');
  let samples = new Float32Array(NUM_SAMPLES);

  // Sitar-like drone
  samples = addSamples(samples, sineWave(146.83, DURATION, SAMPLE_RATE), 0.10); // D3
  samples = addSamples(samples, sineWave(293.66, DURATION, SAMPLE_RATE), 0.06); // D4

  // Plucked string notes (Raga-like pattern)
  const notes = [146.83, 164.81, 174.61, 196.00, 220.00, 246.94, 261.63, 293.66];
  for (let noteIdx = 0; noteIdx < 30; noteIdx++) {
    const noteTime = 1 + noteIdx * 2 + Math.random() * 1;
    const noteDuration = 1.5;
    const freq = notes[Math.floor(Math.random() * notes.length)];
    const noteSamples = sineWave(freq, noteDuration, SAMPLE_RATE);
    const noteStart = Math.floor(noteTime * SAMPLE_RATE);

    for (let i = 0; i < noteSamples.length && noteStart + i < NUM_SAMPLES; i++) {
      const env = Math.exp(-i / (SAMPLE_RATE * 0.8)) * 0.07;
      samples[noteStart + i] += noteSamples[i] * env;
      // Sitar-like harmonic
      samples[noteStart + i] += Math.sin(2 * Math.PI * freq * 2 * (i / SAMPLE_RATE)) * env * 0.3;
    }
  }

  // Gentle tabla rhythm
  for (let i = 0; i < NUM_SAMPLES; i++) {
    const t = i / SAMPLE_RATE;
    const beat = Math.exp(-((t % 1.0) * 6)) * 0.03;
    samples[i] += beat * Math.sin(2 * Math.PI * 150 * t);
  }

  samples = applyEnvelope(samples, 2, 1.0, 2, DURATION, SAMPLE_RATE);
  return samples;
}

function generateMamallapuram() {
  // Shore temple & ocean: ocean waves + conch shell + wind
  console.log('Generating Mamallapuram (Shore Temple & Ocean)...');
  let samples = new Float32Array(NUM_SAMPLES);

  // Ocean wave simulation (slow amplitude modulation of noise)
  for (let i = 0; i < NUM_SAMPLES; i++) {
    const t = i / SAMPLE_RATE;
    const wave1 = Math.sin(2 * Math.PI * 0.1 * t) * 0.5 + 0.5;
    const wave2 = Math.sin(2 * Math.PI * 0.07 * t + 1) * 0.3 + 0.7;
    samples[i] = (Math.random() * 2 - 1) * 0.05 * wave1 * wave2;
  }
  samples = lowPassFilter(samples, 500, SAMPLE_RATE);

  // Conch shell (periodic low-frequency blast)
  for (let conch = 0; conch < 4; conch++) {
    const conchTime = 10 + conch * 14;
    const conchDuration = 4;
    const conchStart = Math.floor(conchTime * SAMPLE_RATE);

    for (let i = 0; i < conchDuration * SAMPLE_RATE && conchStart + i < NUM_SAMPLES; i++) {
      const t = i / SAMPLE_RATE;
      const env = Math.exp(-t / 2) * 0.12;
      const freq = 100 + t * 30; // Rising pitch
      samples[conchStart + i] += Math.sin(2 * Math.PI * freq * t) * env;
      samples[conchStart + i] += (Math.random() * 2 - 1) * env * 0.3;
    }
  }

  // Wind drone
  samples = addSamples(samples, sineWave(60, DURATION, SAMPLE_RATE), 0.05);

  samples = applyEnvelope(samples, 2, 1.0, 2, DURATION, SAMPLE_RATE);
  return samples;
}

function generateNilgiris() {
  // Highland tea sanctuary: bansuri flute + forest ambience + birds
  console.log('Generating Nilgiris (Highland Tea Sanctuary)...');
  let samples = new Float32Array(NUM_SAMPLES);

  // Forest drone (low wind)
  samples = addSamples(samples, sineWave(55, DURATION, SAMPLE_RATE), 0.06);

  // Bansuri flute melody (pentatonic scale)
  const scale = [293.66, 329.63, 369.99, 440.00, 493.88, 587.33]; // D4-A5 pentatonic
  const melody = [0, 2, 4, 3, 1, 0, 2, 4, 5, 4, 3, 1, 0, 2, 4, 3, 1, 0, 4, 2, 0, 3, 1, 0];
  let noteIdx = 0;
  for (let t = 0; t < DURATION; t += 2.5) {
    const freq = scale[melody[noteIdx % melody.length]];
    const noteDuration = 2.0;
    const noteSamples = sineWave(freq, noteDuration, SAMPLE_RATE);
    const noteStart = Math.floor(t * SAMPLE_RATE);

    for (let i = 0; i < noteSamples.length && noteStart + i < NUM_SAMPLES; i++) {
      const env = Math.exp(-i / (SAMPLE_RATE * 1.2)) * 0.10;
      // Flute-like vibrato
      const vibrato = 1 + 0.005 * Math.sin(2 * Math.PI * 5 * (i / SAMPLE_RATE));
      samples[noteStart + i] += noteSamples[i] * env * vibrato;
      // Flute harmonic
      samples[noteStart + i] += Math.sin(2 * Math.PI * freq * 2 * (i / SAMPLE_RATE)) * env * 0.15;
    }
    noteIdx++;
  }

  // Bird chirps
  for (let cycle = 0; cycle < 15; cycle++) {
    const chirpTime = 1 + cycle * 4 + Math.random() * 3;
    const chirpDuration = 0.15;
    const chirpFreq = 2000 + Math.random() * 1500;
    const chirpSamples = sineWave(chirpFreq, chirpDuration, SAMPLE_RATE);
    const chirpStart = Math.floor(chirpTime * SAMPLE_RATE);

    for (let i = 0; i < chirpSamples.length && chirpStart + i < NUM_SAMPLES; i++) {
      const env = Math.exp(-i / (SAMPLE_RATE * 0.04)) * 0.05;
      samples[chirpStart + i] += chirpSamples[i] * env;
    }
  }

  // Forest noise
  samples = addNoise(samples, 0.008);
  samples = lowPassFilter(samples, 700, SAMPLE_RATE);
  samples = applyEnvelope(samples, 2, 1.0, 2, DURATION, SAMPLE_RATE);

  return samples;
}

function generateAncientTemple() {
  // Dravidian sacred ruins: temple bells + chanting drone + swara tones
  console.log('Generating Ancient Temple (Dravidian Sacred Ruins)...');
  let samples = new Float32Array(NUM_SAMPLES);

  // Sacred drone (Sa-Re-Ga-Ma-Pa-Dha-Ni tanpura)
  const swaras = [130.81, 146.83, 164.81, 174.61, 196.00, 220.00, 246.94];
  swaras.forEach((freq, idx) => {
    samples = addSamples(samples, sineWave(freq, DURATION, SAMPLE_RATE), 0.04 / (idx + 1));
  });

  // Temple bell (regular intervals)
  for (let bell = 0; bell < 12; bell++) {
    const bellTime = 3 + bell * 5;
    const bellDuration = 4;
    const bellStart = Math.floor(bellTime * SAMPLE_RATE);

    for (let i = 0; i < bellDuration * SAMPLE_RATE && bellStart + i < NUM_SAMPLES; i++) {
      const env = Math.exp(-i / (SAMPLE_RATE * 2)) * 0.08;
      samples[bellStart + i] += Math.sin(2 * Math.PI * 600 * (i / SAMPLE_RATE)) * env;
      samples[bellStart + i] += Math.sin(2 * Math.PI * 900 * (i / SAMPLE_RATE)) * env * 0.5;
      samples[bellStart + i] += Math.sin(2 * Math.PI * 1200 * (i / SAMPLE_RATE)) * env * 0.3;
    }
  }

  // Chanting-like pulse (low frequency modulation)
  for (let i = 0; i < NUM_SAMPLES; i++) {
    const t = i / SAMPLE_RATE;
    const chant = Math.sin(2 * Math.PI * 0.25 * t) * 0.5 + 0.5;
    samples[i] += Math.sin(2 * Math.PI * 100 * t) * chant * 0.03;
  }

  // Incense smoke ambience (very subtle noise)
  samples = addNoise(samples, 0.005);
  samples = lowPassFilter(samples, 600, SAMPLE_RATE);
  samples = applyEnvelope(samples, 2, 1.0, 2, DURATION, SAMPLE_RATE);

  return samples;
}

// ─── Main ───────────────────────────────────────────────────────────────────

const regions = [
  { id: 'chennai', name: 'Chennai - Urban Coastal City', generator: generateChennai },
  { id: 'pichavaram', name: 'Pichavaram - Mangrove Wetlands', generator: generatePichavaram },
  { id: 'thanjavur', name: 'Thanjavur - Cauvery Delta', generator: generateThanjavur },
  { id: 'chettinad', name: 'Chettinad - Historic Mansions', generator: generateChettinad },
  { id: 'mamallapuram', name: 'Mamallapuram - Shore Temple', generator: generateMamallapuram },
  { id: 'nilgiris', name: 'Nilgiris - Highland Tea Sanctuary', generator: generateNilgiris },
  { id: 'ancient_temple', name: 'Ancient Temple - Sacred Ruins', generator: generateAncientTemple },
];

function main() {
  console.log('═══════════════════════════════════════════════════════════');
  console.log('THE WHISPERING WILDS — Ambient Music Generator');
  console.log('Generating royalty-free background music for 7 Tamil Nadu biomes');
  console.log('═══════════════════════════════════════════════════════════\n');

  // Generated regional themes are staging/reference material only; they are not wired to
  // runtime playback, so they deliberately stay outside Unity's Resources/ folder to avoid
  // shipping ~35 MB of unreferenced WAV data in the player.
  const outputDir = path.join(__dirname, '..', 'assets', 'audio', 'music', 'region');

  // Create output directory
  if (!fs.existsSync(outputDir)) {
    fs.mkdirSync(outputDir, { recursive: true });
    console.log(`Created directory: ${outputDir}\n`);
  }

  let totalSize = 0;
  const startTime = Date.now();

  for (const region of regions) {
    console.log(`\n🎵 ${region.name}`);
    const samples = region.generator();

    const filename = `bgm_${region.id}.wav`;
    const filePath = path.join(outputDir, filename);
    writeWavFile(filePath, samples, SAMPLE_RATE);

    const fileSize = fs.statSync(filePath).size;
    totalSize += fileSize;
  }

  const elapsed = ((Date.now() - startTime) / 1000).toFixed(1);
  console.log(`\n═══════════════════════════════════════════════════════════`);
  console.log(`✓ Generated ${regions.length} ambient music tracks`);
  console.log(`  Total size: ${(totalSize / 1024 / 1024).toFixed(1)} MB`);
  console.log(`  Time: ${elapsed}s`);
  console.log(`  Output: ${outputDir}`);
  console.log('═══════════════════════════════════════════════════════════\n');
}

main();
