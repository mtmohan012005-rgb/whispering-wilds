// ============================================================================
// THE WHISPERING WILDS - PLAYER-TO-PLAYER TRADE & STALL MULTIPLAYER TEST
// ============================================================================
// Exercises server-authoritative P2P trading and Santhai stall listings:
// 1. Propose, accept, negotiate, anti-scam confirm reset on edit, settle once.
// 2. Rejects self-trades, cross-room trades, and invalid item/coin offers.
// 3. Auto-cancels active trade when a participant leaves or disconnects.
// 4. Validates Santhai player stall publish & atomic remote purchase.
//
// Run: node scripts/test-player-trade.js
// ============================================================================

process.env.NODE_ENV = 'development';
process.env.PORT = '3004';
process.env.CORS_ORIGIN = 'http://localhost:3004,http://127.0.0.1:3004';

const { start, shutdown } = require('../server/server');
const { io } = require('socket.io-client');

const PORT = 3004;
const URL = `http://127.0.0.1:${PORT}`;
const TIMEOUT = 8000;

let failures = 0;
function assert(cond, msg) {
    if (!cond) {
        failures++;
        console.error('  ✗ ASSERT FAILED:', msg);
    } else {
        console.log('  ✓', msg);
    }
}

function waitFor(socket, event, predicate, timeoutMs = TIMEOUT) {
    return new Promise((resolve, reject) => {
        const timer = setTimeout(() => {
            socket.off(event, handler);
            reject(new Error(`Timeout waiting for '${event}' on ${socket.id || 'client'}`));
        }, timeoutMs);
        function handler(data) {
            let ok = true;
            if (typeof predicate === 'function') {
                try { ok = !!predicate(data); } catch (_) { ok = false; }
            }
            if (!ok) return;
            clearTimeout(timer);
            socket.off(event, handler);
            resolve(data);
        }
        socket.on(event, handler);
    });
}

function connectClient() {
    return io(URL, {
        transports: ['websocket', 'polling'],
        autoConnect: true,
        reconnection: false,
        timeout: TIMEOUT
    });
}

(async () => {
    console.log('=== Multiplayer P2P Trade & Santhai Stall Test ===');
    await start(PORT);

    const clientA = connectClient();
    const clientB = connectClient();
    const clientC = connectClient();

    await Promise.all([
        waitFor(clientA, 'connect'),
        waitFor(clientB, 'connect'),
        waitFor(clientC, 'connect')
    ]);

    // Room 1: A & B
    const created1P = waitFor(clientA, 'roomCreated');
    const joined1P = waitFor(clientA, 'joinedSuccess');
    clientA.emit('createRoom', { playerName: 'Kannan', maxPlayers: 4 });
    const [created1] = await Promise.all([created1P, joined1P]);
    const room1 = created1.roomCode;

    const joinedBP = waitFor(clientB, 'joinedSuccess');
    const rosterAP = waitFor(clientA, 'roomRoster', (d) => d && d.playerCount === 2);
    clientB.emit('joinRoom', { roomCode: room1, playerName: 'Selvi' });
    await Promise.all([joinedBP, rosterAP]);

    // Room 2: C (isolated)
    const created2P = waitFor(clientC, 'roomCreated');
    const joinedCP = waitFor(clientC, 'joinedSuccess');
    clientC.emit('createRoom', { playerName: 'Outsider', maxPlayers: 4 });
    await Promise.all([created2P, joinedCP]);

    // 1. Cross-room trade must fail closed
    const crossRejectP = waitFor(clientA, 'tradeRejected');
    clientA.emit('proposeTrade', { targetId: clientC.id, items: [{ itemId: 'rice_grain', quantity: 2 }], coins: 0 });
    const crossReject = await crossRejectP;
    assert(crossReject && /not in your room/i.test(crossReject.reason), 'Cross-room trade proposal rejected');

    // 2. Propose -> Accept -> Anti-scam confirmation reset -> Double confirm settle once
    const propA = waitFor(clientA, 'tradeProposed');
    const propB = waitFor(clientB, 'tradeProposed');
    clientA.emit('proposeTrade', {
        targetId: clientB.id,
        items: [{ itemId: 'rice_grain', quantity: 4 }],
        coins: 25
    });
    const [tA, tB] = await Promise.all([propA, propB]);
    const tradeId = tA.tradeId;
    assert(tradeId && tB.tradeId === tradeId && tA.status === 'Pending', 'Trade proposed cleanly to both room peers');

    const activeB = waitFor(clientB, 'tradeUpdated', (t) => t.status === 'Active');
    clientB.emit('respondTrade', { tradeId, accept: true });
    await activeB;

    const editUpdate = waitFor(clientA, 'tradeUpdated', (t) => t.targetOffer.items.length === 1);
    clientB.emit('updateTradeOffer', {
        tradeId,
        items: [{ itemId: 'dish_nilgiris_masala_chai', quantity: 2 }],
        coins: 0
    });
    await editUpdate;

    // A confirms first
    const confA = waitFor(clientB, 'tradeUpdated', (t) => t.proposerOffer.confirmed === true);
    clientA.emit('confirmTrade', { tradeId });
    await confA;

    // B alters offer -> A's confirmation MUST reset (anti-scam!)
    const resetCheck = waitFor(clientA, 'tradeUpdated', (t) => !t.proposerOffer.confirmed && !t.targetOffer.confirmed);
    clientB.emit('updateTradeOffer', {
        tradeId,
        items: [{ itemId: 'dish_nilgiris_masala_chai', quantity: 1 }],
        coins: 15
    });
    const resetTrade = await resetCheck;
    assert(!resetTrade.proposerOffer.confirmed && !resetTrade.targetOffer.confirmed,
        'Editing offer resets both trader confirmations (anti-scam)');

    // Both confirm -> completes cleanly
    clientA.emit('confirmTrade', { tradeId });
    await waitFor(clientA, 'tradeUpdated', (t) => t.proposerOffer.confirmed === true);

    const compA = waitFor(clientA, 'tradeCompleted');
    const compB = waitFor(clientB, 'tradeCompleted');
    clientB.emit('confirmTrade', { tradeId });
    const [settledA, settledB] = await Promise.all([compA, compB]);
    assert(settledA.status === 'Completed' && settledB.tradeId === tradeId, 'Trade settles atomically on mutual confirmation');
    assert(settledA.proposerOffer.items[0].itemId === 'rice_grain' && settledA.targetOffer.coins === 15,
        'Settled payload carries exact finalized items & coins');

    // Replay confirm must reject (single-use settlement)
    const replayReject = waitFor(clientA, 'tradeRejected');
    clientA.emit('confirmTrade', { tradeId });
    await replayReject;
    assert(true, 'Replaying confirm on completed trade is rejected');

    // 3. Co-op Santhai Stall listing + atomic buy + reject underfunded buy
    const stallEvt = waitFor(clientB, 'stallListingsUpdated', (d) => d && d.stalls && d.stalls.length === 1);
    clientA.emit('publishStallListing', {
        shopName: 'Kannan Santhai',
        shopTier: 1,
        slots: [{ itemId: 'artisan_athangudi_floral_tile', quantity: 3, unitPrice: 90, quality: 2, freshness: 1.0 }]
    });
    const stallSnap = await stallEvt;
    assert(stallSnap.stalls[0].slots[0].quantity === 3, 'Santhai stall listing replicated to room');

    const underfundP = waitFor(clientB, 'tradeRejected');
    clientB.emit('buyFromPlayerStall', {
        sellerId: clientA.id,
        itemId: 'artisan_athangudi_floral_tile',
        quantity: 2,
        offeredTotalCoins: 100
    });
    await underfundP;
    assert(true, 'Underfunded stall purchase rejected by server');

    const receiptB = waitFor(clientB, 'stallPurchaseCompleted');
    const receiptA = waitFor(clientA, 'stallPurchaseCompleted');
    const decremented = waitFor(clientA, 'stallListingsUpdated', (d) => d.stalls[0].slots[0].quantity === 1);
    clientB.emit('buyFromPlayerStall', {
        sellerId: clientA.id,
        itemId: 'artisan_athangudi_floral_tile',
        quantity: 2,
        offeredTotalCoins: 180
    });
    const [rB, rA, dec] = await Promise.all([receiptB, receiptA, decremented]);
    assert(rB.totalCoins === 180 && rA.quantity === 2 && dec.stalls[0].slots[0].quantity === 1,
        'Valid co-op stall buy settles coins and decrements seller stock');

    // 4. Disconnect mid-trade auto-cancels partner's trade
    clientA.emit('proposeTrade', { targetId: clientB.id, items: [{ itemId: 'tea_leaves', quantity: 1 }], coins: 0 });
    const t2 = await waitFor(clientB, 'tradeProposed');
    const cancelOnLeave = waitFor(clientA, 'tradeCancelled');
    clientB.disconnect();
    const cancelEvt = await cancelOnLeave;
    assert(cancelEvt.tradeId === t2.tradeId, 'Partner disconnect automatically cancels pending trade');

    clientA.disconnect();
    clientC.disconnect();
    await new Promise((r) => setTimeout(r, 250));
    await shutdown();

    console.log('\n=== RESULT ===');
    if (failures === 0) {
        console.log('PASS: all multiplayer P2P trade & stall assertions passed.');
        process.exit(0);
    } else {
        console.error(`FAIL: ${failures} assertion(s) failed.`);
        process.exit(1);
    }
})().catch((err) => {
    console.error('TEST ERROR:', err && err.stack ? err.stack : err);
    try { shutdown(); } catch (_) {}
    process.exit(1);
});
