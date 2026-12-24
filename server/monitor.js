// ============================================================================
// THE WHISPERING WILDS - PRIMARY BACKEND HEALTH MONITOR + WHATSAPP ALERTS
// ============================================================================
//
// Standalone poller (does NOT run inside the game server). It polls the
// primary backend's /health endpoint and, after HEALTH_FAILURE_THRESHOLD
// consecutive failures, sends ONE WhatsApp alert asking the operator to turn
// on / check the Lenovo laptop backup server. A recovery alert is sent once
// when the primary comes back. While the primary stays down, reminders are
// suppressed by ALERT_COOLDOWN_MS so the phone is not spammed.
//
// Run:  node server/monitor.js            (continuous)
//       node server/monitor.js --once     (single check, then exit; for cron)
//       node server/monitor.js --dry-run  (log alerts instead of sending)
//
// Configuration (env / .env next to server.js at repo root):
//   PRIMARY_SERVER_URL       e.g. https://your-primary.example.com   (required;
//                            PRIMARY_BACKEND_URL is still accepted as an alias)
//   BACKUP_SERVER_URL        e.g. https://your-tunnel.example.com    (optional,
//                            shown in the alert; BACKUP_BACKEND_URL also accepted)
//   HEALTH_CHECK_INTERVAL_MS poll interval            (default 30000)
//   HEALTH_FAILURE_THRESHOLD consecutive failures     (default 3)
//   HEALTH_TIMEOUT_MS        per-request timeout      (default 5000)
//   ALERT_COOLDOWN_MS        reminder suppression     (default 900000 = 15 min)
//   ALERT_RECIPIENT_PHONE    WhatsApp recipient       (default 919952611856)
//   WHATSAPP_API_TOKEN       Meta WhatsApp Cloud API access token
//   WHATSAPP_PHONE_ID        Meta WhatsApp sender phone-number ID
//   WHATSAPP_TEMPLATE_NAME   optional approved template name (cold alerts often
//                            REQUIRE a template outside the 24h window)
//   TWILIO_ACCOUNT_SID / TWILIO_AUTH_TOKEN / TWILIO_WHATSAPP_FROM   (fallback)
//   MONITOR_STATE_FILE       alert-state persistence (default server/data/monitor-state.json)
//
// Provider order: Meta WhatsApp Cloud API first, Twilio fallback. With no
// provider credentials the monitor runs in dry-run mode (logs intent only).
// No secrets are ever logged.
// ============================================================================

const fs = require('fs');
const path = require('path');
const Logger = require('./logger');

// ---------------------------------------------------------------------------
// Minimal .env loader (repo has no dotenv dependency). Only fills variables
// that are not already set, so `node --env-file=.env` / shell env still wins.
// ---------------------------------------------------------------------------
function loadDotEnv() {
    const envPath = path.join(__dirname, '..', '.env');
    let content;
    try {
        content = fs.readFileSync(envPath, 'utf8');
    } catch {
        return; // .env is optional; real environment variables win.
    }
    for (const rawLine of content.split(/\r?\n/)) {
        const line = rawLine.trim();
        if (!line || line.startsWith('#')) continue;
        const eq = line.indexOf('=');
        if (eq < 0) continue;
        const key = line.slice(0, eq).trim();
        let value = line.slice(eq + 1).trim();
        if ((value.startsWith('"') && value.endsWith('"')) || (value.startsWith("'") && value.endsWith("'"))) {
            value = value.slice(1, -1);
        }
        if (key && process.env[key] === undefined) process.env[key] = value;
    }
}
loadDotEnv();

const DOWN_MESSAGE = 'Primary backend disconnected. Turn on/check your Lenovo laptop backup server.';
const RECOVERY_MESSAGE = 'Primary backend recovered. The primary server is back online; the laptop backup is no longer needed.';

function parsePositiveInt(value, fallback, min) {
    const parsed = parseInt(value, 10);
    if (!Number.isFinite(parsed)) return fallback;
    return Math.max(min, parsed);
}

function normalizePhoneDigits(raw) {
    return String(raw || '').replace(/\D/g, '');
}

const config = {
    primaryUrl: (process.env.PRIMARY_SERVER_URL || process.env.PRIMARY_BACKEND_URL || '').replace(/\/+$/, ''),
    backupUrl: (process.env.BACKUP_SERVER_URL || process.env.BACKUP_BACKEND_URL || '').replace(/\/+$/, ''),
    intervalMs: parsePositiveInt(process.env.HEALTH_CHECK_INTERVAL_MS, 30000, 1000),
    failureThreshold: parsePositiveInt(process.env.HEALTH_FAILURE_THRESHOLD, 3, 1),
    timeoutMs: parsePositiveInt(process.env.HEALTH_TIMEOUT_MS, 5000, 250),
    cooldownMs: parsePositiveInt(process.env.ALERT_COOLDOWN_MS, 15 * 60 * 1000, 0),
    recipientDigits: normalizePhoneDigits(process.env.ALERT_RECIPIENT_PHONE || '919952611856'),
    stateFile: process.env.MONITOR_STATE_FILE
        ? path.resolve(process.env.MONITOR_STATE_FILE)
        : path.join(__dirname, 'data', 'monitor-state.json'),
};

const dryRunArg = process.argv.includes('--dry-run');
const onceArg = process.argv.includes('--once');

const metaConfigured = Boolean(process.env.WHATSAPP_API_TOKEN && process.env.WHATSAPP_PHONE_ID);
const twilioConfigured = Boolean(
    process.env.TWILIO_ACCOUNT_SID && process.env.TWILIO_AUTH_TOKEN && process.env.TWILIO_WHATSAPP_FROM
);
const dryRun = dryRunArg || (!metaConfigured && !twilioConfigured);

// ---------------------------------------------------------------------------
// Persistent alert state (survives monitor restarts; file lives under
// server/data/ which is gitignored).
// ---------------------------------------------------------------------------
const state = {
    isDown: false,
    consecutiveFailures: 0,
    lastAlertAt: 0,
};

function loadState() {
    try {
        const parsed = JSON.parse(fs.readFileSync(config.stateFile, 'utf8'));
        state.isDown = Boolean(parsed.isDown);
        state.consecutiveFailures = Number.isInteger(parsed.consecutiveFailures) ? parsed.consecutiveFailures : 0;
        state.lastAlertAt = Number.isFinite(parsed.lastAlertAt) ? parsed.lastAlertAt : 0;
    } catch {
        // First run (or unreadable state): start clean.
    }
}

function saveState() {
    try {
        const dir = path.dirname(config.stateFile);
        fs.mkdirSync(dir, { recursive: true });
        const tmp = `${config.stateFile}.tmp`;
        fs.writeFileSync(tmp, JSON.stringify(state, null, 2));
        fs.renameSync(tmp, config.stateFile);
    } catch (err) {
        Logger.warn('[Monitor] Could not persist alert state', { error: err.message });
    }
}

// ---------------------------------------------------------------------------
// WhatsApp delivery: Meta Cloud API first, Twilio fallback.
// ---------------------------------------------------------------------------
async function sendViaMeta(text) {
    const token = process.env.WHATSAPP_API_TOKEN;
    const phoneId = process.env.WHATSAPP_PHONE_ID;
    const templateName = process.env.WHATSAPP_TEMPLATE_NAME || '';
    const templateLang = process.env.WHATSAPP_TEMPLATE_LANG || 'en_US';

    const payload = templateName
        ? {
            messaging_product: 'whatsapp',
            to: config.recipientDigits,
            type: 'template',
            template: {
                name: templateName,
                language: { code: templateLang },
                components: [{ type: 'body', parameters: [{ type: 'text', text }] }],
            },
        }
        : {
            messaging_product: 'whatsapp',
            to: config.recipientDigits,
            type: 'text',
            text: { body: text },
        };

    const res = await fetch(`https://graph.facebook.com/v21.0/${encodeURIComponent(phoneId)}/messages`, {
        method: 'POST',
        headers: {
            Authorization: `Bearer ${token}`,
            'Content-Type': 'application/json',
        },
        body: JSON.stringify(payload),
    });
    if (!res.ok) {
        const body = await res.text().catch(() => '');
        throw new Error(`Meta WhatsApp API HTTP ${res.status}: ${body.slice(0, 200)}`);
    }
}

async function sendViaTwilio(text) {
    const sid = process.env.TWILIO_ACCOUNT_SID;
    const authToken = process.env.TWILIO_AUTH_TOKEN;
    const from = process.env.TWILIO_WHATSAPP_FROM; // e.g. whatsapp:+14155238886
    const form = new URLSearchParams({
        From: from,
        To: `whatsapp:+${config.recipientDigits}`,
        Body: text,
    });
    const basic = Buffer.from(`${sid}:${authToken}`).toString('base64');
    const res = await fetch(`https://api.twilio.com/2010-04-01/Accounts/${encodeURIComponent(sid)}/Messages.json`, {
        method: 'POST',
        headers: {
            Authorization: `Basic ${basic}`,
            'Content-Type': 'application/x-www-form-urlencoded',
        },
        body: form.toString(),
    });
    if (!res.ok) {
        const body = await res.text().catch(() => '');
        throw new Error(`Twilio WhatsApp API HTTP ${res.status}: ${body.slice(0, 200)}`);
    }
}

async function sendWhatsAppAlert(text, kind) {
    if (!config.recipientDigits) {
        Logger.error('[Monitor] ALERT_RECIPIENT_PHONE is empty; cannot send WhatsApp alert.', { kind });
        return false;
    }
    if (dryRun) {
        Logger.warn(`[Monitor] DRY-RUN ${kind} alert (not sending): ${text}`, {
            to: config.recipientDigits,
            metaConfigured,
            twilioConfigured,
        });
        return true;
    }
    try {
        if (metaConfigured) {
            await sendViaMeta(text);
            Logger.info(`[Monitor] ${kind} alert sent via Meta WhatsApp`, { to: config.recipientDigits });
            return true;
        }
        await sendViaTwilio(text);
        Logger.info(`[Monitor] ${kind} alert sent via Twilio WhatsApp`, { to: config.recipientDigits });
        return true;
    } catch (err) {
        // Fall through to the second provider before giving up.
        if (metaConfigured && twilioConfigured) {
            try {
                await sendViaTwilio(text);
                Logger.info(`[Monitor] ${kind} alert sent via Twilio WhatsApp (Meta failed)`, { to: config.recipientDigits });
                return true;
            } catch (fallbackErr) {
                Logger.error('[Monitor] WhatsApp alert failed on both providers', { error: fallbackErr.message });
                return false;
            }
        }
        Logger.error('[Monitor] WhatsApp alert failed', { error: err.message });
        return false;
    }
}

function buildDownMessage() {
    const lines = [DOWN_MESSAGE];
    if (config.backupUrl) lines.push(`Laptop backup endpoint: ${config.backupUrl}`);
    lines.push(`Detected at ${new Date().toISOString()}.`);
    return lines.join('\n');
}

function buildRecoveryMessage() {
    return `${RECOVERY_MESSAGE}\nRecovered at ${new Date().toISOString()}.`;
}

// ---------------------------------------------------------------------------
// Health polling
// ---------------------------------------------------------------------------
async function checkPrimaryHealth() {
    const url = `${config.primaryUrl}/health`;
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), config.timeoutMs);
    try {
        const res = await fetch(url, { signal: controller.signal, headers: { Accept: 'application/json' } });
        if (!res.ok) return { healthy: false, reason: `HTTP ${res.status}` };
        const body = await res.json().catch(() => null);
        if (!body || body.status !== 'ok') return { healthy: false, reason: 'Unexpected /health payload' };
        return { healthy: true, firebase: body.firebase || null, role: body.role || null };
    } catch (err) {
        return { healthy: false, reason: err && err.name === 'AbortError' ? `Timed out after ${config.timeoutMs}ms` : (err.message || 'Network error') };
    } finally {
        clearTimeout(timer);
    }
}

async function runCheck() {
    const result = await checkPrimaryHealth();

    if (result.healthy) {
        const wasDown = state.isDown;
        state.consecutiveFailures = 0;
        if (wasDown) {
            state.isDown = false;
            state.lastAlertAt = Date.now();
            saveState();
            await sendWhatsAppAlert(buildRecoveryMessage(), 'recovery');
        } else {
            saveState();
        }
        Logger.info('[Monitor] Primary backend healthy', {
            role: result.role,
            firebaseOk: result.firebase ? result.firebase.ok : null,
        });
        return;
    }

    state.consecutiveFailures += 1;
    Logger.warn('[Monitor] Primary backend health check failed', {
        reason: result.reason,
        consecutiveFailures: state.consecutiveFailures,
        threshold: config.failureThreshold,
    });

    if (state.consecutiveFailures < config.failureThreshold) {
        saveState();
        return;
    }

    const now = Date.now();
    const isTransition = !state.isDown;
    const cooldownElapsed = now - state.lastAlertAt >= config.cooldownMs;
    if (isTransition || cooldownElapsed) {
        state.isDown = true;
        state.lastAlertAt = now;
        saveState();
        await sendWhatsAppAlert(buildDownMessage(), 'downtime');
    } else {
        saveState();
        Logger.info('[Monitor] Still down; reminder suppressed by cooldown', {
            cooldownMs: config.cooldownMs,
        });
    }
}

async function main() {
    if (!config.primaryUrl) {
        Logger.error('[Monitor] PRIMARY_BACKEND_URL is not set. Set it in .env (see .env.example) and retry.');
        process.exit(2);
    }

    loadState();

    Logger.info('[Monitor] Starting primary backend health monitor', {
        primaryUrl: config.primaryUrl,
        backupUrl: config.backupUrl || null,
        intervalMs: config.intervalMs,
        failureThreshold: config.failureThreshold,
        cooldownMs: config.cooldownMs,
        recipient: config.recipientDigits,
        provider: metaConfigured ? 'meta' : (twilioConfigured ? 'twilio' : 'none (dry-run)'),
        dryRun,
        restoredDown: state.isDown,
    });

    await runCheck();

    if (onceArg) {
        Logger.info('[Monitor] --once check complete; exiting.');
        return;
    }

    const timer = setInterval(() => {
        runCheck().catch((err) => Logger.error('[Monitor] Unhandled check error', { error: err.message }));
    }, config.intervalMs);
    const shutdown = () => {
        clearInterval(timer);
        Logger.info('[Monitor] Shutting down.');
        process.exit(0);
    };
    process.on('SIGINT', shutdown);
    process.on('SIGTERM', shutdown);
}

if (require.main === module) {
    main().catch((err) => {
        Logger.error('[Monitor] Fatal error', { error: err.message });
        process.exit(1);
    });
}

module.exports = { checkPrimaryHealth, buildDownMessage, buildRecoveryMessage, DOWN_MESSAGE, RECOVERY_MESSAGE };
