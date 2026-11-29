#!/usr/bin/env node
/**
 * Static Unity project validation (Node core modules only).
 *
 * Checks project version, packages, approved build scenes, .meta/GUID integrity,
 * missing scripts, broken references, localization parity, prefab catalog paths
 * and build configuration. This script does NOT compile, enter PlayMode, bake
 * NavMesh data, or claim that a player build succeeded.
 */

'use strict';

const fs = require('fs');
const path = require('path');

const ROOT = path.resolve(__dirname, '..');
const UNITY_ROOT = path.join(ROOT, 'unity');
const REPORT_PATH = path.join(ROOT, 'reports', 'unity-static-validation.json');
const EXPECTED_UNITY_VERSION = '6000.6.3f1';
const SCENES_DIR = path.join(UNITY_ROOT, 'Assets/_Project/Scenes');
const PREFABS_DIR = path.join(UNITY_ROOT, 'Assets/_Project/Prefabs/Characters');
const SCRIPTS_DIR = path.join(UNITY_ROOT, 'Assets/_Project/Scripts');
const MAX_TEXT_BYTES = 16 * 1024 * 1024;
const MAX_SAMPLES = 10;

const APPROVED_SCENES = [
  ['Assets/_Project/Scenes/00_Boot.unity', 'a4a1f1bda6aac534d8f6459b2ebe6e53'],
  ['Assets/_Project/Scenes/01_StateMap_TamilNadu.unity', 'dc6da9f888764174e80b87a8b0cc2bb5'],
  ['Assets/_Project/Scenes/02_Chennai_GeorgeTown.unity', '34097da7f6ac607499f539db7608b594'],
  ['Assets/_Project/Scenes/03_Pichavaram_Wetlands.unity', '575e70e1d665aff4dbae7dd238e9d603'],
  ['Assets/_Project/Scenes/04_Thanjavur_Delta.unity', '9886823c6ae9d514fa92229077b8af45'],
  ['Assets/_Project/Scenes/05_Chettinad_Mansion.unity', '1354cbd6218b7e344a3c6a5c6b0d4329'],
  ['Assets/_Project/Scenes/06_Mamallapuram_Shore.unity', '1e46caa6b3078b442959da84c6bc2d21'],
  ['Assets/_Project/Scenes/07_Nilgiris_Sanctuary.unity', '3864dcb4680f97c47864fd736209ea8a'],
  ['Assets/_Project/Scenes/08_Ancient_Temple_Ruins.unity', 'af7553a3c9a45fd4fa0d5108ea1fb1f4'],
  ['Assets/_Project/Scenes/09_Madurai_Meenakshi.unity', 'af7553a3c9a45fd4fa0d5108ea1fb1f9'],
  ['Assets/_Project/Scenes/10_Kanyakumari_Cape.unity', 'af7553a3c9a45fd4fa0d5108ea1fb1fa'],
  ['Assets/_Project/Scenes/11_Agasthyamalai_Wilds.unity', 'af7553a3c9a45fd4fa0d5108ea1fb1fb'],
].map(([assetPath, guid]) => ({ assetPath, guid }));

// Unity built-in/package component GUIDs that intentionally have no .meta file
// in the project (UI, EventSystems, TextMeshPro, timeline, built-in shaders).
const BUILTIN_GUIDS = new Set([
  '0000000000000000e000000000000000',
  '0000000000000000f000000000000000',
  '01614664b831546d2ae94a42149d80ac',
  '6e4ae4064600d784cac1e41a9e6f2e59',
  '73c176f402d2c2f4d929aa5da7585d17',
  'c4edd00ff2db5b24391a4fcb1762e459',
  'ca9f5fa95ffab41fb9a615ab714db018',
  '0cd44c1031e13a943bb63640046fad76',
  '172515602e62fb746b5d573b38a5fe58',
  '23c1ce4fb46143f46bc5cb5224c934f6',
  '30649d3a9faa99c48a7b1166b86bf2a0',
  '306cc8c2b49d7114eaa3623786fc2126',
  '441482e8936e35048a1dffac814e3ef8',
  '4e29b1a8efbd4b44bb3f3716e73f07ff',
  '59f8146938fff824cb5fd77236b75775',
  '5f7201a12d95ffc409449d95f23cf332',
  '76c392e42b5098c458856cdf6ecaaaa1',
  '7a68c43fe1f2a47cfa234b5eeaa98012',
  '9085046f02f69544eb97fd06b6048fe2',
  'd199490a83bb2b844b9695cbf13b01ef',
  'dc42784cf147c0c48a680349fa168899',
  'e19747de3f5aca642ab2be37e372fb86',
  'fe87c0e1cc204ed48ad3b37840f39efc',
]);

const report = {
  tool: 'validate-unity-static',
  generatedAt: new Date().toISOString(),
  root: 'unity',
  passed: false,
  failures: [],
  warnings: [],
  checks: {},
  editorTests: {
    compilation: 'NOT_RUN',
    editMode: 'NOT_RUN',
    playMode: 'NOT_RUN',
    reason: 'No licensed Unity Editor on GitHub-hosted runners; static checks are not a build or test run.',
  },
};

function fail(check, message) {
  report.failures.push({ check, message });
}

function warn(check, message) {
  report.warnings.push({ check, message });
}

function rel(abs) {
  return path.relative(ROOT, abs).split(path.sep).join('/');
}

function isTextBuffer(buf) {
  if (buf.length > MAX_TEXT_BYTES) return false;
  if (buf.subarray(0, Math.min(buf.length, 8192)).includes(0)) return false;
  return !buf.toString('utf8').includes('\uFFFD');
}

function readText(abs) {
  try {
    if (!fs.existsSync(abs) || !fs.statSync(abs).isFile()) return null;
    const buf = fs.readFileSync(abs);
    return isTextBuffer(buf) ? buf.toString('utf8') : null;
  } catch (_err) {
    return null;
  }
}

function walk(dir, extensions, out = []) {
  if (!fs.existsSync(dir)) return out;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const abs = path.join(dir, entry.name);
    if (entry.isDirectory()) walk(abs, extensions, out);
    else if (!extensions || extensions.some((ext) => entry.name.toLowerCase().endsWith(ext))) out.push(abs);
  }
  return out;
}

function checkUnityVersion() {
  const text = readText(path.join(UNITY_ROOT, 'ProjectSettings/ProjectVersion.txt'));
  const match = text && text.match(/^m_EditorVersion:\s*(\S+)/m);
  const actual = match ? match[1] : null;
  report.checks.unityVersion = { expected: EXPECTED_UNITY_VERSION, actual };
  if (actual !== EXPECTED_UNITY_VERSION) {
    fail('unityVersion', 'ProjectVersion.txt must declare ' + EXPECTED_UNITY_VERSION + ' (found ' + (actual || 'missing') + ')');
  }
}

function checkPackages() {
  const manifestPath = path.join(UNITY_ROOT, 'Packages/manifest.json');
  const lockPath = path.join(UNITY_ROOT, 'Packages/packages-lock.json');
  const manifestText = readText(manifestPath);
  const lockText = readText(lockPath);
  let manifest = null;
  let lock = null;
  if (!manifestText) fail('packages', 'unity/Packages/manifest.json missing or not text');
  else {
    try { manifest = JSON.parse(manifestText); } catch (_err) { fail('packages', 'manifest.json is not valid JSON'); }
  }
  if (!lockText) fail('packages', 'unity/Packages/packages-lock.json missing or not text');
  else {
    try { lock = JSON.parse(lockText); } catch (_err) { fail('packages', 'packages-lock.json is not valid JSON'); }
  }
  const dependencies = (manifest && manifest.dependencies) || {};
  const locked = (lock && lock.dependencies) || {};
  report.checks.packages = {
    manifestPresent: Boolean(manifest),
    lockPresent: Boolean(lock),
    directDependencies: Object.keys(dependencies).length,
    lockedDependencies: Object.keys(locked).length,
  };
  for (const [name, version] of Object.entries(dependencies)) {
    if (typeof version === 'string' && /^\d+\.\d+\.\d+/.test(version) && !(name in locked)) {
      fail('packages', 'Locked dependency missing: ' + name);
    }
  }
}

function parseBuildScenes() {
  const text = readText(path.join(UNITY_ROOT, 'ProjectSettings/EditorBuildSettings.asset'));
  if (!text) {
    fail('buildScenes', 'EditorBuildSettings.asset missing or not text');
    return [];
  }
  const scenes = [];
  const regex = /^\s*- enabled:\s*(\d+)\s*\r?\n\s*path:\s*([^\r\n]+)\s*\r?\n\s*guid:\s*([0-9a-f]{32})/gm;
  let match;
  while ((match = regex.exec(text)) !== null) {
    scenes.push({ enabled: match[1], assetPath: match[2].trim(), guid: match[3] });
  }
  return scenes;
}

function checkBuildScenes(scenes) {
  const approved = new Map(APPROVED_SCENES.map((s) => [s.assetPath, s.guid]));
  const unexpected = scenes.filter((s) => !approved.has(s.assetPath)).map((s) => s.assetPath);
  const wrongGuid = scenes.filter((s) => approved.has(s.assetPath) && approved.get(s.assetPath) !== s.guid).map((s) => s.assetPath);
  const disabled = scenes.filter((s) => s.enabled !== '1').map((s) => s.assetPath);
  report.checks.buildScenes = {
    count: scenes.length,
    expectedCount: APPROVED_SCENES.length,
    approvedCount: scenes.filter((s) => approved.has(s.assetPath)).length,
    unexpected: unexpected.slice(0, MAX_SAMPLES),
    wrongGuid: wrongGuid.slice(0, MAX_SAMPLES),
    disabled: disabled.slice(0, MAX_SAMPLES),
  };
  if (scenes.length !== APPROVED_SCENES.length) fail('buildScenes', 'Expected exactly 12 build scenes, found ' + scenes.length);
  for (const assetPath of unexpected) fail('buildScenes', 'Unapproved build scene: ' + assetPath);
  for (const assetPath of wrongGuid) fail('buildScenes', 'Build scene GUID mismatch: ' + assetPath);
  for (const assetPath of disabled) fail('buildScenes', 'Disabled build scene: ' + assetPath);
}

function collectMetaGuids() {
  const map = new Map();
  const duplicates = [];
  const metas = walk(path.join(UNITY_ROOT, 'Assets'), ['.meta']);
  for (const metaPath of metas) {
    const text = readText(metaPath);
    const match = text && text.match(/^guid:\s*([0-9a-f]{32})\s*$/m);
    if (!match) {
      fail('sceneMeta', 'Invalid or missing guid in ' + rel(metaPath));
      continue;
    }
    if (map.has(match[1])) duplicates.push({ guid: match[1], file: rel(metaPath) });
    else map.set(match[1], metaPath);
  }
  report.checks.meta = { metaFiles: metas.length, uniqueGuids: map.size, duplicateGuids: duplicates.length };
  if (duplicates.length) fail('sceneMeta', 'Duplicate asset GUIDs: ' + duplicates.slice(0, MAX_SAMPLES).map((d) => d.guid).join(', '));
  return map;
}

function checkSceneMeta(scenes, metaGuids) {
  let metasPresent = 0;
  let guidMatches = 0;
  for (const scene of scenes) {
    const abs = path.join(UNITY_ROOT, scene.assetPath);
    const meta = abs + '.meta';
    if (!fs.existsSync(abs)) fail('sceneMeta', 'Build scene file missing: ' + scene.assetPath);
    if (!fs.existsSync(meta)) {
      fail('sceneMeta', 'Build scene .meta missing: ' + scene.assetPath + '.meta');
      continue;
    }
    metasPresent += 1;
    const text = readText(meta);
    const match = text && text.match(/^guid:\s*([0-9a-f]{32})\s*$/m);
    if (!match) fail('sceneMeta', 'Invalid scene .meta guid: ' + scene.assetPath + '.meta');
    else if (match[1] === scene.guid) guidMatches += 1;
    else fail('sceneMeta', 'Scene .meta GUID does not match EditorBuildSettings: ' + scene.assetPath);
  }
  const allScenes = walk(SCENES_DIR, ['.unity']);
  const missingSceneMetas = allScenes.filter((f) => !fs.existsSync(f + '.meta')).map(rel);
  if (missingSceneMetas.length) {
    fail('sceneMeta', 'Scenes without .meta: ' + missingSceneMetas.slice(0, MAX_SAMPLES).join(', '));
  }
  report.checks.sceneMeta = {
    buildScenes: scenes.length,
    metasPresent,
    guidMatches,
    scenesOnDisk: allScenes.length,
    missingSceneMetas: missingSceneMetas.length,
    referencedGuidsResolved: [...new Set(scenes.map((s) => s.guid))].every((g) => metaGuids.has(g)),
  };
}

function parsePrefabCatalog() {
  const text = readText(path.join(SCRIPTS_DIR, 'Characters/CharacterPrefabCatalog.cs'));
  const rootMatch = text && text.match(/const string CharacterPrefabRoot\s*=\s*"([^"]+)"/);
  const root = rootMatch ? rootMatch[1] : 'Assets/_Project/Prefabs/Characters/';
  const names = text
    ? [...text.matchAll(/const string (\w+PrefabPath)\s*=\s*CharacterPrefabRoot\s*\+\s*"([^"]+\.prefab)"/g)].map((m) => ({ name: m[1], file: root + m[2] }))
    : [];
  return { root, entries: names };
}

function checkPrefabReferences(catalog) {
  if (!catalog.entries.length) fail('prefabReferences', 'No prefab paths found in CharacterPrefabCatalog.cs');
  const broken = catalog.entries.filter((entry) => !fs.existsSync(path.join(UNITY_ROOT, entry.file)));
  const missingMeta = catalog.entries.filter((entry) => fs.existsSync(path.join(UNITY_ROOT, entry.file)) && !fs.existsSync(path.join(UNITY_ROOT, entry.file) + '.meta'));
  report.checks.prefabReferences = {
    catalogRoot: catalog.root,
    catalogPaths: catalog.entries.length,
    resolved: catalog.entries.length - broken.length,
    broken: broken.slice(0, MAX_SAMPLES).map((e) => e.file),
    missingMeta: missingMeta.slice(0, MAX_SAMPLES).map((e) => e.file),
  };
  for (const entry of broken) fail('prefabReferences', 'Catalog prefab missing: ' + entry.file);
  for (const entry of missingMeta) fail('prefabReferences', 'Catalog prefab .meta missing: ' + entry.file + '.meta');
  return catalog.entries.map((entry) => path.join(UNITY_ROOT, entry.file));
}

function checkReferences(scenes, prefabFiles, metaGuids) {
  const files = scenes.map((s) => path.join(UNITY_ROOT, s.assetPath)).concat(prefabFiles);
  const missingScripts = [];
  const unresolvedGuids = new Set();
  let scriptRefs = 0;
  let guidRefs = 0;
  for (const file of files) {
    const text = readText(file);
    if (!text) {
      fail('references', 'Skipped unreadable YAML: ' + rel(file));
      continue;
    }
    const zeroCount = (text.match(/m_Script:\s*\{fileID:\s*0\b/g) || []).length;
    if (zeroCount) missingScripts.push({ file: rel(file), count: zeroCount });
    for (const match of text.matchAll(/m_Script:\s*\{fileID:\s*-?\d+,\s*guid:\s*([0-9a-f]{32})/g)) {
      scriptRefs += 1;
      if (!metaGuids.has(match[1]) && !BUILTIN_GUIDS.has(match[1])) unresolvedGuids.add(match[1]);
    }
    for (const match of text.matchAll(/\bguid:\s*([0-9a-f]{32})/g)) {
      guidRefs += 1;
      if (!metaGuids.has(match[1]) && !BUILTIN_GUIDS.has(match[1])) unresolvedGuids.add(match[1]);
    }
  }
  report.checks.references = {
    yamlFilesChecked: files.length,
    scriptReferences: scriptRefs,
    guidReferences: guidRefs,
    missingScriptRefs: missingScripts.reduce((sum, item) => sum + item.count, 0),
    unresolvedGuids: unresolvedGuids.size,
    unresolvedSamples: [...unresolvedGuids].slice(0, MAX_SAMPLES),
  };
  for (const item of missingScripts) fail('missingScripts', item.file + ': ' + item.count + ' m_Script fileID:0 reference(s)');
  if (unresolvedGuids.size) {
    fail('missingDependencies', unresolvedGuids.size + ' unresolved GUID reference(s) in build scenes or catalog prefabs');
  }
}

function checkBrokenAssetPaths(scenes, prefabFiles) {
  const referenced = new Set();
  for (const scene of scenes) referenced.add(path.join(UNITY_ROOT, scene.assetPath));
  for (const file of prefabFiles) referenced.add(file);
  const broken = [...referenced].filter((file) => !fs.existsSync(file)).map(rel);
  const orphanMetas = walk(path.join(UNITY_ROOT, 'Assets'), ['.meta'])
    .filter((meta) => !fs.existsSync(meta.slice(0, -5)))
    .map(rel);
  const csFiles = walk(SCRIPTS_DIR, ['.cs']);
  const unresolvedLiterals = new Set();
  for (const file of csFiles) {
    const text = readText(file);
    if (!text) continue;
    for (const match of text.matchAll(/"(Assets\/[A-Za-z0-9_\-./ ]+\.(?:prefab|unity|asset|wav|mp3|png|jpg|json|cs|mat|controller|anim))"/g)) {
      if (!fs.existsSync(path.join(UNITY_ROOT, match[1]))) unresolvedLiterals.add(match[1]);
    }
  }
  report.checks.brokenAssetPaths = {
    criticalPathsChecked: referenced.size,
    brokenCriticalPaths: broken.length,
    orphanMetaFiles: orphanMetas.length,
    unresolvedCodeLiterals: unresolvedLiterals.size,
    codeLiteralSamples: [...unresolvedLiterals].slice(0, MAX_SAMPLES),
  };
  for (const file of broken) fail('brokenAssetPaths', 'Missing referenced asset: ' + file);
  if (orphanMetas.length) warn('brokenAssetPaths', orphanMetas.length + ' orphan .meta file(s)');
  if (unresolvedLiterals.size) warn('brokenAssetPaths', unresolvedLiterals.size + ' unresolved asset literal(s) in C# (may be fallbacks/dynamic paths)');
}

function parseLocalizationEntries(text) {
  const entries = [];
  let cursor = 0;
  while (true) {
    const start = text.indexOf('new LocalizationEntry(', cursor);
    if (start === -1) break;
    let i = start + 'new LocalizationEntry'.length;
    let depth = 0;
    let inString = false;
    let escaped = false;
    const args = [];
    let current = '';
    for (; i < text.length; i += 1) {
      const ch = text[i];
      if (inString) {
        if (escaped) { current += ch; escaped = false; continue; }
        if (ch === '\\') { escaped = true; continue; }
        if (ch === '"') { inString = false; args.push(current); current = ''; continue; }
        current += ch;
        continue;
      }
      if (ch === '"') { inString = true; continue; }
      if (ch === '(') { depth += 1; continue; }
      if (ch === ')') {
        depth -= 1;
        if (depth === 0) { i += 1; break; }
        continue;
      }
      current += ch;
    }
    if (args.length === 3) entries.push({ key: args[0], english: args[1], tamil: args[2] });
    cursor = i;
  }
  return entries;
}

function checkLocalization() {
  const dbPath = path.join(SCRIPTS_DIR, 'Localization/LocalizationManager.cs');
  const text = readText(dbPath);
  if (!text) {
    fail('localization', 'LocalizationManager.cs missing or unreadable');
    return;
  }
  const entries = parseLocalizationEntries(text);
  const keys = new Set();
  const duplicates = new Set();
  let missingEnglish = 0;
  let missingTamil = 0;
  for (const entry of entries) {
    if (keys.has(entry.key)) duplicates.add(entry.key);
    keys.add(entry.key);
    if (!entry.english.trim()) missingEnglish += 1;
    if (!entry.tamil.trim()) missingTamil += 1;
  }
  const referenced = new Set();
  for (const file of walk(SCRIPTS_DIR, ['.cs'])) {
    const source = readText(file);
    if (!source) continue;
    for (const match of source.matchAll(/\bGet\(\s*"([A-Za-z0-9_.\-]+)"/g)) referenced.add(match[1]);
  }
  const undefinedKeys = [...referenced].filter((key) => !keys.has(key));
  report.checks.localization = {
    definedKeys: keys.size,
    referencedKeys: referenced.size,
    duplicateKeys: duplicates.size,
    missingEnglish,
    missingTamil,
    undefinedReferences: undefinedKeys.slice(0, MAX_SAMPLES),
  };
  if (duplicates.size) fail('localization', duplicates.size + ' duplicate localization key(s)');
  if (missingEnglish) fail('localization', missingEnglish + ' localization key(s) missing English text');
  if (missingTamil) fail('localization', missingTamil + ' localization key(s) missing Tamil text');
  if (undefinedKeys.length) fail('localization', undefinedKeys.length + ' referenced localization key(s) are undefined');
}

function checkBuildConfiguration(scenes, manifest) {
  const settingsPath = path.join(UNITY_ROOT, 'ProjectSettings/GraphicsSettings.asset');
  const text = readText(settingsPath);
  const pipeline = text && text.match(/m_CustomRenderPipeline:\s*\{fileID:\s*-?\d+,\s*guid:\s*([0-9a-f]{32})/);
  const hdrp = manifest && manifest.dependencies && manifest.dependencies['com.unity.render-pipelines.high-definition'];
  report.checks.buildConfiguration = {
    graphicsSettingsPresent: Boolean(text),
    renderPipelineGuid: pipeline ? pipeline[1] : null,
    hdrpPackageVersion: hdrp || null,
    editorBuildSettingsScenes: scenes.length,
  };
  if (!text) fail('buildConfiguration', 'ProjectSettings/GraphicsSettings.asset missing or unreadable');
  if (!pipeline) fail('buildConfiguration', 'GraphicsSettings.m_CustomRenderPipeline not found');
  if (!hdrp) fail('buildConfiguration', 'HDRP package missing from Packages/manifest.json');
}

function main() {
  checkUnityVersion();
  checkPackages();
  const scenes = parseBuildScenes();
  checkBuildScenes(scenes);
  const metaGuids = collectMetaGuids();
  checkSceneMeta(scenes, metaGuids);
  const catalog = parsePrefabCatalog();
  const prefabFiles = checkPrefabReferences(catalog);
  checkReferences(scenes, prefabFiles, metaGuids);
  checkBrokenAssetPaths(scenes, prefabFiles);
  checkLocalization();
  let manifest = null;
  const manifestText = readText(path.join(UNITY_ROOT, 'Packages/manifest.json'));
  if (manifestText) {
    try { manifest = JSON.parse(manifestText); } catch (_err) { /* already reported */ }
  }
  checkBuildConfiguration(scenes, manifest);

  report.passed = report.failures.length === 0;
  fs.mkdirSync(path.dirname(REPORT_PATH), { recursive: true });
  fs.writeFileSync(REPORT_PATH, JSON.stringify(report, null, 2) + '\n', 'utf8');

  const checks = report.checks;
  process.stdout.write(
    'unity static validation: ' + (report.passed ? 'PASS' : 'FAIL') +
    ' | failures=' + report.failures.length +
    ' | warnings=' + report.warnings.length +
    ' | scenes=' + (checks.buildScenes ? checks.buildScenes.count : 0) +
    ' | prefabs=' + (checks.prefabReferences ? checks.prefabReferences.catalogPaths : 0) +
    ' | localizationKeys=' + (checks.localization ? checks.localization.definedKeys : 0) +
    ' | missingScripts=' + (checks.references ? checks.references.missingScriptRefs : 0) +
    ' | unresolvedGuids=' + (checks.references ? checks.references.unresolvedGuids : 0) +
    ' | report=reports/unity-static-validation.json\n'
  );
  process.stdout.write('editor tests: NOT_RUN (compilation, EditMode and PlayMode require a licensed Unity Editor)\n');
  for (const failure of report.failures.slice(0, MAX_SAMPLES)) {
    process.stdout.write('  FAIL ' + failure.check + ': ' + failure.message + '\n');
  }
  if (report.failures.length > MAX_SAMPLES) {
    process.stdout.write('  ... ' + (report.failures.length - MAX_SAMPLES) + ' more failures in report\n');
  }
  process.exitCode = report.passed ? 0 : 1;
}

try {
  main();
} catch (err) {
  fail('internal', err && err.message ? err.message : String(err));
  report.passed = false;
  fs.mkdirSync(path.dirname(REPORT_PATH), { recursive: true });
  fs.writeFileSync(REPORT_PATH, JSON.stringify(report, null, 2) + '\n', 'utf8');
  process.stdout.write('unity static validation: ERROR ' + report.failures[0].message + '\n');
  process.exitCode = 2;
}
