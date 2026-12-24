// ============================================================================
// THE WHISPERING WILDS - ROOM-LEVEL STATEFUL WORLD SYNC
// ============================================================================

const MINUTES_PER_DAY = 1440;

// One full weather transition every four in-game hours. At the default clock
// rate (one in-game minute per real second) that is a visible change roughly
// every four real minutes, without spamming clients with weather churn.
const WEATHER_ROTATION_MINUTES = 240;

// Keep this list in sync with the Unity WeatherSystem.WeatherType enum and
// RoomWorldStateSnapshot.ToServerWeatherId on the client.
const ALLOWED_WEATHER = Object.freeze([
    'clear',
    'partly_cloudy',
    'cloudy',
    'light_rain',
    'heavy_rain',
    'thunderstorm',
    'mist',
    'fog',
    'windy',
    'hot_clear',
    'cool_clear'
]);

// A deterministic rotation seeded per room. Two clients that join at different
// moments therefore observe the same weather history for the whole expedition.
const WEATHER_ROTATION = Object.freeze([
    'clear',
    'partly_cloudy',
    'light_rain',
    'clear',
    'cloudy',
    'heavy_rain',
    'clear',
    'mist',
    'windy',
    'partly_cloudy',
    'thunderstorm',
    'clear'
]);

function asIntInRange(min, max) {
    return (value) => {
        const n = Number(value);
        if (!Number.isFinite(n) || !Number.isInteger(n) || n < min || n > max) return undefined;
        return n;
    };
}

function asBoolean(value) {
    if (typeof value !== 'boolean') return undefined;
    return value;
}

function asNumberInRange(min, max) {
    return (value) => {
        const n = Number(value);
        if (!Number.isFinite(n) || n < min || n > max) return undefined;
        return n;
    };
}

const MECHANISM_RULES = {
    waterwheel: {
        dialA: asIntInRange(0, 9),
        dialB: asIntInRange(0, 9),
        dialC: asIntInRange(0, 9)
    },
    campfire: {
        lit: asBoolean,
        fuelLevel: asNumberInRange(0, 100)
    },
    temple_folklore: {
        dial0: asIntInRange(0, 2),
        dial1: asIntInRange(0, 2),
        dial2: asIntInRange(0, 2)
    },
    navagraha_shadow: {
        pedestal0Angle: asNumberInRange(0, 360),
        pedestal1Angle: asNumberInRange(0, 360),
        pedestal2Angle: asNumberInRange(0, 360)
    },
    acoustic_pillar: {
        struckPillar: asIntInRange(0, 4)
    }
};

class RoomWorldState {
    constructor(roomCode, seed = 12345) {
        this.roomCode = roomCode;
        this.seed = seed;
        this.createdAt = Date.now();
        this.lastTickAt = this.createdAt;
        this.minutesPerRealSecond = 1;
        this.revision = 0;

        // Synchronized environmental and puzzle states
        this.state = {
            seed: this.seed,
            revision: 0,
            worldDay: 1,
            timeOfDayMinutes: 360, // 06:00 AM Sunrise default
            minutesPerRealSecond: this.minutesPerRealSecond,
            weather: 'clear',
            mechanisms: {
                waterwheel: {
                    dialA: 0,
                    dialB: 0,
                    dialC: 0,
                    sluiceOpen: false,
                    solved: false
                },
                campfire: {
                    lit: false,
                    fuelLevel: 0
                },
                temple_folklore: {
                    dial0: 0,
                    dial1: 0,
                    dial2: 0,
                    solved: false
                },
                navagraha_shadow: {
                    pedestal0Angle: 0,
                    pedestal1Angle: 0,
                    pedestal2Angle: 0,
                    solved: false
                },
                acoustic_pillar: {
                    currentStep: 0,
                    lastStruck: -1,
                    solved: false
                }
            },
            unlockedRegions: ['chennai'],
            completedQuests: [],
            npcSociety: {
                revision: 0,
                npcs: {},
                processedTxIds: [],
                recentTransactions: []
            }
        };

        this.weatherCycle = this.getWeatherCycle();
    }

    getSnapshot() {
        return JSON.parse(JSON.stringify(this.state));
    }

    /**
     * Total elapsed in-game minutes since the expedition began. Used for the
     * deterministic weather rotation and for assertions in the sync tests.
     */
    getElapsedWorldMinutes() {
        return (this.state.worldDay - 1) * MINUTES_PER_DAY + this.state.timeOfDayMinutes;
    }

    getWeatherCycle() {
        return Math.floor(this.getElapsedWorldMinutes() / WEATHER_ROTATION_MINUTES);
    }

    pickWeatherForCycle(cycle) {
        const index = Math.abs((this.seed >>> 0) + cycle * 7) % WEATHER_ROTATION.length;
        return WEATHER_ROTATION[index];
    }

    touchRevision() {
        this.revision += 1;
        this.state.revision = this.revision;
    }

    /**
     * Advance the authoritative room clock. Returns true when day/time or
     * weather changed, so callers can decide whether to broadcast.
     */
    tick(nowMs = Date.now()) {
        const now = Number(nowMs);
        if (!Number.isFinite(now)) return false;

        const elapsedMs = Math.max(0, now - this.lastTickAt);
        this.lastTickAt = now === 0 ? Date.now() : now;
        if (elapsedMs <= 0) return false;

        const elapsedMinutes = (elapsedMs / 1000) * this.minutesPerRealSecond;
        if (elapsedMinutes <= 0) return false;

        const totalMinutes = this.getElapsedWorldMinutes() + elapsedMinutes;
        this.state.worldDay = Math.floor(totalMinutes / MINUTES_PER_DAY) + 1;
        this.state.timeOfDayMinutes = totalMinutes % MINUTES_PER_DAY;
        this.touchRevision();

        const cycle = this.getWeatherCycle();
        if (cycle !== this.weatherCycle) {
            this.weatherCycle = cycle;
            this.state.weather = this.pickWeatherForCycle(cycle);
        }

        return true;
    }

    /**
     * Host-authoritative clock override used by sleep, camp rests and debug
     * fast-travel. Any finite value is normalised into a single day.
     */
    setTimeOfDayMinutes(minutes) {
        const value = Number(minutes);
        if (!Number.isFinite(value)) {
            return { valid: false, reason: 'Invalid world time' };
        }

        const normalized = ((value % MINUTES_PER_DAY) + MINUTES_PER_DAY) % MINUTES_PER_DAY;
        this.state.timeOfDayMinutes = normalized;
        this.weatherCycle = this.getWeatherCycle();
        this.touchRevision();
        return { valid: true, timeOfDayMinutes: normalized, state: this.getSnapshot() };
    }

    setWeather(weatherType) {
        const value = typeof weatherType === 'string' ? weatherType.trim().toLowerCase() : '';
        if (!ALLOWED_WEATHER.includes(value)) {
            return { valid: false, reason: 'Unknown weather type' };
        }

        this.state.weather = value;
        this.touchRevision();
        return { valid: true, weather: value, state: this.getSnapshot() };
    }

    /**
     * Apply a client mechanism update through a strict per-mechanism allowlist.
     * Unknown mechanism IDs, unknown fields and out-of-range values are rejected
     * rather than merged into room state.
     */
    updateMechanism(mechanismId, payload) {
        const rule = MECHANISM_RULES[mechanismId];
        if (!rule) {
            return { valid: false, reason: 'Unknown mechanism' };
        }
        if (!payload || typeof payload !== 'object' || Array.isArray(payload)) {
            return { valid: false, reason: 'Invalid mechanism payload' };
        }

        const suppliedFields = Object.keys(payload);
        const unknownField = suppliedFields.find((field) => !Object.prototype.hasOwnProperty.call(rule, field));
        if (unknownField) {
            return { valid: false, reason: `Field "${unknownField}" is not permitted on ${mechanismId}` };
        }

        const accepted = {};
        for (const [field, sanitizer] of Object.entries(rule)) {
            if (!Object.prototype.hasOwnProperty.call(payload, field)) continue;
            const value = sanitizer(payload[field]);
            if (value === undefined) {
                return { valid: false, reason: `Invalid value for ${field}` };
            }
            accepted[field] = value;
        }

        if (Object.keys(accepted).length === 0) {
            return { valid: false, reason: 'No permitted mechanism fields supplied' };
        }

        Object.assign(this.state.mechanisms[mechanismId], accepted);

        // Auto-check Chola waterwheel solution (e.g. 3, 2, 4 aligns sluice).
        // Clients can never set solved state directly.
        if (mechanismId === 'waterwheel') {
            const ww = this.state.mechanisms.waterwheel;
            if (ww.dialA === 3 && ww.dialB === 2 && ww.dialC === 4) {
                ww.sluiceOpen = true;
                ww.solved = true;
            }
        } else if (mechanismId === 'temple_folklore') {
            const tf = this.state.mechanisms.temple_folklore;
            if (tf.dial0 === 0 && tf.dial1 === 2 && tf.dial2 === 1) {
                tf.solved = true;
            }
        } else if (mechanismId === 'navagraha_shadow') {
            const ns = this.state.mechanisms.navagraha_shadow;
            const d0 = Math.abs((ns.pedestal0Angle % 360) - 45);
            const d1 = Math.abs((ns.pedestal1Angle % 360) - 90);
            const d2 = Math.abs((ns.pedestal2Angle % 360) - 135);
            if (d0 <= 5 && d1 <= 5 && d2 <= 5) {
                ns.solved = true;
            }
        } else if (mechanismId === 'acoustic_pillar') {
            const ap = this.state.mechanisms.acoustic_pillar;
            const expectedSequence = [0, 2, 3, 1, 4];
            if (accepted.struckPillar === expectedSequence[ap.currentStep]) {
                ap.currentStep++;
                ap.lastStruck = accepted.struckPillar;
                if (ap.currentStep >= expectedSequence.length) {
                    ap.solved = true;
                }
            } else {
                ap.currentStep = (accepted.struckPillar === expectedSequence[0]) ? 1 : 0;
                ap.lastStruck = accepted.struckPillar;
            }
        }

        this.touchRevision();
        return { valid: true, state: this.state.mechanisms[mechanismId] };
    }

    unlockRegion(regionId) {
        if (typeof regionId !== 'string') return false;
        const normalized = regionId.trim().toLowerCase();
        if (!/^[a-z0-9_]{1,32}$/.test(normalized)) return false;
        if (!this.state.unlockedRegions.includes(normalized)) {
            this.state.unlockedRegions.push(normalized);
            this.touchRevision();
            return true;
        }
        return false;
    }

    completeQuest(questId) {
        if (typeof questId !== 'string') return false;
        const normalized = questId.trim();
        if (!/^[a-zA-Z0-9_.:-]{1,64}$/.test(normalized)) return false;
        if (!this.state.completedQuests.includes(normalized)) {
            this.state.completedQuests.push(normalized);
            this.touchRevision();
            return true;
        }
        return false;
    }

    setTimeOfDay(minutes) {
        const result = this.setTimeOfDayMinutes(minutes);
        return result.valid ? result.timeOfDayMinutes : false;
    }

    getNpcSocietySnapshot() {
        return JSON.parse(JSON.stringify(this.state.npcSociety));
    }

    ensureNpcAgent(npcId, defaults = {}) {
        if (typeof npcId !== 'string') return null;
        const cleanId = npcId.trim();
        if (!/^[a-zA-Z0-9_.:-]{2,64}$/.test(cleanId)) return null;

        const npcs = this.state.npcSociety.npcs;
        if (!npcs[cleanId]) {
            const rawMax = Number(defaults.maxCoins);
            const maxCoins = Number.isInteger(rawMax) && rawMax >= 100 && rawMax <= 50000
                ? rawMax
                : 2500;
            const rawCoins = Number(defaults.coins);
            const coins = Number.isInteger(rawCoins)
                ? Math.max(0, Math.min(maxCoins, rawCoins))
                : Math.min(maxCoins, 250);

            const stock = {};
            if (defaults.stock && typeof defaults.stock === 'object' && !Array.isArray(defaults.stock)) {
                for (const [k, v] of Object.entries(defaults.stock)) {
                    const itemKey = typeof k === 'string' ? k.trim().toLowerCase() : '';
                    const qty = Number(v);
                    if (/^[a-z0-9_]{2,64}$/.test(itemKey) && Number.isInteger(qty) && qty >= 0) {
                        stock[itemKey] = Math.min(50, qty);
                    }
                }
            }

            npcs[cleanId] = {
                npcId: cleanId,
                regionId: typeof defaults.regionId === 'string' && defaults.regionId.trim()
                    ? defaults.regionId.trim().toLowerCase().slice(0, 32)
                    : 'chennai',
                occupation: typeof defaults.occupation === 'string' && defaults.occupation.trim()
                    ? defaults.occupation.trim().slice(0, 32)
                    : 'Resident',
                activity: typeof defaults.activity === 'string' && defaults.activity.trim()
                    ? defaults.activity.trim().slice(0, 32)
                    : 'Idle',
                coins,
                maxCoins,
                stock
            };
        }
        return npcs[cleanId];
    }

    processNpcTransaction(payload = {}) {
        if (!payload || typeof payload !== 'object' || Array.isArray(payload)) {
            return { valid: false, code: 'INVALID_PAYLOAD', reason: 'Invalid NPC transaction payload.' };
        }

        const txId = typeof payload.txId === 'string' ? payload.txId.trim() : '';
        if (!/^[a-zA-Z0-9_.:-]{4,96}$/.test(txId)) {
            return { valid: false, code: 'INVALID_TX_ID', reason: 'Invalid transaction ID.' };
        }

        const society = this.state.npcSociety;
        if (society.processedTxIds.includes(txId)) {
            return {
                valid: false,
                duplicate: true,
                code: 'DUPLICATE_TX',
                reason: `Duplicate NPC transaction rejected: ${txId}`
            };
        }

        const buyerId = typeof payload.buyerId === 'string' ? payload.buyerId.trim() : '';
        const sellerId = typeof payload.sellerId === 'string' ? payload.sellerId.trim() : '';
        const itemId = typeof payload.itemId === 'string' ? payload.itemId.trim().toLowerCase() : '';
        if (!/^[a-zA-Z0-9_.:-]{2,64}$/.test(buyerId) || !/^[a-zA-Z0-9_.:-]{2,64}$/.test(sellerId)) {
            return { valid: false, code: 'INVALID_PARTIES', reason: 'Invalid buyer or seller identifier.' };
        }
        if (buyerId === sellerId) {
            return { valid: false, code: 'SELF_TRADE', reason: 'Buyer and seller cannot be identical.' };
        }
        if (!/^[a-z0-9_]{2,64}$/.test(itemId)) {
            return { valid: false, code: 'INVALID_ITEM', reason: 'Invalid item identifier.' };
        }

        const quantity = Number(payload.quantity);
        const unitPrice = Number(payload.unitPrice);
        if (!Number.isInteger(quantity) || quantity < 1 || quantity > 50) {
            return { valid: false, code: 'INVALID_QUANTITY', reason: 'Transaction quantity must be an integer between 1 and 50.' };
        }
        if (!Number.isInteger(unitPrice) || unitPrice < 1 || unitPrice > 5000) {
            return { valid: false, code: 'INVALID_PRICE', reason: 'Unit price must be an integer between 1 and 5000.' };
        }

        const totalCoins = quantity * unitPrice;
        const regionId = typeof payload.regionId === 'string' && payload.regionId.trim()
            ? payload.regionId.trim().toLowerCase().slice(0, 32)
            : 'chennai';
        const reason = typeof payload.reason === 'string' && payload.reason.trim()
            ? payload.reason.trim().slice(0, 64)
            : 'market_purchase';

        const buyerIsExternalPool = buyerId === 'market' || buyerId.startsWith('player_');
        const sellerIsExternalPool = sellerId === 'market' || sellerId === 'player_stall' || sellerId.startsWith('player_');

        const buyerAgent = buyerIsExternalPool
            ? null
            : this.ensureNpcAgent(buyerId, {
                coins: payload.buyerInitialCoins,
                maxCoins: payload.buyerMaxCoins,
                stock: payload.buyerInitialStock,
                regionId,
                occupation: payload.buyerOccupation
            });

        const sellerAgent = sellerIsExternalPool
            ? null
            : this.ensureNpcAgent(sellerId, {
                coins: payload.sellerInitialCoins,
                maxCoins: payload.sellerMaxCoins,
                stock: payload.sellerInitialStock,
                regionId,
                occupation: payload.sellerOccupation
            });

        if (buyerAgent && buyerAgent.coins < totalCoins) {
            return {
                valid: false,
                code: 'INSUFFICIENT_FUNDS',
                reason: `${buyerId} only has ${buyerAgent.coins} coins (needs ${totalCoins}).`
            };
        }

        if (sellerAgent) {
            const available = Number(sellerAgent.stock[itemId] || 0);
            if (available < quantity) {
                return {
                    valid: false,
                    code: 'INSUFFICIENT_STOCK',
                    reason: `${sellerId} lacks ${quantity}x ${itemId} (has ${available}).`
                };
            }
            if (sellerAgent.coins + totalCoins > sellerAgent.maxCoins) {
                return {
                    valid: false,
                    code: 'COIN_CAP_EXCEEDED',
                    reason: `${sellerId} would exceed coin cap (${sellerAgent.maxCoins}).`
                };
            }
        }

        // Commit atomic transfer
        if (buyerAgent) {
            buyerAgent.coins -= totalCoins;
            const currentBuyerQty = Number(buyerAgent.stock[itemId] || 0);
            buyerAgent.stock[itemId] = Math.min(50, currentBuyerQty + quantity);
        }
        if (sellerAgent) {
            const remaining = Math.max(0, Number(sellerAgent.stock[itemId] || 0) - quantity);
            if (remaining === 0) {
                delete sellerAgent.stock[itemId];
            } else {
                sellerAgent.stock[itemId] = remaining;
            }
            sellerAgent.coins += totalCoins;
        }

        const record = {
            txId,
            worldDay: this.state.worldDay,
            hour: Math.floor(this.state.timeOfDayMinutes / 60),
            regionId,
            buyerId,
            sellerId,
            itemId,
            quantity,
            unitPrice,
            totalCoins,
            reason
        };

        society.processedTxIds.push(txId);
        if (society.processedTxIds.length > 200) {
            society.processedTxIds.splice(0, society.processedTxIds.length - 200);
        }

        society.recentTransactions.push(record);
        if (society.recentTransactions.length > 50) {
            society.recentTransactions.splice(0, society.recentTransactions.length - 50);
        }

        society.revision += 1;
        this.touchRevision();
        return {
            valid: true,
            transaction: record,
            npcSociety: this.getNpcSocietySnapshot()
        };
    }

    updateNpcScheduleState(payload = {}) {
        if (!payload || typeof payload !== 'object' || Array.isArray(payload)) {
            return { valid: false, reason: 'Invalid NPC schedule payload.' };
        }
        const npcId = typeof payload.npcId === 'string' ? payload.npcId.trim() : '';
        if (!/^[a-zA-Z0-9_.:-]{2,64}$/.test(npcId)) {
            return { valid: false, reason: 'Invalid NPC id.' };
        }

        const agent = this.ensureNpcAgent(npcId, {
            coins: payload.coins,
            maxCoins: payload.maxCoins,
            regionId: payload.regionId,
            occupation: payload.occupation,
            activity: payload.activity
        });
        if (!agent) {
            return { valid: false, reason: 'Unable to register NPC agent.' };
        }

        if (typeof payload.regionId === 'string' && payload.regionId.trim()) {
            agent.regionId = payload.regionId.trim().toLowerCase().slice(0, 32);
        }
        if (typeof payload.occupation === 'string' && payload.occupation.trim()) {
            agent.occupation = payload.occupation.trim().slice(0, 32);
        }
        if (typeof payload.activity === 'string' && payload.activity.trim()) {
            agent.activity = payload.activity.trim().slice(0, 32);
        }

        this.state.npcSociety.revision += 1;
        this.touchRevision();
        return {
            valid: true,
            agent,
            npcSociety: this.getNpcSocietySnapshot()
        };
    }
}

if (typeof module !== 'undefined' && module.exports) {
    module.exports = RoomWorldState;
}
