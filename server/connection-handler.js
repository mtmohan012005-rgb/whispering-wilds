// ============================================================================
// THE WHISPERING WILDS - SOCKET CONNECTION & EVENT HANDLERS
// ============================================================================
//
// Room membership is always derived from socket.currentRoom and re-checked
// against the authoritative room set. Client-supplied room codes on gameplay
// events are deliberately ignored so a client cannot address another room.
// ============================================================================

const Validation = require('./validation');
const rateLimiter = require('./rate-limiter');
const Logger = require('./logger');
const config = require('./config');

const TradeManager = require('./trade-manager');

const fallbackTradeManager = new TradeManager();

function registerSocketHandlers(io, socket, roomManager, playerManager, tradeManager = fallbackTradeManager) {
    let leaving = false;
    // Socket.IO clears socket.id during disconnect; capture the stable id once
    // so leave broadcasts can still identify the departing player.
    const socketId = socket.id;
    const trades = tradeManager || fallbackTradeManager;

    const getActiveRoom = () => {
        const code = socket.currentRoom;
        if (!code) return null;
        const room = roomManager.getRoom(code);
        if (!room || !room.players.has(socket.id)) return null;
        return room;
    };

    const emitJoinFailure = (reason, code, message) => {
        const payload = {
            code,
            reason,
            message: message || reason
        };
        socket.emit('joinRejected', payload);
        if (code === 'ROOM_NOT_FOUND') socket.emit('roomNotFound', payload);
        if (code === 'ROOM_FULL') socket.emit('roomFull', payload);
    };

    const registerPlayerInRoom = (room, name, role) => {
        const player = playerManager.createPlayer(socket.id, name, role, room.code);
        socket.join(room.code);
        socket.currentRoom = room.code;
        return player;
    };

    const emitJoined = (room, player, isHost) => {
        const snapshot = roomManager.getRoomSnapshot(room.code, playerManager);
        const payload = {
            roomCode: room.code,
            playerId: socket.id,
            playerName: player.name,
            isHost: isHost,
            role: isHost ? 'HOST' : 'EXPLORER',
            currentPlayers: snapshot.players,
            maxPlayers: room.maxPlayers,
            worldState: snapshot.worldState
        };
        socket.emit('joinedSuccess', payload);
        io.to(room.code).emit('roomRoster', {
            roomCode: room.code,
            hostId: room.hostId,
            maxPlayers: room.maxPlayers,
            playerCount: snapshot.playerCount,
            players: snapshot.players
        });
        const stalls = trades.getRoomStallsSnapshot(room.code);
        if (stalls.length > 0) {
            socket.emit('stallListingsUpdated', { roomCode: room.code, stalls });
        }
        return payload;
    };

    const worldStatePayload = (room) => ({
        roomCode: room.code,
        worldState: room.worldState.getSnapshot(),
        serverTime: Date.now()
    });

    const broadcastWorldState = (room) => {
        io.to(room.code).emit('worldStateUpdated', worldStatePayload(room));
    };

    const leaveCurrentRoom = () => {
        const code = socket.currentRoom;
        if (!code || leaving) return;
        leaving = true;

        const player = playerManager.removePlayer(socketId);
        const tradeCleanup = trades.removePlayer(code, socketId);
        const leaveRes = roomManager.removePlayer(code, socketId);
        socket.currentRoom = null;
        rateLimiter.reset(socketId);

        if (tradeCleanup && tradeCleanup.cancelledTrades.length > 0) {
            for (const cancelled of tradeCleanup.cancelledTrades) {
                const partnerId = cancelled.proposerId === socketId ? cancelled.targetId : cancelled.proposerId;
                io.to(partnerId).emit('tradeCancelled', {
                    tradeId: cancelled.tradeId,
                    cancelledBy: socketId,
                    reason: 'Trading partner left the room.'
                });
            }
        }

        if (leaveRes) {
            if (leaveRes.disbanded) {
                trades.clearRoom(code);
                Logger.info(`[Room ${code}] Disbanded (0 players remaining).`);
            } else {
                if (tradeCleanup && tradeCleanup.stallsUpdated) {
                    io.to(code).emit('stallListingsUpdated', { roomCode: code, stalls: tradeCleanup.stalls });
                }
                if (leaveRes.newHostId) {
                    const newHost = playerManager.getPlayer(leaveRes.newHostId);
                    if (newHost) {
                        newHost.role = 'HOST';
                        io.to(code).emit('newHostAssigned', {
                            hostId: leaveRes.newHostId,
                            hostName: newHost.name
                        });
                        Logger.info(`[Room ${code}] Host reassigned to: ${newHost.name} (${leaveRes.newHostId})`);
                    }
                }
                io.to(code).emit('playerLeft', { id: socketId });
                const snapshot = roomManager.getRoomSnapshot(code, playerManager);
                if (snapshot) {
                    io.to(code).emit('roomRoster', {
                        roomCode: code,
                        hostId: snapshot.hostId,
                        maxPlayers: snapshot.maxPlayers,
                        playerCount: snapshot.playerCount,
                        players: snapshot.players
                    });
                }
                Logger.info(`[Room ${code}] Player left: ${player ? player.name : socket.id}. Remaining: ${leaveRes.remainingCount}`);
            }
        }

        try {
            socket.leave(code);
        } catch (_) {
            // Socket may already be disconnecting; membership is already removed.
        }
        leaving = false;
    };

    // 1. Create a room. The invite code is always generated by the server.
    socket.on('createRoom', (rawPayload = {}) => {
        const payload = rawPayload && typeof rawPayload === 'object' ? rawPayload : {};
        if (!rateLimiter.check(socket.id, 'room', 5, 10000)) {
            emitJoinFailure('Too many room attempts. Please wait.', 'RATE_LIMITED');
            return;
        }

        leaveCurrentRoom();

        const name = Validation.sanitizePlayerName(payload.playerName);
        const maxPlayers = Validation.clampRoomCapacity(payload.maxPlayers);
        const result = roomManager.createRoom(socket.id, maxPlayers);

        if (!result.success) {
            socket.emit('roomCreationFailed', { reason: result.reason });
            return;
        }

        const player = registerPlayerInRoom(result.room, name, 'HOST');
        const joined = emitJoined(result.room, player, true);
        socket.emit('roomCreated', { roomCode: joined.roomCode });
        Logger.info(`[Room ${joined.roomCode}] Created by ${name}. Max: ${result.room.maxPlayers}`);
    });

    // 2. Join an existing room. Never creates one.
    socket.on('joinRoom', (rawPayload = {}) => {
        const payload = rawPayload && typeof rawPayload === 'object' ? rawPayload : {};
        if (!rateLimiter.check(socket.id, 'room', 5, 10000)) {
            emitJoinFailure('Too many room attempts. Please wait.', 'RATE_LIMITED');
            return;
        }

        const code = Validation.sanitizeRoomCode(payload.roomCode);
        if (!code) {
            emitJoinFailure('Enter a 4 to 6-digit numeric invite code.', 'INVALID_ROOM_CODE');
            return;
        }

        if (socket.currentRoom === code) {
            const existingRoom = roomManager.getRoom(code);
            const existingPlayer = playerManager.getPlayer(socket.id);
            if (existingRoom && existingPlayer) {
                emitJoined(existingRoom, existingPlayer, existingRoom.hostId === socket.id);
                return;
            }
        }

        // Preflight the destination before touching the current membership.
        // A missing or full room must reject the join without evicting the
        // player from a party they already belong to.
        const targetRoom = roomManager.getRoom(code);
        if (!targetRoom) {
            emitJoinFailure('No expedition found with that invite code.', 'ROOM_NOT_FOUND');
            return;
        }
        if (!targetRoom.players.has(socket.id) && targetRoom.players.size >= targetRoom.maxPlayers) {
            emitJoinFailure(
                `Expedition lobby is full (max ${targetRoom.maxPlayers} players).`,
                'ROOM_FULL'
            );
            return;
        }

        // Preflight passed: release the previous room, then let the room
        // manager perform the authoritative capacity check and insertion.
        leaveCurrentRoom();

        const joinRes = roomManager.joinRoom(code, socket.id);
        if (!joinRes.success) {
            emitJoinFailure(joinRes.reason, joinRes.code);
            return;
        }

        const name = Validation.sanitizePlayerName(payload.playerName);
        const isHost = joinRes.room.hostId === socket.id;
        const player = registerPlayerInRoom(joinRes.room, name, isHost ? 'HOST' : 'EXPLORER');
        emitJoined(joinRes.room, player, isHost);

        socket.to(code).emit('playerJoined', player);
        Logger.info(`[Room ${code}] Player joined: ${name} (${player.role}). Active: ${joinRes.room.players.size}/${joinRes.room.maxPlayers}`);
    });

    // 3. Explicit leave (menu / lobby exit).
    socket.on('leaveRoom', () => {
        leaveCurrentRoom();
        socket.emit('leftRoom');
    });

    // 4. Real-Time Transform Sync (Position, Rotation, Animation).
    // The room is authoritative: a client cannot redirect updates by supplying
    // a different roomCode in the payload.
    socket.on('playerMove', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;

        if (!rateLimiter.check(socket.id, 'movement', 40, 1000)) {
            return;
        }

        const update = playerManager.updateTransform(
            socket.id,
            data.position,
            data.rotationY,
            data.currentAnim,
            data.deltaTime
        );

        if (update && !update.error) {
            socket.to(room.code).emit('playerMoved', {
                id: socket.id,
                position: update.player.position,
                rotationY: update.player.rotationY,
                currentAnim: update.player.currentAnim
            });
        }
    });

    // 5. Player Customization Sync (Authoritative <= 5 Limit).
    socket.on('updateCustomization', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;

        const res = playerManager.updateCustomization(socket.id, data.outfit, data.changeCount);
        if (!res.valid) {
            socket.emit('customizationRejected', { reason: res.reason });
            return;
        }

        socket.emit('customizationAccepted', {
            outfit: res.player.outfit,
            remainingChanges: res.remaining
        });

        socket.to(room.code).emit('playerCustomized', {
            id: socket.id,
            outfit: res.player.outfit
        });
    });

    // 6. Stateful Environmental / Puzzle Mechanism Interaction.
    socket.on('interactMechanism', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;

        if (!rateLimiter.check(socket.id, 'mechanism', 10, 1000)) {
            return;
        }

        const result = room.worldState.updateMechanism(data.mechanismId, data.payload || {});
        if (!result.valid) {
            socket.emit('mechanismRejected', { reason: result.reason });
            return;
        }

        io.to(room.code).emit('mechanismUpdated', {
            mechanismId: data.mechanismId,
            state: result.state
        });
    });

    // 6b. Authoritative co-op world clock, weather and shared living-world state.
    // The server owns the clock; only the current host may deliberately move it
    // (sleep, camp rest, fast-travel). Every mutation is broadcast to the room so
    // a late joiner and a host-migrated client converge on the same world.
    socket.on('requestWorldState', () => {
        const room = getActiveRoom();
        if (!room) return;
        room.worldState.tick();
        socket.emit('worldStateUpdated', worldStatePayload(room));
    });

    socket.on('setWorldTime', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;
        const payload = data && typeof data === 'object' ? data : {};
        if (!rateLimiter.check(socket.id, 'world', 10, 10000)) {
            socket.emit('worldStateRejected', { reason: 'Too many world updates. Please wait.' });
            return;
        }
        if (room.hostId !== socket.id) {
            socket.emit('worldStateRejected', { reason: 'Only the expedition host can change the shared clock.' });
            return;
        }

        const result = room.worldState.setTimeOfDayMinutes(payload.minutes);
        if (!result.valid) {
            socket.emit('worldStateRejected', { reason: result.reason });
            return;
        }
        broadcastWorldState(room);
    });

    socket.on('setWorldWeather', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;
        const payload = data && typeof data === 'object' ? data : {};
        if (!rateLimiter.check(socket.id, 'world', 10, 10000)) {
            socket.emit('worldStateRejected', { reason: 'Too many world updates. Please wait.' });
            return;
        }
        if (room.hostId !== socket.id) {
            socket.emit('worldStateRejected', { reason: 'Only the expedition host can change the shared weather.' });
            return;
        }

        const result = room.worldState.setWeather(payload.weather);
        if (!result.valid) {
            socket.emit('worldStateRejected', { reason: result.reason });
            return;
        }
        broadcastWorldState(room);
    });

    // 7. Rate-Limited Chat Broadcast.
    socket.on('chatMessage', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;

        if (!rateLimiter.check(socket.id, 'chat', 5, 10000)) {
            socket.emit('rateLimited', { message: 'Chat rate limit reached. Please wait.' });
            return;
        }

        const player = playerManager.getPlayer(socket.id);
        const name = player ? player.name : 'Explorer';
        const text = Validation.sanitizeChatText(data.text, 160);

        if (text.length > 0) {
            io.to(room.code).emit('chatMessage', {
                senderId: socket.id,
                senderName: name,
                text: text,
                timestamp: Date.now()
            });
        }
    });

    // 8. Telemetry Ping/Pong.
    socket.on('pingCheck', (clientTime) => {
        socket.emit('pongCheck', {
            clientTime: clientTime,
            serverTime: Date.now()
        });
    });

    // 8b. Player-to-Player Trading & Santhai Co-op Stall Listings (Room-Authoritative).
    socket.on('proposeTrade', (data = {}) => {
        const room = getActiveRoom();
        if (!room) {
            socket.emit('tradeRejected', { reason: 'Join an expedition room before trading.' });
            return;
        }
        if (!rateLimiter.check(socket.id, 'trade', 10, 10000)) {
            socket.emit('tradeRejected', { reason: 'Too many trade requests. Please wait.' });
            return;
        }

        const targetId = typeof data.targetId === 'string' ? data.targetId.trim() : '';
        if (!targetId || !room.players.has(targetId)) {
            socket.emit('tradeRejected', { reason: 'Target explorer is not in your room.' });
            return;
        }

        const proposer = playerManager.getPlayer(socket.id);
        const target = playerManager.getPlayer(targetId);
        const res = trades.proposeTrade(
            room.code,
            socket.id,
            proposer ? proposer.name : 'Explorer',
            targetId,
            target ? target.name : 'Explorer',
            data.items,
            data.coins
        );

        if (!res.valid) {
            socket.emit('tradeRejected', { reason: res.reason });
            return;
        }

        io.to(socket.id).emit('tradeProposed', res.trade);
        io.to(targetId).emit('tradeProposed', res.trade);
    });

    socket.on('respondTrade', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;
        if (!rateLimiter.check(socket.id, 'trade', 15, 10000)) return;

        const tradeId = typeof data.tradeId === 'string' ? data.tradeId : '';
        const accept = !!data.accept;
        const res = trades.respondTrade(room.code, tradeId, socket.id, accept);
        if (!res.valid) {
            socket.emit('tradeRejected', { tradeId, reason: res.reason });
            return;
        }

        if (res.declined) {
            io.to(res.trade.proposerId).emit('tradeCancelled', {
                tradeId: res.trade.tradeId,
                cancelledBy: socket.id,
                reason: 'Trade offer declined.'
            });
            io.to(res.trade.targetId).emit('tradeCancelled', {
                tradeId: res.trade.tradeId,
                cancelledBy: socket.id,
                reason: 'Trade offer declined.'
            });
            return;
        }

        io.to(res.trade.proposerId).emit('tradeUpdated', res.trade);
        io.to(res.trade.targetId).emit('tradeUpdated', res.trade);
    });

    socket.on('updateTradeOffer', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;
        if (!rateLimiter.check(socket.id, 'trade', 20, 10000)) return;

        const tradeId = typeof data.tradeId === 'string' ? data.tradeId : '';
        const res = trades.updateOffer(room.code, tradeId, socket.id, data.items, data.coins);
        if (!res.valid) {
            socket.emit('tradeRejected', { tradeId, reason: res.reason });
            return;
        }

        io.to(res.trade.proposerId).emit('tradeUpdated', res.trade);
        io.to(res.trade.targetId).emit('tradeUpdated', res.trade);
    });

    socket.on('confirmTrade', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;
        if (!rateLimiter.check(socket.id, 'trade', 15, 10000)) return;

        const tradeId = typeof data.tradeId === 'string' ? data.tradeId : '';
        const res = trades.confirmTrade(room.code, tradeId, socket.id);
        if (!res.valid) {
            socket.emit('tradeRejected', { tradeId, reason: res.reason });
            return;
        }

        if (res.completed) {
            io.to(res.trade.proposerId).emit('tradeCompleted', res.trade);
            io.to(res.trade.targetId).emit('tradeCompleted', res.trade);
        } else {
            io.to(res.trade.proposerId).emit('tradeUpdated', res.trade);
            io.to(res.trade.targetId).emit('tradeUpdated', res.trade);
        }
    });

    socket.on('cancelTrade', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;

        const tradeId = typeof data.tradeId === 'string' ? data.tradeId : '';
        const res = trades.cancelTrade(room.code, tradeId, socket.id, 'Trade cancelled by participant.');
        if (!res.valid) return;

        io.to(res.trade.proposerId).emit('tradeCancelled', {
            tradeId: res.trade.tradeId,
            cancelledBy: socket.id,
            reason: res.reason
        });
        io.to(res.trade.targetId).emit('tradeCancelled', {
            tradeId: res.trade.tradeId,
            cancelledBy: socket.id,
            reason: res.reason
        });
    });

    socket.on('publishStallListing', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;
        if (!rateLimiter.check(socket.id, 'trade', 15, 10000)) return;

        const player = playerManager.getPlayer(socket.id);
        const res = trades.publishStallListing(
            room.code,
            socket.id,
            player ? player.name : 'Merchant',
            data.shopName,
            data.shopTier,
            data.slots
        );

        if (!res.valid) {
            socket.emit('tradeRejected', { reason: res.reason });
            return;
        }

        io.to(room.code).emit('stallListingsUpdated', {
            roomCode: room.code,
            stalls: res.stalls
        });
    });

    socket.on('buyFromPlayerStall', (data = {}) => {
        const room = getActiveRoom();
        if (!room) return;
        if (!rateLimiter.check(socket.id, 'trade', 15, 10000)) return;

        const sellerId = typeof data.sellerId === 'string' ? data.sellerId.trim() : '';
        if (!sellerId || !room.players.has(sellerId)) {
            socket.emit('tradeRejected', { reason: 'Seller is not connected to this room.' });
            return;
        }

        const buyer = playerManager.getPlayer(socket.id);
        const res = trades.buyFromPlayerStall(
            room.code,
            socket.id,
            buyer ? buyer.name : 'Explorer',
            sellerId,
            data.itemId,
            data.quantity,
            data.offeredTotalCoins
        );

        if (!res.valid) {
            socket.emit('tradeRejected', { reason: res.reason });
            return;
        }

        io.to(socket.id).emit('stallPurchaseCompleted', res.receipt);
        io.to(sellerId).emit('stallPurchaseCompleted', res.receipt);
        io.to(room.code).emit('stallListingsUpdated', {
            roomCode: room.code,
            stalls: res.stalls
        });
    });

    // 9. Disconnect & Host Reassignment.
    socket.on('disconnecting', leaveCurrentRoom);
    socket.on('disconnect', () => {
        if (socket.currentRoom) leaveCurrentRoom();
    });
}

module.exports = { registerSocketHandlers };
