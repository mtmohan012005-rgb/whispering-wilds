// ============================================================================
// THE WHISPERING WILDS - AUTHORITATIVE IN-ROOM P2P TRADE & STALL MANAGER
// ============================================================================
// Enforces same-room participation, bounded integer quantities/coins,
// confirmation lock resets on offer edits (anti-scam), single-use atomic
// trade settlement, and live co-op Santhai stall directories per room.
// ============================================================================

const crypto = require('crypto');
const Validation = require('./validation');

class TradeManager {
    constructor() {
        // tradeId -> TradeSession
        this.activeTrades = new Map();
        // roomCode -> Map<sellerId, StallListing>
        this.roomStalls = new Map();
    }

    static nextTradeId() {
        return 'trd_' + crypto.randomBytes(6).toString('hex');
    }

    getPlayerActiveTrade(playerId) {
        for (const trade of this.activeTrades.values()) {
            if (trade.proposerId === playerId || trade.targetId === playerId) {
                return trade;
            }
        }
        return null;
    }

    serializeTrade(trade) {
        return {
            tradeId: trade.tradeId,
            roomCode: trade.roomCode,
            status: trade.status,
            proposerId: trade.proposerId,
            proposerName: trade.proposerName,
            targetId: trade.targetId,
            targetName: trade.targetName,
            proposerOffer: {
                items: trade.proposerItems,
                coins: trade.proposerCoins,
                confirmed: trade.proposerConfirmed
            },
            targetOffer: {
                items: trade.targetItems,
                coins: trade.targetCoins,
                confirmed: trade.targetConfirmed
            }
        };
    }

    proposeTrade(roomCode, proposerId, proposerName, targetId, targetName, rawItems, rawCoins) {
        if (!roomCode || !proposerId || !targetId) {
            return { valid: false, reason: 'Missing trade participants.' };
        }
        if (proposerId === targetId) {
            return { valid: false, reason: 'Cannot propose a trade with yourself.' };
        }
        if (this.getPlayerActiveTrade(proposerId)) {
            return { valid: false, reason: 'You already have an active trade session.' };
        }
        if (this.getPlayerActiveTrade(targetId)) {
            return { valid: false, reason: 'That explorer is already in another trade.' };
        }

        const itemCheck = Validation.sanitizeTradeItems(rawItems || []);
        if (!itemCheck.valid) return { valid: false, reason: itemCheck.reason };

        const trade = {
            tradeId: TradeManager.nextTradeId(),
            roomCode,
            status: 'Pending', // Pending -> Active
            proposerId,
            proposerName: proposerName || 'Explorer',
            targetId,
            targetName: targetName || 'Explorer',
            proposerItems: itemCheck.items,
            proposerCoins: Validation.sanitizeTradeCoins(rawCoins),
            proposerConfirmed: false,
            targetItems: [],
            targetCoins: 0,
            targetConfirmed: false,
            createdAt: Date.now()
        };

        this.activeTrades.set(trade.tradeId, trade);
        return { valid: true, trade: this.serializeTrade(trade) };
    }

    respondTrade(roomCode, tradeId, responderId, accept) {
        const trade = this.activeTrades.get(tradeId);
        if (!trade || trade.roomCode !== roomCode) {
            return { valid: false, reason: 'Trade session not found.' };
        }
        if (trade.targetId !== responderId) {
            return { valid: false, reason: 'Only the invited trader can respond.' };
        }
        if (trade.status !== 'Pending') {
            return { valid: false, reason: 'Trade invitation is no longer pending.' };
        }

        if (!accept) {
            this.activeTrades.delete(tradeId);
            return { valid: true, declined: true, trade: this.serializeTrade(trade) };
        }

        trade.status = 'Active';
        trade.proposerConfirmed = false;
        trade.targetConfirmed = false;
        return { valid: true, declined: false, trade: this.serializeTrade(trade) };
    }

    updateOffer(roomCode, tradeId, playerId, rawItems, rawCoins) {
        const trade = this.activeTrades.get(tradeId);
        if (!trade || trade.roomCode !== roomCode) {
            return { valid: false, reason: 'Trade session not found.' };
        }
        if (trade.status !== 'Active') {
            return { valid: false, reason: 'Trade must be accepted before editing offers.' };
        }
        if (playerId !== trade.proposerId && playerId !== trade.targetId) {
            return { valid: false, reason: 'You are not part of this trade.' };
        }

        const itemCheck = Validation.sanitizeTradeItems(rawItems || []);
        if (!itemCheck.valid) return { valid: false, reason: itemCheck.reason };

        const coins = Validation.sanitizeTradeCoins(rawCoins);
        if (playerId === trade.proposerId) {
            trade.proposerItems = itemCheck.items;
            trade.proposerCoins = coins;
        } else {
            trade.targetItems = itemCheck.items;
            trade.targetCoins = coins;
        }

        // Anti-scam safeguard: modifying either side unlocks both confirmations.
        trade.proposerConfirmed = false;
        trade.targetConfirmed = false;

        return { valid: true, trade: this.serializeTrade(trade) };
    }

    confirmTrade(roomCode, tradeId, playerId) {
        const trade = this.activeTrades.get(tradeId);
        if (!trade || trade.roomCode !== roomCode) {
            return { valid: false, reason: 'Trade session not found.' };
        }
        if (trade.status !== 'Active') {
            return { valid: false, reason: 'Trade must be active before confirming.' };
        }
        if (playerId !== trade.proposerId && playerId !== trade.targetId) {
            return { valid: false, reason: 'You are not part of this trade.' };
        }

        const totalContent =
            trade.proposerItems.length +
            trade.targetItems.length +
            trade.proposerCoins +
            trade.targetCoins;
        if (totalContent <= 0) {
            return { valid: false, reason: 'Cannot confirm an empty trade with no items or coins.' };
        }

        if (playerId === trade.proposerId) {
            trade.proposerConfirmed = true;
        } else {
            trade.targetConfirmed = true;
        }

        if (trade.proposerConfirmed && trade.targetConfirmed) {
            trade.status = 'Completed';
            const settled = this.serializeTrade(trade);
            this.activeTrades.delete(tradeId);
            return { valid: true, completed: true, trade: settled };
        }

        return { valid: true, completed: false, trade: this.serializeTrade(trade) };
    }

    cancelTrade(roomCode, tradeId, playerId, reason = 'Trade cancelled.') {
        const trade = tradeId
            ? this.activeTrades.get(tradeId)
            : this.getPlayerActiveTrade(playerId);

        if (!trade || trade.roomCode !== roomCode) {
            return { valid: false, reason: 'Trade session not found.' };
        }
        if (playerId && playerId !== trade.proposerId && playerId !== trade.targetId) {
            return { valid: false, reason: 'You are not part of this trade.' };
        }

        this.activeTrades.delete(trade.tradeId);
        return {
            valid: true,
            trade: this.serializeTrade(trade),
            reason
        };
    }

    publishStallListing(roomCode, sellerId, sellerName, shopName, shopTier, rawSlots) {
        if (!roomCode || !sellerId) {
            return { valid: false, reason: 'Invalid room or seller.' };
        }

        const slotCheck = Validation.sanitizeStallSlots(rawSlots || []);
        if (!slotCheck.valid) return { valid: false, reason: slotCheck.reason };

        let stallsInRoom = this.roomStalls.get(roomCode);
        if (!stallsInRoom) {
            stallsInRoom = new Map();
            this.roomStalls.set(roomCode, stallsInRoom);
        }

        const cleanShopName = Validation.sanitizeChatText(shopName || `${sellerName}'s Santhai Stall`, 40);
        const tierInt = Math.max(0, Math.min(3, Math.floor(Number(shopTier) || 0)));

        stallsInRoom.set(sellerId, {
            sellerId,
            sellerName: sellerName || 'Merchant',
            shopName: cleanShopName || 'Santhai Stall',
            shopTier: tierInt,
            slots: slotCheck.slots,
            updatedAt: Date.now()
        });

        return {
            valid: true,
            stalls: this.getRoomStallsSnapshot(roomCode)
        };
    }

    buyFromPlayerStall(roomCode, buyerId, buyerName, sellerId, rawItemId, rawQuantity, rawOfferedCoins) {
        if (!roomCode || !buyerId || !sellerId) {
            return { valid: false, reason: 'Missing buyer or seller.' };
        }
        if (buyerId === sellerId) {
            return { valid: false, reason: 'Cannot purchase from your own stall online.' };
        }

        const itemId = Validation.sanitizeTradeItemId(rawItemId);
        const qty = Number(rawQuantity);
        if (!itemId || !Number.isInteger(qty) || qty <= 0 || qty > 99) {
            return { valid: false, reason: 'Invalid purchase item or quantity.' };
        }

        const stallsInRoom = this.roomStalls.get(roomCode);
        const listing = stallsInRoom ? stallsInRoom.get(sellerId) : null;
        if (!listing) {
            return { valid: false, reason: 'Seller stall is not listed in this room.' };
        }

        const slot = listing.slots.find(s => s.itemId === itemId);
        if (!slot || slot.quantity < qty) {
            return { valid: false, reason: 'Insufficient stall stock for purchase.' };
        }

        const requiredTotal = slot.unitPrice * qty;
        const offeredCoins = Validation.sanitizeTradeCoins(rawOfferedCoins);
        if (offeredCoins < requiredTotal) {
            return { valid: false, reason: `Insufficient coins offered (requires ${requiredTotal}).` };
        }

        slot.quantity -= qty;
        const quality = slot.quality;
        const freshness = slot.freshness;
        const unitPrice = slot.unitPrice;
        listing.slots = listing.slots.filter(s => s.quantity > 0);
        listing.updatedAt = Date.now();

        return {
            valid: true,
            receipt: {
                roomCode,
                buyerId,
                buyerName: buyerName || 'Explorer',
                sellerId,
                sellerName: listing.sellerName,
                itemId,
                quantity: qty,
                unitPrice,
                totalCoins: requiredTotal,
                quality,
                freshness
            },
            stalls: this.getRoomStallsSnapshot(roomCode)
        };
    }

    getRoomStallsSnapshot(roomCode) {
        const stallsInRoom = this.roomStalls.get(roomCode);
        if (!stallsInRoom) return [];
        return Array.from(stallsInRoom.values());
    }

    removePlayer(roomCode, playerId) {
        const cancelled = [];
        for (const [tradeId, trade] of this.activeTrades.entries()) {
            if (trade.proposerId === playerId || trade.targetId === playerId) {
                this.activeTrades.delete(tradeId);
                cancelled.push(this.serializeTrade(trade));
            }
        }

        let stallsUpdated = false;
        if (roomCode && this.roomStalls.has(roomCode)) {
            const map = this.roomStalls.get(roomCode);
            if (map.delete(playerId)) stallsUpdated = true;
            if (map.size === 0) this.roomStalls.delete(roomCode);
        }

        return {
            cancelledTrades: cancelled,
            stallsUpdated,
            stalls: roomCode ? this.getRoomStallsSnapshot(roomCode) : []
        };
    }

    clearRoom(roomCode) {
        for (const [tradeId, trade] of this.activeTrades.entries()) {
            if (trade.roomCode === roomCode) this.activeTrades.delete(tradeId);
        }
        this.roomStalls.delete(roomCode);
    }
}

module.exports = TradeManager;
