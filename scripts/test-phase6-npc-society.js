// ============================================================================
// THE WHISPERING WILDS - PHASE 6 LIVING NPC SOCIETY & ECONOMY MULTIPLAYER TEST
// ============================================================================
// Exercises:
// 1. joinedSuccess delivers worldState.npcSociety snapshot to room host & joiners.
// 2. syncNpcSchedule synchronizes NPC daily schedule / activity state to peers.
// 3. npcTransaction validates bounded coins & stock, deducts buyer coins,
//    credits seller coins/stock, and broadcasts npcTransactionApplied + npcSocietyUpdated.
// 4. Rejects DUPLICATE_TX replay, INSUFFICIENT_FUNDS, INSUFFICIENT_STOCK, and
//    COIN_CAP_EXCEEDED without mutating state.
// 5. Late joiner receives the converged npcSociety state on joinedSuccess &
//    via requestNpcSociety.
//
// Run: node scripts/test-phase6-npc-society.js
// ============================================================================

process.env.NODE_ENV = 'development';
process.env.PORT = '3007';
process.env.CORS_ORIGIN = 'http://localhost:3007,http://127.0.0.1:3007';

const { start, shutdown } = require('../server/server');
const { io } = require('socket.io-client');

const PORT = 3007;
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

async function main() {
    console.log('Starting Phase 6 Living NPC Society Multiplayer suite...');
    await start(PORT);

    const host = connectClient();
    const peer = connectClient();
    let lateJoiner = null;

    try {
        await Promise.all([
            waitFor(host, 'connect'),
            waitFor(peer, 'connect')
        ]);
        assert(true, 'Connected host and peer explorer clients');

        // 1. Host creates room & peer joins; check initial npcSociety structure
        const hostJoinedP = waitFor(host, 'joinedSuccess');
        host.emit('createRoom', { playerName: 'Arjun', regionId: 'thanjavur', maxPlayers: 4 });
        const hostJoined = await hostJoinedP;
        const roomCode = hostJoined.roomCode;
        assert(
            Boolean(roomCode) && hostJoined.worldState && typeof hostJoined.worldState.npcSociety === 'object',
            `Host room ${roomCode} initialized with worldState.npcSociety`
        );

        const peerJoinedP = waitFor(peer, 'joinedSuccess');
        peer.emit('joinRoom', { roomCode, playerName: 'Meera', regionId: 'thanjavur' });
        await peerJoinedP;

        // 2. Schedule synchronization broadcast
        const peerSchedP = waitFor(peer, 'npcSocietyUpdated', (d) =>
            d && d.npcSociety && d.npcSociety.npcs && d.npcSociety.npcs.arumugam_farmer?.activity === 'Working');
        host.emit('syncNpcSchedule', {
            npcId: 'arumugam_farmer',
            regionId: 'thanjavur',
            occupation: 'Farmer',
            activity: 'Working',
            coins: 240,
            maxCoins: 2500
        });
        const schedSnap = await peerSchedP;
        assert(
            schedSnap.npcSociety.npcs.arumugam_farmer.activity === 'Working',
            'NPC schedule update synchronized to peer via npcSocietyUpdated'
        );

        // 3. Valid NPC transaction broadcast & wallet/stock conservation
        const peerTxAppliedP = waitFor(peer, 'npcTransactionApplied', (t) => t && t.txId === 'tx_p6_001');
        const peerSocietyTxP = waitFor(peer, 'npcSocietyUpdated', (d) =>
            d && d.npcSociety && Array.isArray(d.npcSociety.recentTransactions) &&
            d.npcSociety.recentTransactions.some((t) => t.txId === 'tx_p6_001'));

        host.emit('npcTransaction', {
            txId: 'tx_p6_001',
            buyerId: 'arumugam_farmer',
            sellerId: 'annalakshmi_cook',
            itemId: 'dish_idli_sambar',
            quantity: 2,
            unitPrice: 25,
            regionId: 'thanjavur',
            reason: 'meal_purchase',
            buyerInitialCoins: 240,
            buyerMaxCoins: 2500,
            sellerInitialCoins: 400,
            sellerMaxCoins: 3500,
            sellerInitialStock: { dish_idli_sambar: 5 }
        });

        const [appliedTx, postTxSociety] = await Promise.all([peerTxAppliedP, peerSocietyTxP]);
        const buyer = postTxSociety.npcSociety.npcs.arumugam_farmer;
        const seller = postTxSociety.npcSociety.npcs.annalakshmi_cook;
        assert(appliedTx.totalCoins === 50, 'Authoritative transaction calculated 2 x 25 = 50 coins');
        assert(buyer.coins === 190 && buyer.stock.dish_idli_sambar === 2,
            `Buyer wallet deducted cleanly (240 -> ${buyer.coins}) and received stock (${buyer.stock.dish_idli_sambar})`);
        assert(seller.coins === 450 && seller.stock.dish_idli_sambar === 3,
            `Seller wallet credited cleanly (400 -> ${seller.coins}) and stock decremented (${seller.stock.dish_idli_sambar})`);

        // 4. Reject duplicate transaction replay cleanly
        const dupRejectP = waitFor(peer, 'npcTransactionRejected', (r) => r && r.txId === 'tx_p6_001');
        peer.emit('npcTransaction', {
            txId: 'tx_p6_001',
            buyerId: 'arumugam_farmer',
            sellerId: 'annalakshmi_cook',
            itemId: 'dish_idli_sambar',
            quantity: 2,
            unitPrice: 25,
            regionId: 'thanjavur'
        });
        const dupRes = await dupRejectP;
        assert(dupRes.code === 'DUPLICATE_TX' && dupRes.duplicate === true, 'Duplicate transaction replay rejected (DUPLICATE_TX)');

        // 5. Reject INSUFFICIENT_FUNDS
        const fundsRejectP = waitFor(host, 'npcTransactionRejected', (r) => r && r.txId === 'tx_p6_low_funds');
        host.emit('npcTransaction', {
            txId: 'tx_p6_low_funds',
            buyerId: 'arumugam_farmer',
            sellerId: 'annalakshmi_cook',
            itemId: 'dish_idli_sambar',
            quantity: 2,
            unitPrice: 500,
            regionId: 'thanjavur'
        });
        const fundsRes = await fundsRejectP;
        assert(fundsRes.code === 'INSUFFICIENT_FUNDS', 'Over-budget NPC transaction rejected (INSUFFICIENT_FUNDS)');

        // 6. Reject INSUFFICIENT_STOCK
        const stockRejectP = waitFor(host, 'npcTransactionRejected', (r) => r && r.txId === 'tx_p6_no_stock');
        host.emit('npcTransaction', {
            txId: 'tx_p6_no_stock',
            buyerId: 'arumugam_farmer',
            sellerId: 'annalakshmi_cook',
            itemId: 'dish_idli_sambar',
            quantity: 10,
            unitPrice: 10,
            regionId: 'thanjavur'
        });
        const stockRes = await stockRejectP;
        assert(stockRes.code === 'INSUFFICIENT_STOCK', 'Exceeding seller stock rejected (INSUFFICIENT_STOCK)');

        // 7. Reject COIN_CAP_EXCEEDED
        const capRejectP = waitFor(host, 'npcTransactionRejected', (r) => r && r.txId === 'tx_p6_cap');
        host.emit('npcTransaction', {
            txId: 'tx_p6_cap',
            buyerId: 'rich_buyer',
            sellerId: 'capped_vendor',
            itemId: 'produce_rice',
            quantity: 1,
            unitPrice: 20,
            regionId: 'thanjavur',
            buyerInitialCoins: 500,
            buyerMaxCoins: 2500,
            sellerInitialCoins: 495,
            sellerMaxCoins: 500,
            sellerInitialStock: { produce_rice: 4 }
        });
        const capRes = await capRejectP;
        assert(capRes.code === 'COIN_CAP_EXCEEDED', 'Exceeding seller coin cap rejected (COIN_CAP_EXCEEDED)');

        // 8. Late joiner sees converged state on joinedSuccess & requestNpcSociety
        lateJoiner = connectClient();
        await waitFor(lateJoiner, 'connect');
        const lateJoinedP = waitFor(lateJoiner, 'joinedSuccess');
        lateJoiner.emit('joinRoom', { roomCode, playerName: 'Selvi', regionId: 'madurai' });
        const lateJoined = await lateJoinedP;

        const lateSociety = lateJoined.worldState && lateJoined.worldState.npcSociety;
        assert(
            lateSociety &&
            lateSociety.npcs.arumugam_farmer.coins === 190 &&
            lateSociety.npcs.annalakshmi_cook.coins === 450 &&
            lateSociety.recentTransactions.length === 1,
            'Late joiner converged to exact authoritative npcSociety wallet & ledger state on join'
        );

        const reqSnapP = waitFor(lateJoiner, 'npcSocietyUpdated', (d) => d && d.roomCode === roomCode);
        lateJoiner.emit('requestNpcSociety');
        const reqSnap = await reqSnapP;
        assert(reqSnap.npcSociety.npcs.arumugam_farmer.coins === 190, 'requestNpcSociety returns live authoritative state');
    } finally {
        try { if (host.connected) host.disconnect(); } catch (_) {}
        try { if (peer.connected) peer.disconnect(); } catch (_) {}
        try { if (lateJoiner && lateJoiner.connected) lateJoiner.disconnect(); } catch (_) {}
        shutdown();
    }

    if (failures > 0) {
        console.error(`\n❌ Phase 6 Living NPC Society Multiplayer suite failed (${failures} assertions failed).`);
        process.exit(1);
    }
    console.log('\n✅ All Phase 6 Living NPC Society Multiplayer assertions passed!');
    process.exit(0);
}

main().catch((err) => {
    console.error('❌ Unhandled Phase 6 test error:', err);
    try { shutdown(); } catch (_) {}
    process.exit(1);
});
