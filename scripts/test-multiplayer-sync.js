// ============================================================================
// THE WHISPERING WILDS - AUTOMATED 2-CLIENT MULTIPLAYER SYNC TEST
// ============================================================================
// Spins up an in-process multiplayer server on port 3001 and connects two
// Socket.IO clients to verify room creation, join, roster sync, movement
// replication, chat broadcast, and host migration.
//
// Run: node scripts/test-multiplayer-sync.js
// Exit code 0 = all assertions passed, 1 = failure.
// ============================================================================

process.env.NODE_ENV = 'development';
process.env.PORT = '3001';
process.env.CORS_ORIGIN = 'http://localhost:3001,http://127.0.0.1:3001';

const { start, shutdown } = require('../server/server');
const { io } = require('socket.io-client');

const PORT = 3001;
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

function waitFor(socket, event, predicate, timeoutMs) {
    timeoutMs = timeoutMs || TIMEOUT;
    return new Promise((resolve, reject) => {
        const timer = setTimeout(() => {
            socket.off(event, handler);
            reject(new Error(`Timeout waiting for '${event}' on ${socket.id || 'client'}`));
        }, timeoutMs);
        function handler(data) {
            let ok = true;
            if (typeof predicate === 'function') {
                try { ok = !!predicate(data); } catch (e) { ok = false; }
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
    console.log('=== Multiplayer 2-Client Sync Test ===');
    const server = await start(PORT);
    console.log(`Server started on ${PORT}`);

    const clientA = connectClient();
    const clientB = connectClient();

    await Promise.all([
        waitFor(clientA, 'connect'),
        waitFor(clientB, 'connect')
    ]);
    console.log('Both clients connected:', clientA.id, clientB.id);

    // 1. Create room (A is host)
    // Register listeners before emitting so a fast server cannot deliver the
    // roomCreated/joinedSuccess pair before the promise is armed.
    const createdPromise = waitFor(clientA, 'roomCreated');
    const joinedAPromise = waitFor(clientA, 'joinedSuccess');
    clientA.emit('createRoom', { playerName: 'PlayerA', maxPlayers: 5 });
    const created = await createdPromise;
    const joinedA = await joinedAPromise;
    const roomCode = created.roomCode;
    assert(!!roomCode, 'Room created with a code');
    assert(joinedA.isHost === true, 'Creator is host');
    console.log('Room code:', roomCode);

    // 2. B joins
    const joinedBPromise = waitFor(clientB, 'joinedSuccess');
    const rosterA = waitFor(clientA, 'roomRoster', (d) => d && d.playerCount === 2);
    const rosterBPromise = waitFor(clientB, 'roomRoster', (d) => d && d.playerCount === 2);
    clientB.emit('joinRoom', { roomCode: roomCode, playerName: 'PlayerB' });
    const joinedB = await joinedBPromise;
    assert(joinedB.isHost === false, 'Joiner is not host');
    assert(joinedB.roomCode === roomCode, 'Joiner entered the same room');

    // 3. Roster sync (2 players) - wait for a roster with 2 players on both
    const rosterB = await rosterBPromise;
    assert((await rosterA).playerCount === 2, 'A sees 2 players in roster');
    assert(rosterB.playerCount === 2, 'B sees 2 players in roster');
    assert(rosterB.hostId === clientA.id, 'Host id is A in roster');

    // 4. Movement replication A -> B
    // Spawn is (-250, 0, 0); stay inside the server movement-speed envelope
    // (18 u/s, 50 ms tick) so the authoritative validator accepts the update.
    const movedPromise = waitFor(clientB, 'playerMoved', (d) => d && d.id === clientA.id);
    clientA.emit('playerMove', {
        position: { x: -249.5, y: 0, z: 0.5 },
        rotationY: 45,
        currentAnim: 'walk',
        deltaTime: 0.016
    });
    const moved = await movedPromise;
    assert(moved.position && moved.position.x === -249.5 && moved.position.z === 0.5,
        'B receives A movement with correct position');
    assert(moved.rotationY === 45, 'B receives A rotation');

    // 5. Chat broadcast within room
    const chatPromise = waitFor(clientB, 'chatMessage', (d) => d && d.text === 'hello sync');
    clientA.emit('chatMessage', { text: 'hello sync' });
    const chat = await chatPromise;
    assert(chat.senderId === clientA.id, 'Chat sender is A');
    assert(chat.senderName === 'PlayerA', 'Chat sender name is PlayerA');

    // 6. Host migration: A disconnects, B becomes host
    // Capture A's id first: socket.io clears client.id on disconnect, which
    // would make a predicate comparing against clientA.id always fail.
    const departingId = clientA.id;
    const hostPromise = waitFor(clientB, 'newHostAssigned', (d) => d && d.hostId === clientB.id);
    const leftPromise = waitFor(clientB, 'playerLeft', (d) => d && d.id === departingId);
    clientA.disconnect();
    const hostEvt = await hostPromise;
    const leftEvt = await leftPromise;
    assert(hostEvt.hostId === clientB.id, 'B promoted to host after A leaves');
    assert(leftEvt.id === departingId, 'B notified that A left');

    // Verify room still addressable (B still in room)
    clientB.emit('pingCheck', Date.now());
    const pong = await waitFor(clientB, 'pongCheck');
    assert(!!pong, 'B remains connected and responsive after host migration');

    clientB.disconnect();
    await new Promise((r) => setTimeout(r, 300));

    await shutdown();
    console.log('\n=== RESULT ===');
    if (failures === 0) {
        console.log('PASS: all multiplayer sync assertions passed.');
        process.exit(0);
    } else {
        console.error(`FAIL: ${failures} assertion(s) failed.`);
        process.exit(1);
    }
})().catch((err) => {
    console.error('TEST ERROR:', err && err.stack ? err.stack : err);
    try { shutdown(); } catch (e) {}
    process.exit(1);
});

