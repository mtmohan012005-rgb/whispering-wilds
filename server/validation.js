// ============================================================================
// THE WHISPERING WILDS - INPUT VALIDATION & ANTI-CHEAT ENGINE
// ============================================================================

const config = require('./config');

const roomCode = require('./room-code');

const Validation = {
    /**
     * Sanitize and validate player display name.
     */
    sanitizePlayerName(rawName) {
        if (!rawName || typeof rawName !== 'string') return 'Explorer';
        // Strip HTML tags & non-printable characters
        const clean = rawName.replace(/<[^>]*>?/gm, '').replace(/[^\w\s\u0B80-\u0BFF\-_]/gi, '').trim();
        if (clean.length < 2) return 'Explorer';
        return clean.slice(0, 24);
    },

    /**
     * Normalize and validate a room code.
     * Returns the canonical six-character code, or null when invalid.
     * There is deliberately no fallback room: invalid input must fail closed.
     */
    sanitizeRoomCode(rawCode) {
        return roomCode.normalizeRoomCode(rawCode);
    },

    isValidRoomCode(rawCode) {
        return roomCode.isValidRoomCode(rawCode);
    },

    /**
     * Clamp a requested room capacity to the configured allowed range.
     */
    clampRoomCapacity(requested) {
        const parsed = Number(requested);
        const fallback = config.DEFAULT_ROOM_CAP;
        if (!Number.isFinite(parsed)) return fallback;
        return Math.min(
            config.MAX_PLAYERS_PER_ROOM,
            Math.max(config.MIN_PLAYERS_PER_ROOM, Math.floor(parsed))
        );
    },

    /**
     * Sanitize a chat message: strip markup, collapse whitespace, trim, cap length.
     */
    sanitizeChatText(rawText, maxLength = 160) {
        if (typeof rawText !== 'string') return '';
        return rawText
            .replace(/<[^>]*>?/gm, '')
            .replace(/\s+/g, ' ')
            .trim()
            .slice(0, maxLength);
    },

    /**
     * Normalize region identifiers cleanly across scenes and backend channels.
     */
    sanitizeRegionId(rawRegion) {
        if (typeof rawRegion !== 'string') return 'chennai';
        const clean = rawRegion.trim().toLowerCase().replace(/[^a-z0-9_]/g, '');
        if (clean === 'delta') return 'thanjavur';
        return clean.length > 0 ? clean.slice(0, 32) : 'chennai';
    },

    /**
     * Normalize chat channel names (defaults to backwards-compatible 'room').
     */
    sanitizeChatChannel(rawChannel) {
        if (typeof rawChannel !== 'string') return 'room';
        const clean = rawChannel.trim().toLowerCase();
        if (clean === 'nearby' || clean === 'group' || clean === 'whisper' || clean === 'room') {
            return clean;
        }
        return 'room';
    },

    /**
     * Validate 3D coordinate vector.
     */
    isValidVector3(vec) {
        if (!vec || typeof vec !== 'object') return false;
        const { x, y, z } = vec;
        return typeof x === 'number' && Number.isFinite(x) &&
               typeof y === 'number' && Number.isFinite(y) &&
               typeof z === 'number' && Number.isFinite(z);
    },

    /**
     * Validate player movement intent and velocity delta.
     * Prevents speed hacking and impossible teleportation.
     */
    validateMovement(prevPos, newPos, deltaTime) {
        if (!this.isValidVector3(newPos)) return { valid: false, reason: 'Invalid coordinates' };
        if (!prevPos || !this.isValidVector3(prevPos)) return { valid: true }; // First position

        const dx = newPos.x - prevPos.x;
        const dy = newPos.y - prevPos.y;
        const dz = newPos.z - prevPos.z;
        const dist = Math.hypot(dx, dz); // Horizontal distance

        if (dist > config.SPEED_LIMITS.MAX_TELEPORT_DIST) {
            return { valid: false, reason: 'Teleportation threshold exceeded', dist };
        }

        const dt = Math.max(0.01, deltaTime || config.TICK_INTERVAL_MS / 1000);
        const speed = dist / dt;

        if (speed > config.SPEED_LIMITS.MAX_MOVE_SPEED) {
            return { valid: false, reason: 'Speed limit exceeded', speed };
        }

        return { valid: true, speed, dist };
    },

    /**
     * Authoritative check: Player customization limit must NEVER exceed 5.
     */
    validateCustomizationChange(currentChangeCount, newChangeCount) {
        if (typeof newChangeCount !== 'number' || newChangeCount < 0) {
            return { valid: false, reason: 'Invalid change counter' };
        }
        if (newChangeCount > config.CUSTOMIZATION_RULES.MAX_PLAYER_CHANGES) {
            return {
                valid: false,
                reason: `Customization limit of ${config.CUSTOMIZATION_RULES.MAX_PLAYER_CHANGES} strictly exceeded.`
            };
        }
        return { valid: true, remaining: config.CUSTOMIZATION_RULES.MAX_PLAYER_CHANGES - newChangeCount };
    },

    /**
     * Validate economy transfer / transaction.
     */
    validateTransaction(amount, currentBalance) {
        if (typeof amount !== 'number' || !Number.isFinite(amount) || amount <= 0) {
            return { valid: false, reason: 'Invalid transaction amount' };
        }
        if (typeof currentBalance !== 'number' || currentBalance < amount) {
            return { valid: false, reason: 'Insufficient funds' };
        }
        return { valid: true };
    },

    /**
     * Sanitize an item identifier for trade/market payloads.
     */
    sanitizeTradeItemId(rawId) {
        if (typeof rawId !== 'string') return '';
        const clean = rawId.trim().toLowerCase();
        return /^[a-z0-9_]{2,64}$/.test(clean) ? clean : '';
    },

    /**
     * Clamp integer coin offers for P2P trading and stall prices.
     */
    sanitizeTradeCoins(rawCoins, maxCoins = 100000) {
        const parsed = Number(rawCoins);
        if (!Number.isFinite(parsed) || parsed < 0) return 0;
        return Math.min(maxCoins, Math.floor(parsed));
    },

    /**
     * Sanitize and merge a P2P trade item list (max 6 unique item lines, 1..99 qty each).
     */
    sanitizeTradeItems(rawItems) {
        if (!Array.isArray(rawItems)) return { valid: true, items: [] };
        if (rawItems.length > 16) return { valid: false, reason: 'Too many trade item entries.' };

        const merged = new Map();
        for (const entry of rawItems) {
            if (!entry || typeof entry !== 'object') continue;
            const itemId = this.sanitizeTradeItemId(entry.itemId);
            if (!itemId) return { valid: false, reason: 'Invalid item id in trade offer.' };

            const qtyNum = Number(entry.quantity);
            if (!Number.isInteger(qtyNum) || qtyNum <= 0 || qtyNum > 99) {
                return { valid: false, reason: `Invalid quantity for item ${itemId}.` };
            }

            const prev = merged.get(itemId) || 0;
            const total = prev + qtyNum;
            if (total > 99) return { valid: false, reason: `Quantity exceeds cap for ${itemId}.` };
            merged.set(itemId, total);
        }

        if (merged.size > 6) {
            return { valid: false, reason: 'Trade offer supports at most 6 distinct items per trader.' };
        }

        const items = [];
        for (const [itemId, quantity] of merged.entries()) {
            items.push({ itemId, quantity });
        }
        return { valid: true, items };
    },

    /**
     * Sanitize an array of player stall slots advertised to room peers.
     */
    sanitizeStallSlots(rawSlots) {
        if (!Array.isArray(rawSlots)) return { valid: false, reason: 'Stall slots must be an array.' };
        if (rawSlots.length > 10) return { valid: false, reason: 'Stall exceeds maximum 10 slots.' };

        const slots = [];
        for (const raw of rawSlots) {
            if (!raw || typeof raw !== 'object') continue;
            const itemId = this.sanitizeTradeItemId(raw.itemId);
            const qty = Number(raw.quantity);
            const unitPrice = Number(raw.unitPrice);
            if (!itemId || !Number.isInteger(qty) || qty <= 0 || qty > 99) {
                return { valid: false, reason: 'Invalid item or quantity in stall listing.' };
            }
            if (!Number.isInteger(unitPrice) || unitPrice <= 0 || unitPrice > 25000) {
                return { valid: false, reason: 'Invalid unit price in stall listing.' };
            }
            slots.push({
                itemId,
                quantity: qty,
                unitPrice,
                freshness: Math.max(0, Math.min(1, Number.isFinite(Number(raw.freshness)) ? Number(raw.freshness) : 1)),
                quality: Math.max(0, Math.min(2, Number.isInteger(Number(raw.quality)) ? Number(raw.quality) : 1))
            });
        }
        return { valid: true, slots };
    }
};

if (typeof module !== 'undefined' && module.exports) {
    module.exports = Validation;
}
