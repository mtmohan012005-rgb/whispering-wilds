const fs = require('fs');
const path = require('path');

/**
 * Verify the Runtime Monitoring system structure and integration.
 * This script validates that all monitoring components are present,
 * properly structured, and integrated with existing systems.
 */

const root = path.resolve(__dirname, '..');
const scriptsDir = path.join(root, 'unity', 'Assets', '_Project', 'Scripts', 'Monitoring');

const requiredFiles = [
    'RuntimeMonitor.cs',
    'PerformanceDetector.cs',
    'IncidentJournal.cs',
    'RemediationEngine.cs',
    'RuntimeMonitorInstaller.cs'
];

const requiredNamespaces = ['WhisperingWilds.Monitoring'];
const requiredClasses = [
    'RuntimeMonitor',
    'PerformanceDetector',
    'IncidentJournal',
    'RemediationEngine',
    'RuntimeMonitorInstaller'
];

const requiredEnums = [
    'DetectionResult',
    'IncidentStatus',
    'ActionType',
    'VerificationVerdict'
];

const requiredStructs = [
    'MonitoringEvent',
    'DetectionOutcome',
    'IncidentRecord',
    'ActionSnapshot'
];

// Integration points that must reference existing systems
const integrationPoints = {
    'RemediationEngine.cs': [
        'GraphicsPerformanceManager',
        'MemoryManager',
        'GameManager'
    ],
    'RuntimeMonitor.cs': [
        'GameManager'
    ],
    'PerformanceDetector.cs': [
        'GameManager'
    ]
};

let pass = 0;
let fail = 0;
let warnings = 0;
const results = [];

function log(result, file, detail) {
    const status = result === 'PASS' ? '✓' : result === 'FAIL' ? '✗' : '⚠';
    results.push({ status, file, detail });
    if (result === 'PASS') pass++;
    else if (result === 'FAIL') fail++;
    else warnings++;
}

console.log('=================================================================');
console.log('🔍 Runtime Monitoring System Verification');
console.log('=================================================================\n');

// 1. File existence
console.log('1. File Existence');
console.log('-------------------');
for (const file of requiredFiles) {
    const filePath = path.join(scriptsDir, file);
    if (fs.existsSync(filePath)) {
        log('PASS', file, 'File exists');
        console.log(`  ✓ ${file}`);
    } else {
        log('FAIL', file, 'File missing');
        console.log(`  ✗ ${file} (MISSING)`);
    }
}
console.log('');

// 2. Namespace verification
console.log('2. Namespace Verification');
console.log('--------------------------');
for (const file of requiredFiles) {
    const filePath = path.join(scriptsDir, file);
    if (!fs.existsSync(filePath)) continue;

    const content = fs.readFileSync(filePath, 'utf8');
    if (content.includes('namespace WhisperingWilds.Monitoring')) {
        log('PASS', file, 'Correct namespace');
        console.log(`  ✓ ${file}: WhisperingWilds.Monitoring`);
    } else {
        log('FAIL', file, 'Missing or incorrect namespace');
        console.log(`  ✗ ${file}: namespace missing`);
    }
}
console.log('');

// 3. Class definitions
console.log('3. Class Definitions');
console.log('---------------------');
for (const className of requiredClasses) {
    let found = false;
    for (const file of requiredFiles) {
        const filePath = path.join(scriptsDir, file);
        if (!fs.existsSync(filePath)) continue;

        const content = fs.readFileSync(filePath, 'utf8');
        if (content.includes(`class ${className}`) || content.includes(`sealed class ${className}`)) {
            found = true;
            log('PASS', file, `${className} defined`);
            console.log(`  ✓ ${className} in ${file}`);
            break;
        }
    }
    if (!found) {
        log('FAIL', 'N/A', `${className} not found`);
        console.log(`  ✗ ${className} (NOT FOUND)`);
    }
}
console.log('');

// 4. Enum definitions
console.log('4. Enum Definitions');
console.log('--------------------');
for (const enumName of requiredEnums) {
    let found = false;
    for (const file of requiredFiles) {
        const filePath = path.join(scriptsDir, file);
        if (!fs.existsSync(filePath)) continue;

        const content = fs.readFileSync(filePath, 'utf8');
        if (content.includes(`enum ${enumName}`)) {
            found = true;
            log('PASS', file, `${enumName} defined`);
            console.log(`  ✓ ${enumName} in ${file}`);
            break;
        }
    }
    if (!found) {
        log('FAIL', 'N/A', `${enumName} not found`);
        console.log(`  ✗ ${enumName} (NOT FOUND)`);
    }
}
console.log('');

// 5. Integration points
console.log('5. Integration Points');
console.log('----------------------');
for (const [file, integrations] of Object.entries(integrationPoints)) {
    const filePath = path.join(scriptsDir, file);
    if (!fs.existsSync(filePath)) continue;

    const content = fs.readFileSync(filePath, 'utf8');
    for (const integration of integrations) {
        if (content.includes(integration)) {
            log('PASS', file, `References ${integration}`);
            console.log(`  ✓ ${file} → ${integration}`);
        } else {
            log('WARN', file, `Missing reference to ${integration}`);
            console.log(`  ⚠ ${file} → ${integration} (not referenced)`);
        }
    }
}
console.log('');

// 6. Safety patterns
console.log('6. Safety Patterns');
console.log('-------------------');
const safetyPatterns = {
    'RemediationEngine.cs': [
        { pattern: 'observationOnlyMode', desc: 'Observation-only mode' },
        { pattern: '_allowedActions', desc: 'Action allowlist' },
        { pattern: 'PassPolicyGate', desc: 'Policy gate' },
        { pattern: 'TryRollback', desc: 'Rollback mechanism' },
        { pattern: 'qualityFloor', desc: 'Quality floor guard' },
        { pattern: 'maxActionsPerSession', desc: 'Action budget limit' },
        { pattern: 'maxFailedAttempts', desc: 'Circuit breaker' }
    ],
    'RuntimeMonitor.cs': [
        { pattern: 'ConcurrentQueue', desc: 'Thread-safe queue' },
        { pattern: 'QueueLimit', desc: 'Bounded queue limit' },
        { pattern: 'MaxMessageLength', desc: 'Message length bound' },
        { pattern: 'logMessageReceivedThreaded', desc: 'Thread-safe log callback' },
        { pattern: 'Dispose', desc: 'ProfilerRecorder disposal' }
    ],
    'IncidentJournal.cs': [
        { pattern: 'maxRecordsInMemory', desc: 'Memory bound' },
        { pattern: 'persistToDisk', desc: 'Disk persistence' },
        { pattern: 'HasTerminalResult', desc: 'Terminal result check' }
    ]
};

for (const [file, patterns] of Object.entries(safetyPatterns)) {
    const filePath = path.join(scriptsDir, file);
    if (!fs.existsSync(filePath)) continue;

    const content = fs.readFileSync(filePath, 'utf8');
    for (const { pattern, desc } of patterns) {
        if (content.includes(pattern)) {
            log('PASS', file, desc);
            console.log(`  ✓ ${file}: ${desc}`);
        } else {
            log('FAIL', file, `Missing: ${desc}`);
            console.log(`  ✗ ${file}: ${desc} (MISSING)`);
        }
    }
}
console.log('');

// 7. Bootstrap installer
console.log('7. Bootstrap Installer');
console.log('-----------------------');
const installerPath = path.join(scriptsDir, 'RuntimeMonitorInstaller.cs');
if (fs.existsSync(installerPath)) {
    const content = fs.readFileSync(installerPath, 'utf8');
    
    const bootstrapChecks = [
        { pattern: 'RuntimeInitializeOnLoadMethod', desc: 'Auto-bootstrap attribute' },
        { pattern: 'AfterSceneLoad', desc: 'After scene load timing' },
        { pattern: 'DontDestroyOnLoad', desc: 'Persistence across scenes' },
        { pattern: 'IsInstalled', desc: 'Installation check method' },
        { pattern: 'GetStatusSummary', desc: 'Status summary method' }
    ];

    for (const { pattern, desc } of bootstrapChecks) {
        if (content.includes(pattern)) {
            log('PASS', 'RuntimeMonitorInstaller.cs', desc);
            console.log(`  ✓ ${desc}`);
        } else {
            log('FAIL', 'RuntimeMonitorInstaller.cs', `Missing: ${desc}`);
            console.log(`  ✗ ${desc} (MISSING)`);
        }
    }
}
console.log('');

// 8. Existing system compatibility
console.log('8. Existing System Compatibility');
console.log('---------------------------------');
const existingSystems = [
    { file: 'Quality/GraphicsPerformanceManager.cs', desc: 'GraphicsPerformanceManager' },
    { file: 'Quality/MemoryManager.cs', desc: 'MemoryManager' },
    { file: 'Quality/QualityPresetManager.cs', desc: 'QualityPresetManager' },
    { file: 'Core/GameManager.cs', desc: 'GameManager' }
];

for (const { file, desc } of existingSystems) {
    const filePath = path.join(root, 'unity', 'Assets', '_Project', 'Scripts', file);
    if (fs.existsSync(filePath)) {
        log('PASS', file, `${desc} exists`);
        console.log(`  ✓ ${desc}`);
    } else {
        log('WARN', file, `${desc} not found`);
        console.log(`  ⚠ ${desc} (NOT FOUND)`);
    }
}
console.log('');

// Summary
console.log('=================================================================');
console.log('📊 Verification Summary');
console.log('=================================================================');
console.log(`  ✓ PASS:     ${pass}`);
console.log(`  ✗ FAIL:     ${fail}`);
console.log(`  ⚠ WARNINGS: ${warnings}`);
console.log(`  TOTAL:      ${pass + fail + warnings}`);
console.log('');

if (fail === 0) {
    console.log('✅ All critical checks passed. Monitoring system structure is valid.');
} else {
    console.log(`❌ ${fail} critical check(s) failed. Review the issues above.`);
}

if (warnings > 0) {
    console.log(`⚠️  ${warnings} warning(s). Review optional checks.`);
}

console.log('');
console.log('Next steps:');
console.log('  1. Build the Unity project to verify C# compilation');
console.log('  2. Run in Editor to test bootstrap and component wiring');
console.log('  3. Enable shadow mode first for safe observation-only testing');
console.log('  4. Calibrate detection thresholds against standalone benchmarks');
console.log('  5. Test remediation with observationOnlyMode = false in a controlled scene');
console.log('');

process.exit(fail > 0 ? 1 : 0);
