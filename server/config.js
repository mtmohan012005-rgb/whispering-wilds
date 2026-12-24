// ============================================================================
// THE WHISPERING WILDS (KAATTU VAZHI)
// PRODUCTION MULTIPLAYER SERVER CONFIG
// ============================================================================

const config = {
    // ------------------------------------------------------------------------
    // SERVER
    // ------------------------------------------------------------------------
    PORT: parseInt(process.env.PORT || '3000', 10),

    HOST: process.env.HOST || '0.0.0.0',

    // In production, set CORS_ORIGIN in Render environment variables.
    // Supports comma-separated list or fallback to known deployment domains.
    CORS_ORIGIN: process.env.CORS_ORIGIN 
      ? (process.env.CORS_ORIGIN.includes(',') ? process.env.CORS_ORIGIN.split(',').map(s => s.trim()) : process.env.CORS_ORIGIN)
      : (process.env.NODE_ENV === 'production' 
          ? ['https://mtmohan012005-rgb.github.io']
          : ['http://localhost:3000', 'http://127.0.0.1:3000', 'http://localhost:8080']),

    // ------------------------------------------------------------------------
    // MULTIPLAYER ROOM SETTINGS
    // ------------------------------------------------------------------------
    // The game UI and test configuration use a maximum of 5 players.
    // Keep these values consistent throughout the server.
    DEFAULT_ROOM_CAP: 5,
    MAX_PLAYERS_PER_ROOM: 5,
    MIN_PLAYERS_PER_ROOM: 2,

    // Server-generated invite codes: exactly six characters using an
    // ambiguity-reduced alphabet. Allocation retries a bounded number of
    // times before failing closed instead of silently reusing a code.
    ROOM_CODE: {
        LENGTH: 6,
        MAX_ALLOCATION_ATTEMPTS: 25
    },

    // ------------------------------------------------------------------------
    // GAME LOOP
    // ------------------------------------------------------------------------
    // 20 server updates per second.
    TICK_RATE: 20,

    // 1000ms / 20 = 50ms per tick.
    TICK_INTERVAL_MS: 50,

    // ------------------------------------------------------------------------
    // SOCKET.IO CONNECTION SETTINGS
    // ------------------------------------------------------------------------
    // How often the server sends ping packets.
    PING_INTERVAL: 10000,

    // How long the server waits for a pong response.
    PING_TIMEOUT: 5000,

    // ------------------------------------------------------------------------
    // RATE LIMITS
    // ------------------------------------------------------------------------
    RATE_LIMITS: {
        // Maximum 5 chat messages every 10 seconds.
        chat: {
            max: 5,
            windowMs: 10000
        },

        // Maximum 35 movement packets per second.
        movement: {
            max: 35,
            windowMs: 1000
        },

        // Maximum 10 actions per second.
        action: {
            max: 10,
            windowMs: 1000
        }
    },

    // ------------------------------------------------------------------------
    // MOVEMENT / ANTI-CHEAT LIMITS
    // ------------------------------------------------------------------------
    SPEED_LIMITS: {
        // Maximum allowed movement speed in game units per second.
        MAX_MOVE_SPEED: 18.0,

        // Maximum distance allowed for a sudden position change
        // before the movement can be treated as suspicious.
        MAX_TELEPORT_DIST: 50.0
    },

    // ------------------------------------------------------------------------
    // PLAYER CUSTOMIZATION
    // ------------------------------------------------------------------------
    CUSTOMIZATION_RULES: {
        // Maximum number of customization changes allowed.
        MAX_PLAYER_CHANGES: 5
    },

    // ------------------------------------------------------------------------
    // FIREBASE (PERSISTENCE + IDENTITY)
    // ------------------------------------------------------------------------
    // None of these are committed to the repository. On Render they are set as
    // secret environment variables. When FIREBASE_PROJECT_ID is absent the
    // persistence layer fails closed (503 FIREBASE_NOT_CONFIGURED) instead of
    // silently accepting writes.
    FIREBASE_PROJECT_ID: process.env.FIREBASE_PROJECT_ID || '',

    FIREBASE_DATABASE_URL: process.env.FIREBASE_DATABASE_URL || '',

    // Inline service-account JSON, or rely on GOOGLE_APPLICATION_CREDENTIALS /
    // Application Default Credentials. Never logged.
    FIREBASE_SERVICE_ACCOUNT_JSON: process.env.FIREBASE_SERVICE_ACCOUNT_JSON || '',

    // Test-only escape hatch. Enables an in-memory Firestore double.
    // Hard-refused in production so it can never reach a real deployment.
    FIREBASE_MOCK: (function () {
        if (process.env.FIREBASE_MOCK === 'true') {
            if (process.env.NODE_ENV === 'production') {
                throw new Error('FIREBASE_MOCK must never be enabled with NODE_ENV=production');
            }
            return true;
        }
        return false;
    })(),

    // ------------------------------------------------------------------------
    // BACKEND FAILOVER / HEALTH MONITORING
    // ------------------------------------------------------------------------
    // WW_SERVER_ROLE is reported by /health so clients and the monitor can tell
    // whether they reached the primary deployment or the laptop backup. It is
    // a label only; both run this same codebase against the same Firestore.
    // Accepts both the canonical SERVER_ROLE name and the legacy WW_SERVER_ROLE.
    SERVER_ROLE: process.env.SERVER_ROLE || process.env.WW_SERVER_ROLE || 'primary',

    // Canonical URLs used by server/monitor.js. Trailing slashes are stripped
    // by consumers. Empty means "not configured" (monitor stays quiet).
    // PRIMARY_SERVER_URL / BACKUP_SERVER_URL are the preferred names; the
    // *_BACKEND_URL variants remain supported for existing deployments.
    PRIMARY_BACKEND_URL: (process.env.PRIMARY_SERVER_URL || process.env.PRIMARY_BACKEND_URL || '').replace(/\/+$/, ''),

    BACKUP_BACKEND_URL: (process.env.BACKUP_SERVER_URL || process.env.BACKUP_BACKEND_URL || '').replace(/\/+$/, ''),

};

// ============================================================================
// EXPORT
// ============================================================================

if (typeof module !== 'undefined' && module.exports) {
    module.exports = config;
}
