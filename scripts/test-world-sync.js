// ============================================================================
// THE WHISPERING WILDS - PHASE 5 CO-OP LIVING-WORLD SYNC TEST
// ============================================================================
// Verifies the room-authoritative world clock, deterministic weather rotation,
// late-joiner snapshots, host-only world mutations, non-host rejection and
// host-migration handoff.
//
// The deterministic clock/weather behaviour is unit-tested directly against
// RoomWorldState with simulated timestamps so the suite never sleeps for real
// in-game hours. The transport behaviour is exercised with two Socket.IO
// clients against an in-process server.
//
// Run: node scripts/test-world-sync.js
// Exit code 0 = all assertions passed, 1 = failure.
// ============================================================================

process.env.NODE_ENV = 'development';
process.env.PORT = '3005';
process.env.CORS_ORIGIN = 'http://localhost:3005,http://127.0.0.1:3005';
process.env.WORLD_SYNC_INTERVAL_MS = '400';

const RoomWorldState = require('../server/world-state');
const { start, shutdown } = require('../server/server');
const { io } = require('socket.io-client');

const PORT = 3005;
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

function worldFrom(event) {
    return event && event.worldState;
}

// ---------------------------------------------------------------------------
// 1. Deterministic RoomWorldState unit coverage
// ---------------------------------------------------------------------------
function testDeterministicWorldState() {
    console.log('\n--- RoomWorldState deterministic clock & weather ---');

    const world = new RoomWorldState('1234', 12345);
    const initial = world.getSnapshot();
    assert(initial.timeOfDayMinutes === 360, 'Expedition starts at 06:00');
    assert(initial.worldDay === 1, 'Expedition starts on day 1');
    assert(initial.weather === 'clear', 'Expedition starts clear');
    assert(initial.revision === 0, 'Initial revision is 0');
    assert(initial.mechanisms && initial.mechanisms.waterwheel, 'Mechanisms are present in snapshot');
    assert(Array.isArray(initial.unlockedRegions) && initial.unlockedRegions.includes('chennai'),
        'Chennai is unlocked at start');

    // Advance 61 real seconds => 61 in-game minutes at the default rate.
    const t0 = world.lastTickAt;
    const ticked = world.tick(t0 + 61_000);
    const afterMinute = world.getSnapshot();
    assert(ticked === true, 'tick() reports an advance');
    assert(Math.abs(afterMinute.timeOfDayMinutes - 421) < 0.01, 'tick advances 1 in-game minute per real second');
    assert(afterMinute.revision > initial.revision, 'tick bumps the revision');

    // Ignoring an out-of-order or zero-elapsed timestamp must not rewind the clock.
    const before = world.getSnapshot().timeOfDayMinutes;
    assert(world.tick(world.lastTickAt) === false, 'tick with zero elapsed is a no-op');
    assert(world.getSnapshot().timeOfDayMinutes === before, 'no-op tick leaves time untouched');

    // Day rollover.
    world.setTimeOfDayMinutes(1430);
    const preRoll = world.lastTickAt;
    world.tick(preRoll + 20_000);
    const rolled = world.getSnapshot();
    assert(rolled.worldDay === 2, 'clock crosses midnight into day 2');
    assert(Math.abs(rolled.timeOfDayMinutes - 10) < 0.01, 'post-midnight time wraps to 00:10');

    // Host clock overrides normalise any finite input into a single day.
    const wrapped = world.setTimeOfDayMinutes(1500);
    assert(wrapped.valid === true && wrapped.timeOfDayMinutes === 60, '1500 minutes normalises to 01:00');
    const negative = world.setTimeOfDayMinutes(-60);
    assert(negative.valid === true && negative.timeOfDayMinutes === 1380, '-60 minutes normalises to 23:00');
    assert(world.setTimeOfDayMinutes('not-a-number').valid === false, 'non-numeric world time is rejected');
    assert(world.setTimeOfDayMinutes(NaN).valid === false, 'NaN world time is rejected');

    // Deterministic weather rotation.
    const weatherWorld = new RoomWorldState('5678', 12345);
    const cycle0 = weatherWorld.getWeatherCycle();
    assert(weatherWorld.pickWeatherForCycle(cycle0) === weatherWorld.pickWeatherForCycle(cycle0),
        'weather selection is deterministic for a cycle');
    assert(weatherWorld.getWeatherCycle() === 1, 'weather cycle derives from elapsed world minutes');
    weatherWorld.setTimeOfDayMinutes(239);
    const preCycle = weatherWorld.lastTickAt;
    weatherWorld.tick(preCycle + 61_000);
    assert(weatherWorld.getWeatherCycle() === 1, 'weather cycle advances after four in-game hours');
    assert(weatherWorld.getSnapshot().weather === weatherWorld.pickWeatherForCycle(1),
        'tick applies the deterministic weather for the new cycle');

    // Weather allowlist.
    assert(world.setWeather('mist').valid === true, 'known weather is accepted');
    assert(world.setWeather('MIST').valid === true, 'weather ids are normalised case-insensitively');
    assert(world.getSnapshot().weather === 'mist', 'weather is stored in canonical lowercase');
    assert(world.setWeather('snow').valid === false, 'unknown weather is rejected');
    assert(world.setWeather(null).valid === false, 'null weather is rejected');
    assert(world.getSnapshot().weather === 'mist', 'rejected weather does not mutate state');

    // Region and quest sanitising.
    assert(world.unlockRegion('madurai') === true, 'valid region unlocks');
    assert(world.unlockRegion('madurai') === false, 'duplicate region is idempotent');
    assert(world.unlockRegion('../etc/passwd') === false, 'path-like region id is rejected');
    world.setTimeOfDayMinutes(360);
    assert(world.completeQuest('temple.folklore.01') === true, 'valid quest completion records');
    assert(world.completeQuest('temple.folklore.01') === false, 'duplicate quest completion is idempotent');
    assert(world.completeQuest('   ') === false, 'blank quest id is rejected');
}

// ---------------------------------------------------------------------------
// 2. Two-client transport coverage
// ---------------------------------------------------------------------------
(async () => {
    console.log('=== Phase 5 Co-op World Sync Test ===');

    testDeterministicWorldState();

    console.log('\n--- Two-client authoritative world transport ---');
    await start(PORT);
    console.log(`Server started on ${PORT}`);

    const clientA = connectClient();
    const clientB = connectClient();

    await Promise.all([
        waitFor(clientA, 'connect'),
        waitFor(clientB, 'connect')
    ]);

    // Host creates the expedition.
    clientA.emit('createRoom', { playerName: 'HostA', maxPlayers: 5 });
    const [created, joinedA] = await Promise.all([
        waitFor(clientA, 'roomCreated'),
        waitFor(clientA, 'joinedSuccess')
    ]);
    const roomCode = created.roomCode;
    assert(!!roomCode, 'Host created a room');

    const hostWorld = worldFrom(joinedA);
    assert(!!hostWorld, 'Host joinedSuccess carries worldState');
    assert(hostWorld.timeOfDayMinutes === 360, 'Host snapshot starts at 06:00');
    assert(hostWorld.weather === 'clear', 'Host snapshot starts clear');
    assert(typeof hostWorld.revision === 'number', 'Host snapshot carries a revision');
    assert(hostWorld.mechanisms && hostWorld.mechanisms.temple_folklore,
        'Host snapshot carries shared mechanism state');

    // Late joiner receives the same authoritative snapshot.
    clientB.emit('joinRoom', { roomCode: roomCode, playerName: 'ExplorerB' });
    const joinedB = await waitFor(clientB, 'joinedSuccess', (d) => d && d.roomCode === roomCode);
    const joinerWorld = worldFrom(joinedB);
    assert(!!joinerWorld, 'Late joiner joinedSuccess carries worldState');
    assert(joinerWorld.timeOfDayMinutes === hostWorld.timeOfDayMinutes,
        'Late joiner receives the host clock');
    assert(joinerWorld.weather === hostWorld.weather,
        'Late joiner receives the host weather');

    // Host moves the shared clock; both clients must converge.
    const clockA = waitFor(clientA, 'worldStateUpdated', (d) => worldFrom(d) && worldFrom(d).timeOfDayMinutes === 1200);
    const clockB = waitFor(clientB, 'worldStateUpdated', (d) => worldFrom(d) && worldFrom(d).timeOfDayMinutes === 1200);
    clientA.emit('setWorldTime', { minutes: 1200 });
    const [clockEventA, clockEventB] = await Promise.all([clockA, clockB]);
    assert(clockEventA.worldState.timeOfDayMinutes === 1200, 'Host applies 20:00');
    assert(clockEventB.worldState.timeOfDayMinutes === 1200, 'Client receives 20:00');
    assert(clockEventA.worldState.revision === clockEventB.worldState.revision,
        'Both clients share one authoritative revision');
    assert(clockEventA.worldState.revision > hostWorld.revision, 'Clock mutation bumps the revision');

    // Host changes weather; both clients must converge.
    const weatherA = waitFor(clientA, 'worldStateUpdated', (d) => worldFrom(d) && worldFrom(d).weather === 'heavy_rain');
    const weatherB = waitFor(clientB, 'worldStateUpdated', (d) => worldFrom(d) && worldFrom(d).weather === 'heavy_rain');
    clientA.emit('setWorldWeather', { weather: 'heavy_rain' });
    const [weatherEventA, weatherEventB] = await Promise.all([weatherA, weatherB]);
    assert(weatherEventA.worldState.weather === 'heavy_rain', 'Host applies heavy rain');
    assert(weatherEventB.worldState.weather === 'heavy_rain', 'Client receives heavy rain');

    // Invalid host weather is rejected without corrupting state.
    const rejectedWeather = waitFor(clientA, 'worldStateRejected', (d) => d && /weather/i.test(d.reason || ''));
    clientA.emit('setWorldWeather', { weather: 'snowstorm' });
    await rejectedWeather;
    assert(true, 'Host invalid weather is rejected');
    assert((await waitFor(clientA, 'worldStateUpdated', (d) => worldFrom(d))).worldState.weather === 'heavy_rain',
        'Rejected weather leaves the shared weather untouched');

    // Non-host cannot move the shared clock.
    const nonHostRejected = waitFor(clientB, 'worldStateRejected', (d) => d && /host/i.test(d.reason || ''));
    let clientSawForbiddenTime = false;
    const forbiddenWatcher = (d) => {
        const world = worldFrom(d);
        if (world && Math.abs(world.timeOfDayMinutes - 60) < 0.001) clientSawForbiddenTime = true;
    };
    clientB.on('worldStateUpdated', forbiddenWatcher);
    clientB.emit('setWorldTime', { minutes: 60 });
    await nonHostRejected;
    await new Promise((r) => setTimeout(r, 700));
    clientB.off('worldStateUpdated', forbiddenWatcher);
    assert(clientSawForbiddenTime === false, 'Non-host clock change never reaches the room');
    assert(true, 'Non-host clock change is rejected with a host-only reason');

    // Explicit state request returns the current snapshot.
    const requested = waitFor(clientB, 'worldStateUpdated', (d) => worldFrom(d) && worldFrom(d).weather === 'heavy_rain');
    clientB.emit('requestWorldState');
    const requestedEvent = await requested;
    assert(!!requestedEvent.worldState, 'requestWorldState returns a snapshot');
    assert(Math.abs(requestedEvent.worldState.timeOfDayMinutes - 1200) <= 30,
        'requestWorldState reflects the authoritative clock');

    // Host migration: B becomes host and can drive the world.
    const promoted = waitFor(clientB, 'newHostAssigned', (d) => d && d.hostId === clientB.id);
    clientA.disconnect();
    await promoted;
    assert(true, 'Explorer B is promoted to host');

    const migratedWeather = waitFor(clientB, 'worldStateUpdated', (d) => worldFrom(d) && worldFrom(d).weather === 'mist');
    clientB.emit('setWorldWeather', { weather: 'mist' });
    const migratedEvent = await migratedWeather;
    assert(migratedEvent.worldState.weather === 'mist', 'Promoted host can change shared weather');

    clientB.disconnect();
    await new Promise((r) => setTimeout(r, 300));

    await shutdown();
    console.log('\n=== RESULT ===');
    if (failures === 0) {
        console.log('PASS: all co-op world sync assertions passed.');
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
