#!/usr/bin/env node
/**
 * Repository secret/path scanner (Node core modules only).
 *
 * Scans tracked files, or the files of a supplied commit, for forbidden paths
 * and secret-like content. Findings contain file, line and pattern name only;
 * matched content is never printed or stored.
 */

'use strict';

const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');

const ROOT = path.resolve(__dirname, '..');
const REPORT_PATH = path.join(ROOT, 'reports', 'secret-scan.json');
const MAX_SCAN_BYTES = 4 * 1024 * 1024;
const MAX_FINDINGS_IN_CONSOLE = 20;

// Literals are assembled from parts so this scanner does not match itself.
const PEM_LITERAL = '-----BEGIN ';
const AWS_PREFIX = 'AK' + 'IA';
const GH_PREFIX = 'gh' + ['p', 'o', 'u', 's', 'r'].join('') + '_';
const GH_PAT_PREFIX = 'github_' + 'pat_';
const JWT_HEAD = 'ey' + 'J';
const CREDENTIAL_KEYS = [
  'pass' + 'word',
  'passwd',
  'pwd',
  'sec' + 'ret',
  'to' + 'ken',
  'api' + '_key',
  'apikey',
  'client_' + 'secret',
  'access_' + 'key',
  'auth_' + 'token',
  'private_' + 'key',
];

const CONTENT_PATTERNS = [
  {
    name: 'content/private-key-block',
    regex: new RegExp(PEM_LITERAL + '(?:RSA |EC |DSA |OPENSSH |PGP |ENCRYPTED )?' + 'PRIVATE KEY' + '-----', 'g'),
  },
  {
    name: 'content/aws-access-key-id',
    regex: new RegExp(AWS_PREFIX + '[0-9A-Z]{16}', 'g'),
  },
  {
    name: 'content/github-token',
    regex: new RegExp(GH_PREFIX + '[A-Za-z0-9_]{36,}|' + GH_PAT_PREFIX + '[A-Za-z0-9_]{40,}', 'g'),
  },
  {
    name: 'content/jwt',
    regex: new RegExp(JWT_HEAD + '[A-Za-z0-9_-]{8,}\\.' + JWT_HEAD + '[A-Za-z0-9_-]{8,}\\.[A-Za-z0-9_-]{8,}', 'g'),
  },
  {
    name: 'content/hardcoded-credential',
    regex: new RegExp(
      '\\b(?:' + CREDENTIAL_KEYS.join('|') + ')\\b\\s*[:=]\\s*(["\'])([^"\']{12,})\\1',
      'gi'
    ),
  },
];

// Values that are documentation/test placeholders rather than live credentials.
const PLACEHOLDER_VALUE = /^(?:change[_-]?me|example|placeholder|dummy|sample|test|your[_-].*|x{3,}|todo|replace[_-]?me|foo|bar|abc{2,}|pass[_-]?word|sec[_-]?ret|to[_-]?ken|debugger)$/i;

function isSafeRef(ref) {
  return typeof ref === 'string'
    && ref.length > 0
    && !ref.startsWith('-')
    && !ref.includes('...')
    && /^[A-Za-z0-9._~^/@-]+$/.test(ref);
}

function parseArgs(argv) {
  let revision = null;
  for (let i = 0; i < argv.length; i += 1) {
    if (argv[i] === '--commit') {
      revision = argv[i + 1];
      if (!revision) throw new Error('--commit requires a commit SHA or an A..B range');
      i += 1;
    } else if (argv[i] === '--help' || argv[i] === '-h') {
      process.stdout.write('Usage: node scripts/check-secrets.js [--commit <sha|A..B>]\n');
      process.exit(0);
    } else {
      throw new Error('Unknown argument: ' + argv[i]);
    }
  }
  if (revision) {
    if (revision.includes('..')) {
      const parts = revision.split('..');
      if (parts.length !== 2 || !parts.every(isSafeRef)) {
        throw new Error('--commit range must be two commit-ish refs in the form A..B');
      }
    } else if (!isSafeRef(revision)) {
      throw new Error('--commit must be a commit-ish ref or an A..B range');
    }
  }
  return { revision };
}

function resolveRevision(revision) {
  if (!revision) return null;
  if (!revision.includes('..')) return { spec: revision, from: null, to: revision };
  const [from, to] = revision.split('..');
  return { spec: revision, from, to };
}

function listFiles(revision) {
  let args;
  if (!revision) {
    args = ['ls-files', '-z'];
  } else if (revision.from) {
    // A..B: only added/copied/modified/renamed target paths. Deleted paths are
    // deliberately excluded, so removing a forbidden file is never a finding.
    args = ['diff', '--find-renames', '--name-only', '-z', '--diff-filter=ACMR', revision.from + '..' + revision.to];
  } else {
    // Single commit: paths changed by that commit, again excluding deletions.
    args = ['diff-tree', '-r', '-m', '--root', '--find-renames', '--name-only', '-z', '--diff-filter=ACMR', revision.to];
  }
  const out = execFileSync('git', args, { cwd: ROOT, maxBuffer: 64 * 1024 * 1024 });
  const files = out.toString('utf8').split('\0').filter(Boolean).map((f) => f.replace(/\\/g, '/').replace(/^\.\//, ''));
  return [...new Set(files)];
}

function readFileBuffer(file, revision) {
  if (!revision) {
    const abs = path.join(ROOT, file);
    if (!fs.existsSync(abs) || !fs.statSync(abs).isFile()) return null;
    return fs.readFileSync(abs);
  }
  // Always read from the resulting commit, never from removed/pre-image content.
  try {
    return execFileSync('git', ['show', revision.to + ':' + file], {
      cwd: ROOT,
      maxBuffer: 64 * 1024 * 1024,
      stdio: ['ignore', 'pipe', 'ignore'],
    });
  } catch (_err) {
    return null;
  }
}

function forbiddenPathReason(file) {
  const normalized = file.replace(/\\/g, '/').replace(/^\.\//, '');
  const base = path.posix.basename(normalized);
  if (normalized === 'server/data/auth_database.json') return 'forbidden-path/auth-database';
  if (base === '.env' || (base.startsWith('.env.') && base !== '.env.example')) {
    return 'forbidden-path/env-file';
  }
  if (/\.pem$/i.test(base) || /\.key$/i.test(base) || /^id_rsa/i.test(base)) {
    return 'forbidden-path/private-key-file';
  }
  if (/^(?:Build|MemoryCaptures|Recordings)\//.test(normalized)
      || /^unity\/(?:Library|Temp|Obj|Recordings)\//.test(normalized)) {
    return 'forbidden-path/unity-generated';
  }
  if (/\.(csproj|sln|user|pidb|opendb)$/i.test(base)) {
    return 'forbidden-path/unity-generated';
  }
  return null;
}

function lineAt(text, index) {
  let line = 1;
  for (let i = 0; i < index; i += 1) {
    if (text.charCodeAt(i) === 10) line += 1;
  }
  return line;
}

function isLikelySecret(value) {
  if (PLACEHOLDER_VALUE.test(value)) return false;
  if (/^\$|^\{|^\{\{|process\.env|GetEnvironmentVariable/i.test(value)) return false;
  return /[0-9\W]/.test(value) || value.length >= 20;
}

function scanContent(file, buffer, findings) {
  if (buffer.length > MAX_SCAN_BYTES) return 'large';
  const probe = buffer.subarray(0, Math.min(buffer.length, 8192));
  if (probe.includes(0)) return 'binary';
  const text = buffer.toString('utf8');
  if (text.includes('\uFFFD')) return 'binary';

  for (const pattern of CONTENT_PATTERNS) {
    pattern.regex.lastIndex = 0;
    let match;
    while ((match = pattern.regex.exec(text)) !== null) {
      if (pattern.name === 'content/hardcoded-credential' && !isLikelySecret(match[2])) continue;
      findings.push({ file, line: lineAt(text, match.index), pattern: pattern.name });
      if (match[0].length === 0) pattern.regex.lastIndex += 1;
    }
  }
  return 'scanned';
}

function main() {
  const { revision } = parseArgs(process.argv.slice(2));
  const resolved = resolveRevision(revision);
  const files = listFiles(resolved);
  const findings = [];
  let contentScanned = 0;
  let skippedBinary = 0;
  let skippedLarge = 0;

  for (const file of files) {
    const buffer = readFileBuffer(file, resolved);
    // No buffer means the path is not present in the resulting commit (e.g. a
    // deletion or a stale rename source); skip path and content checks alike.
    if (!buffer) continue;
    const forbidden = forbiddenPathReason(file);
    if (forbidden) {
      findings.push({ file, line: 0, pattern: forbidden });
    }
    const result = scanContent(file, buffer, findings);
    if (result === 'scanned') contentScanned += 1;
    else if (result === 'binary') skippedBinary += 1;
    else skippedLarge += 1;
  }

  const report = {
    tool: 'check-secrets',
    generatedAt: new Date().toISOString(),
    mode: !resolved ? 'working-tree' : (resolved.from ? 'commit-range' : 'commit'),
    revision: resolved ? resolved.spec : null,
    targetRef: resolved ? resolved.to : null,
    trackedFiles: files.length,
    contentScanned,
    skippedBinary,
    skippedLarge,
    findingCount: findings.length,
    forbiddenPathFindings: findings.filter((f) => f.pattern.startsWith('forbidden-path/')).length,
    contentFindings: findings.filter((f) => f.pattern.startsWith('content/')).length,
    passed: findings.length === 0,
    findings,
  };

  fs.mkdirSync(path.dirname(REPORT_PATH), { recursive: true });
  fs.writeFileSync(REPORT_PATH, JSON.stringify(report, null, 2) + '\n', 'utf8');

  const summary = [
    'secret scan: ' + (report.passed ? 'PASS' : 'FAIL'),
    'files=' + report.trackedFiles,
    'scanned=' + report.contentScanned,
    'findings=' + report.findingCount,
    'paths=' + report.forbiddenPathFindings,
    'content=' + report.contentFindings,
    'report=reports/secret-scan.json',
  ].join(' | ');
  process.stdout.write(summary + '\n');
  for (const finding of findings.slice(0, MAX_FINDINGS_IN_CONSOLE)) {
    process.stdout.write('  ' + finding.file + ':' + finding.line + ' ' + finding.pattern + '\n');
  }
  if (findings.length > MAX_FINDINGS_IN_CONSOLE) {
    process.stdout.write('  ... ' + (findings.length - MAX_FINDINGS_IN_CONSOLE) + ' more in report\n');
  }
  process.exitCode = report.passed ? 0 : 1;
}

try {
  main();
} catch (err) {
  process.stdout.write('secret scan: ERROR ' + (err && err.message ? err.message : String(err)) + '\n');
  process.exitCode = 2;
}
