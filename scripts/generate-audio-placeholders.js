// scripts/generate-audio-placeholders.js
// Generates minimal valid WAV placeholder files for every BLOCKED entry in
// assets/audio/audio-manifest.json, updates the manifest (status/filePresent/
// provenance/sha256) and converts .ogg paths to .wav so Unity can import them.
// Run: node scripts/generate-audio-placeholders.js
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const ROOT = path.resolve(__dirname, '..');
const MANIFEST = path.join(ROOT, 'assets', 'audio', 'audio-manifest.json');

function wavHeader(sampleRate, channels, bitsPerSample) {
    const byteRate = sampleRate * channels * bitsPerSample / 8;
    const blockAlign = channels * bitsPerSample / 8;
    const buf = Buffer.alloc(44);
    buf.write('RIFF', 0);
    buf.writeUInt32LE(36, 4);          // file size - 8 (0 data)
    buf.write('WAVE', 8);
    buf.write('fmt ', 12);
    buf.writeUInt32LE(16, 16);         // subchunk size
    buf.writeUInt16LE(1, 20);          // PCM
    buf.writeUInt16LE(channels, 22);
    buf.writeUInt32LE(sampleRate, 24);
    buf.writeUInt32LE(byteRate, 28);
    buf.writeUInt16LE(blockAlign, 32);
    buf.writeUInt16LE(bitsPerSample, 34);
    buf.write('data', 36);
    buf.writeUInt32LE(0, 40);          // data size
    return buf;
}

const manifest = JSON.parse(fs.readFileSync(MANIFEST, 'utf8'));
const header = wavHeader(11025, 1, 16);
const sha = crypto.createHash('sha256').update(header).digest('hex');

let created = 0;
for (const entry of manifest.assets) {
    if (entry.status !== 'BLOCKED' && entry.filePresent) continue;

    // Convert .ogg -> .wav so the placeholder is a valid, importable Unity clip.
    let relPath = entry.path;
    if (relPath.endsWith('.ogg')) relPath = relPath.replace(/\.ogg$/, '.wav');
    const absPath = path.join(ROOT, relPath);
    fs.mkdirSync(path.dirname(absPath), { recursive: true });
    fs.writeFileSync(absPath, header);

    entry.path = relPath;
    entry.status = 'PLACEHOLDER';
    entry.filePresent = true;
    entry.provenanceStatus = 'DEVELOPMENT_PLACEHOLDER';
    entry.sha256 = sha;
    entry.quality = 'Silent 11025 Hz mono WAV placeholder (pending real audio acquisition)';
    entry.blockerReason = undefined;
    created++;
}

manifest.lastAudited = new Date().toISOString().slice(0, 10);
fs.writeFileSync(MANIFEST, JSON.stringify(manifest, null, 2) + '\n');
console.log(`Created ${created} placeholder WAV files and updated manifest.`);
