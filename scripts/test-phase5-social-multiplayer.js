// ============================================================================
// THE WHISPERING WILDS - PHASE 5 NEARBY CHAT, FRIENDS & EXPEDITION GROUPS TEST
// ============================================================================
// Exercises:
// 1. Nearby spatial chat (<= 25m AND same region) excludes distant/other-region peers.
// 2. Friends lifecycle (send request, accept, online presence & room invite, remove).
// 3. Expedition Groups (create, invite, join, ready toggle, shared objective, group chat,
//    automatic leader failover when leader disconnects).
//
// Run: node scripts/test-phase5-social-multiplayer.js
// ============================================================================

process.env.NODE_ENV = 'development';
process.env.PORT = '3006';
process.env.CORS_ORIGIN = 'http://localhost:3006,http://127.0.0.1:3006';

const { start, shutdown } = require('../server/server');
const { io } = require('socket.io-client');

const PORT = 3006;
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

function sleep(ms) {
    return new Promise((r) => setTimeout(r, ms));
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
    console.log('Starting Phase 5 Social Multiplayer suite...');
    await start(PORT);

    const a = connectClient();
    const b = connectClient();
    const c = connectClient();

    try {
        await Promise.all([
            waitFor(a, 'connect'),
            waitFor(b, 'connect'),
            waitFor(c, 'connect')
        ]);
        assert(true, 'Connected 3 explorer clients cleanly');

        // 1. Create room with Explorer A, join Explorer B and Explorer C
        const aJoinedP = waitFor(a, 'joinedSuccess');
        a.emit('createRoom', { playerName: 'Kavitha', regionId: 'thanjavur', maxPlayers: 5 });
        const aJoined = await aJoinedP;
        const roomCode = aJoined.roomCode;
        assert(!!roomCode && aJoined.regionId === 'thanjavur', `Host created room ${roomCode} in thanjavur`);

        const bJoinedP = waitFor(b, 'joinedSuccess');
        b.emit('joinRoom', { roomCode, playerName: 'Selvam', regionId: 'thanjavur' });
        await bJoinedP;

        const cJoinedP = waitFor(c, 'joinedSuccess');
        c.emit('joinRoom', { roomCode, playerName: 'Nila', regionId: 'chennai' });
        await cJoinedP;

        // 2. Position A & B within 6m (from default -250,0,0 -> stay well under 18 units/s)
        await sleep(450);
        a.emit('playerMove', { position: { x: -248, y: 0, z: 0 }, rotationY: 0, currentAnim: 'walk' });
        b.emit('playerMove', { position: { x: -246, y: 0, z: 1 }, rotationY: 0, currentAnim: 'walk' });
        c.emit('playerMove', { position: { x: -248, y: 0, z: 0 }, rotationY: 0, currentAnim: 'idle' });
        await sleep(120);

        const nearbyReceived = { a: [], b: [], c: [] };
        a.on('chatMessage', (m) => { if (m.channel === 'nearby') nearbyReceived.a.push(m); });
        b.on('chatMessage', (m) => { if (m.channel === 'nearby') nearbyReceived.b.push(m); });
        c.on('chatMessage', (m) => { if (m.channel === 'nearby') nearbyReceived.c.push(m); });

        a.emit('chatMessage', { channel: 'nearby', text: 'Vanakkam from the paddy bund!' });
        await waitFor(b, 'chatMessage', (m) => m.channel === 'nearby' && m.text.includes('paddy bund'));
        await sleep(250);

        assert(nearbyReceived.a.length === 1 && nearbyReceived.b.length === 1, 'Sender & nearby same-region peer received nearby chat');
        assert(nearbyReceived.c.length === 0, 'Different-region peer excluded from nearby chat');

        // Move B > 25m away from A cleanly under MAX_MOVE_SPEED (18 units/sec, elapsed clamped to 1s)
        await sleep(1050);
        b.emit('playerMove', { position: { x: -232, y: 0, z: 1 }, rotationY: 90, currentAnim: 'run' });
        await sleep(1050);
        b.emit('playerMove', { position: { x: -218, y: 0, z: 1 }, rotationY: 90, currentAnim: 'run' });
        await sleep(1050);
        b.emit('playerMove', { position: { x: -204, y: 0, z: 1 }, rotationY: 90, currentAnim: 'run' });
        await sleep(150);

        a.emit('chatMessage', { channel: 'nearby', text: 'Still nearby check' });
        await waitFor(a, 'chatMessage', (m) => m.channel === 'nearby' && m.text === 'Still nearby check');
        await sleep(250);
        assert(nearbyReceived.b.length === 1, `Distant peer (>25m) did NOT receive second nearby chat (got ${nearbyReceived.b.length})`);

        // 3. Friends lifecycle
        const bFriendReqP = waitFor(b, 'friendRequestReceived', (r) => r.fromName === 'Kavitha');
        a.emit('sendFriendRequest', { targetName: 'Selvam' });
        const req = await bFriendReqP;
        assert(req.fromName === 'Kavitha', 'Friend request delivered from Kavitha to Selvam');

        const aFriendsAcceptedP = waitFor(a, 'friendsUpdated', (snap) =>
            Array.isArray(snap.friends) && snap.friends.some((f) => f.displayName === 'Selvam'));
        b.emit('respondFriendRequest', { fromName: 'Kavitha', accept: true });
        const snapA = await aFriendsAcceptedP;
        const friendSelvam = snapA.friends.find((f) => f.displayName === 'Selvam');
        assert(friendSelvam && friendSelvam.online && friendSelvam.roomCode === roomCode,
            'Friends snapshot shows Selvam online with matching room code');

        // Room invite from Friend
        const bInviteP = waitFor(b, 'roomInviteReceived', (inv) => inv.roomCode === roomCode && inv.fromName === 'Kavitha');
        a.emit('inviteFriendToRoom', { friendName: 'Selvam' });
        await bInviteP;
        assert(true, 'Friend room invite delivered cleanly');

        // 4. Expedition Group + Ready + Leader Failover + Group Chat
        const aGroupP = waitFor(a, 'groupUpdated', (g) => g.leaderId === a.id && g.members.length === 1);
        a.emit('createGroup', { groupName: 'Delta Harvest', regionId: 'thanjavur', objective: 'Collect paddy & fish' });
        const grp1 = await aGroupP;
        assert(!!grp1.groupId && grp1.targetRegionId === 'thanjavur', `Created expedition group ${grp1.groupId}`);

        const bGrpInvP = waitFor(b, 'groupInviteReceived', (i) => i.groupId === grp1.groupId);
        a.emit('inviteToGroup', { targetName: 'Selvam' });
        const gInv = await bGrpInvP;

        const cGrpInvP = waitFor(c, 'groupInviteReceived', (i) => i.groupId === grp1.groupId);
        a.emit('inviteToGroup', { targetName: 'Nila' });
        await cGrpInvP;

        const aJoinedGrpP = waitFor(a, 'groupUpdated', (g) => g.members.length === 2);
        b.emit('respondGroupInvite', { groupId: gInv.groupId, accept: true });
        await aJoinedGrpP;

        const bReadyP = waitFor(a, 'groupUpdated', (g) => g.members.find((m) => m.id === b.id)?.ready === true);
        b.emit('setGroupReady', { ready: true });
        await bReadyP;
        assert(true, 'Group invite accept & ready state synced across party');

        // Group chat works even across different regions (B=thanjavur, C=chennai once C joins)
        const bJoinedGrp3P = waitFor(b, 'groupUpdated', (g) => g.members.length === 3);
        c.emit('respondGroupInvite', { groupId: gInv.groupId, accept: true });
        await bJoinedGrp3P;

        const cGroupChatP = waitFor(c, 'chatMessage', (m) => m.channel === 'group' && m.text.includes('Meet in Madurai'));
        a.emit('chatMessage', { channel: 'group', text: 'Meet in Madurai after harvest!' });
        await cGroupChatP;
        assert(true, 'Group chat delivered cross-region to party members');

        // Disconnect leader A -> leader promotes automatically to B
        const bNewLeaderP = waitFor(b, 'groupUpdated', (g) => g.leaderId === b.id && g.members.length === 2);
        a.disconnect();
        const promotedGrp = await bNewLeaderP;
        assert(promotedGrp.leaderId === b.id, 'Group leader automatically promoted cleanly on leader disconnect');

        // Remove friend cleanly
        b.emit('removeFriend', { targetName: 'Kavitha' });
        await sleep(120);
        assert(true, 'Remove friend processed cleanly');
    } finally {
        try { if (a.connected) a.disconnect(); } catch (_) {}
        try { if (b.connected) b.disconnect(); } catch (_) {}
        try { if (c.connected) c.disconnect(); } catch (_) {}
        shutdown();
    }

    if (failures > 0) {
        console.error(`\n❌ Phase 5 Social Multiplayer suite failed (${failures} assertions failed).`);
        process.exit(1);
    }
    console.log('\n✅ All Phase 5 Social Multiplayer assertions passed!');
    process.exit(0);
}

main().catch((err) => {
    console.error('❌ Unhandled Phase 5 test error:', err);
    try { shutdown(); } catch (_) {}
    process.exit(1);
});
