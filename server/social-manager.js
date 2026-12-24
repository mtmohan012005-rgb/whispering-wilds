// ============================================================================
// THE WHISPERING WILDS - PHASE 5 SOCIAL, FRIENDS, GROUPS & NEARBY CHAT MANAGER
// ============================================================================

const Validation = require('./validation');

const MAX_GROUP_SIZE = 5;
const DEFAULT_NEARBY_RADIUS = 25;

function normalizeHandle(raw) {
    if (typeof raw !== 'string') return '';
    return Validation.sanitizePlayerName(raw).trim().toLowerCase();
}

function normalizeRegion(raw) {
    if (typeof raw !== 'string') return 'chennai';
    const clean = raw.trim().toLowerCase().replace(/[^a-z0-9_]/g, '');
    if (clean === 'delta') return 'thanjavur';
    return clean.length > 0 ? clean.slice(0, 32) : 'chennai';
}

class SocialManager {
    constructor() {
        // socketId -> { socketId, handle, displayName, accountId, roomCode, regionId }
        this.identities = new Map();
        // handle -> Set<socketId>
        this.socketsByHandle = new Map();
        // handle -> Map<friendHandle, { handle, displayName, since }>
        this.friendsByHandle = new Map();
        // targetHandle -> Map<requesterHandle, { fromHandle, fromName, createdAt }>
        this.pendingRequestsByTarget = new Map();
        // groupId -> { groupId, name, leaderId, regionId, objective, createdAt, members: Map<socketId, { id, name, handle, ready, regionId }> }
        this.groups = new Map();
        // socketId -> groupId
        this.socketGroup = new Map();
        // targetSocketId -> Map<groupId, { groupId, groupName, fromId, fromName, targetRegionId, objective, createdAt }>
        this.pendingGroupInvites = new Map();
        this.groupCounter = 1;
    }

    registerPresence(socketId, displayName, accountId = null, roomCode = null, regionId = 'chennai') {
        if (!socketId) return null;
        const cleanName = Validation.sanitizePlayerName(displayName);
        const handle = normalizeHandle(cleanName);
        const region = normalizeRegion(regionId);

        const prev = this.identities.get(socketId);
        if (prev && prev.handle !== handle) {
            const oldSet = this.socketsByHandle.get(prev.handle);
            if (oldSet) {
                oldSet.delete(socketId);
                if (oldSet.size === 0) this.socketsByHandle.delete(prev.handle);
            }
        }

        const record = {
            socketId,
            handle,
            displayName: cleanName,
            accountId: accountId || null,
            roomCode: roomCode || null,
            regionId: region
        };
        this.identities.set(socketId, record);

        let set = this.socketsByHandle.get(handle);
        if (!set) {
            set = new Set();
            this.socketsByHandle.set(handle, set);
        }
        set.add(socketId);

        // Keep existing group member metadata fresh
        const groupId = this.socketGroup.get(socketId);
        if (groupId && this.groups.has(groupId)) {
            const member = this.groups.get(groupId).members.get(socketId);
            if (member) {
                member.name = cleanName;
                member.handle = handle;
                member.regionId = region;
            }
        }

        return record;
    }

    updatePresenceRoomAndRegion(socketId, roomCode, regionId) {
        const record = this.identities.get(socketId);
        if (!record) return null;
        if (roomCode !== undefined) record.roomCode = roomCode;
        if (regionId !== undefined) record.regionId = normalizeRegion(regionId);

        const groupId = this.socketGroup.get(socketId);
        if (groupId && this.groups.has(groupId)) {
            const member = this.groups.get(groupId).members.get(socketId);
            if (member && regionId !== undefined) {
                member.regionId = record.regionId;
            }
        }
        return record;
    }

    unregisterPresence(socketId) {
        const prev = this.identities.get(socketId);
        if (prev) {
            const set = this.socketsByHandle.get(prev.handle);
            if (set) {
                set.delete(socketId);
                if (set.size === 0) this.socketsByHandle.delete(prev.handle);
            }
            this.identities.delete(socketId);
        }
        this.pendingGroupInvites.delete(socketId);
        const groupLeave = this.leaveGroup(socketId);
        return { identity: prev || null, groupLeave };
    }

    getIdentity(socketId) {
        return this.identities.get(socketId) || null;
    }

    getOnlineSocketIdsForHandle(handle) {
        const key = normalizeHandle(handle);
        const set = this.socketsByHandle.get(key);
        return set ? Array.from(set) : [];
    }

    // ------------------------------------------------------------------------
    // Spatial & Channel Chat Routing
    // ------------------------------------------------------------------------

    filterNearbyRecipients(room, playerManager, senderSocketId, radius = DEFAULT_NEARBY_RADIUS) {
        if (!room || !room.players || !playerManager) return [];
        const sender = playerManager.getPlayer(senderSocketId);
        if (!sender) return [];

        const senderRegion = normalizeRegion(sender.regionId);
        const maxDistSq = Math.max(1, Number(radius) || DEFAULT_NEARBY_RADIUS) ** 2;
        const recipients = [];

        for (const sId of room.players) {
            if (sId === senderSocketId) {
                recipients.push(sId);
                continue;
            }
            const peer = playerManager.getPlayer(sId);
            if (!peer) continue;
            if (normalizeRegion(peer.regionId) !== senderRegion) continue;

            const dx = (Number(peer.position?.x) || 0) - (Number(sender.position?.x) || 0);
            const dy = (Number(peer.position?.y) || 0) - (Number(sender.position?.y) || 0);
            const dz = (Number(peer.position?.z) || 0) - (Number(sender.position?.z) || 0);
            if ((dx * dx + dy * dy + dz * dz) <= maxDistSq) {
                recipients.push(sId);
            }
        }
        return recipients;
    }

    // ------------------------------------------------------------------------
    // Friends Lifecycle
    // ------------------------------------------------------------------------

    sendFriendRequest(fromSocketId, targetNameOrSocketId, playerManager) {
        const sender = this.identities.get(fromSocketId);
        if (!sender) {
            return { valid: false, reason: 'Identify your explorer name before adding friends.' };
        }

        let targetHandle = '';
        let targetDisplayName = '';

        // Allow passing either an online socket ID or explorer name/handle
        const directTarget = this.identities.get(targetNameOrSocketId) || playerManager?.getPlayer(targetNameOrSocketId);
        if (directTarget) {
            targetDisplayName = directTarget.displayName || directTarget.name;
            targetHandle = normalizeHandle(targetDisplayName);
        } else {
            targetDisplayName = Validation.sanitizePlayerName(targetNameOrSocketId);
            targetHandle = normalizeHandle(targetNameOrSocketId);
        }

        if (!targetHandle || targetHandle.length < 2) {
            return { valid: false, reason: 'Enter a valid explorer name to add as a friend.' };
        }
        if (targetHandle === sender.handle) {
            return { valid: false, reason: 'You cannot send a friend request to yourself.' };
        }

        const existingFriends = this.friendsByHandle.get(sender.handle);
        if (existingFriends && existingFriends.has(targetHandle)) {
            return { valid: false, reason: `${targetDisplayName} is already on your friends list.` };
        }

        // Auto-accept if mutual incoming request already awaits us
        const myIncoming = this.pendingRequestsByTarget.get(sender.handle);
        if (myIncoming && myIncoming.has(targetHandle)) {
            return this.respondFriendRequest(fromSocketId, targetHandle, true);
        }

        let targetPending = this.pendingRequestsByTarget.get(targetHandle);
        if (!targetPending) {
            targetPending = new Map();
            this.pendingRequestsByTarget.set(targetHandle, targetPending);
        }
        if (targetPending.has(sender.handle)) {
            return { valid: false, reason: `Friend request already sent to ${targetDisplayName}.` };
        }

        const req = {
            fromHandle: sender.handle,
            fromName: sender.displayName,
            toHandle: targetHandle,
            toName: targetDisplayName,
            createdAt: Date.now()
        };
        targetPending.set(sender.handle, req);

        return {
            valid: true,
            status: 'pending',
            request: req,
            fromSockets: this.getOnlineSocketIdsForHandle(sender.handle),
            toSockets: this.getOnlineSocketIdsForHandle(targetHandle)
        };
    }

    respondFriendRequest(socketId, requesterNameOrHandle, accept) {
        const responder = this.identities.get(socketId);
        if (!responder) {
            return { valid: false, reason: 'Identity required.' };
        }

        const reqHandle = normalizeHandle(requesterNameOrHandle);
        const pendingMap = this.pendingRequestsByTarget.get(responder.handle);
        if (!pendingMap || !pendingMap.has(reqHandle)) {
            return { valid: false, reason: 'No pending friend request from that explorer.' };
        }

        const request = pendingMap.get(reqHandle);
        pendingMap.delete(reqHandle);

        if (!accept) {
            return {
                valid: true,
                accepted: false,
                request,
                requesterSockets: this.getOnlineSocketIdsForHandle(reqHandle),
                responderSockets: this.getOnlineSocketIdsForHandle(responder.handle)
            };
        }

        this._linkFriends(responder.handle, responder.displayName, request.fromHandle, request.fromName);

        return {
            valid: true,
            accepted: true,
            request,
            requesterSockets: this.getOnlineSocketIdsForHandle(request.fromHandle),
            responderSockets: this.getOnlineSocketIdsForHandle(responder.handle)
        };
    }

    removeFriend(socketId, targetNameOrHandle) {
        const sender = this.identities.get(socketId);
        if (!sender) return { valid: false, reason: 'Identity required.' };

        const targetHandle = normalizeHandle(targetNameOrHandle);
        const mapA = this.friendsByHandle.get(sender.handle);
        const mapB = this.friendsByHandle.get(targetHandle);
        const removed = Boolean((mapA && mapA.delete(targetHandle)) || (mapB && mapB.delete(sender.handle)));
        if (!removed) {
            return { valid: false, reason: 'Explorer is not on your friends list.' };
        }

        return {
            valid: true,
            targetHandle,
            senderSockets: this.getOnlineSocketIdsForHandle(sender.handle),
            targetSockets: this.getOnlineSocketIdsForHandle(targetHandle)
        };
    }

    areFriends(handleA, handleB) {
        const a = normalizeHandle(handleA);
        const b = normalizeHandle(handleB);
        const mapA = this.friendsByHandle.get(a);
        return Boolean(mapA && mapA.has(b));
    }

    getFriendSnapshotForSocket(socketId, playerManager) {
        const identity = this.identities.get(socketId);
        if (!identity) {
            return { friends: [], pendingIncoming: [], pendingOutgoing: [] };
        }

        const friendsMap = this.friendsByHandle.get(identity.handle);
        const friends = [];
        if (friendsMap) {
            for (const entry of friendsMap.values()) {
                const onlineIds = this.getOnlineSocketIdsForHandle(entry.handle);
                const firstOnlineId = onlineIds.length > 0 ? onlineIds[0] : null;
                const firstIdentity = firstOnlineId ? this.identities.get(firstOnlineId) : null;
                const livePlayer = firstOnlineId && playerManager ? playerManager.getPlayer(firstOnlineId) : null;
                friends.push({
                    handle: entry.handle,
                    displayName: firstIdentity ? firstIdentity.displayName : entry.displayName,
                    online: onlineIds.length > 0,
                    socketId: firstOnlineId || '',
                    roomCode: (livePlayer && livePlayer.roomCode) || (firstIdentity && firstIdentity.roomCode) || '',
                    regionId: (livePlayer && livePlayer.regionId) || (firstIdentity && firstIdentity.regionId) || 'chennai',
                    since: entry.since
                });
            }
        }

        const incomingMap = this.pendingRequestsByTarget.get(identity.handle);
        const pendingIncoming = incomingMap ? Array.from(incomingMap.values()) : [];

        const pendingOutgoing = [];
        for (const [targetHandle, reqMap] of this.pendingRequestsByTarget.entries()) {
            if (reqMap.has(identity.handle)) {
                pendingOutgoing.push(reqMap.get(identity.handle));
            }
        }

        return { friends, pendingIncoming, pendingOutgoing };
    }

    _linkFriends(handleA, nameA, handleB, nameB) {
        let mapA = this.friendsByHandle.get(handleA);
        if (!mapA) {
            mapA = new Map();
            this.friendsByHandle.set(handleA, mapA);
        }
        let mapB = this.friendsByHandle.get(handleB);
        if (!mapB) {
            mapB = new Map();
            this.friendsByHandle.set(handleB, mapB);
        }
        const since = Date.now();
        mapA.set(handleB, { handle: handleB, displayName: nameB || handleB, since });
        mapB.set(handleA, { handle: handleA, displayName: nameA || handleA, since });
    }

    // ------------------------------------------------------------------------
    // Expedition Groups / Parties (Max 5)
    // ------------------------------------------------------------------------

    createGroup(socketId, playerName, groupName, regionId = 'chennai', objective = '') {
        if (this.socketGroup.has(socketId)) {
            return { valid: false, reason: 'Leave your current expedition group first.' };
        }

        const identity = this.identities.get(socketId);
        const cleanPlayerName = Validation.sanitizePlayerName(playerName || identity?.displayName);
        const cleanGroupName = Validation.sanitizeChatText(groupName || `${cleanPlayerName}'s Party`, 36) || `${cleanPlayerName}'s Party`;
        const cleanObjective = Validation.sanitizeChatText(objective || 'Explore Tamil Nadu together', 80);
        const cleanRegion = normalizeRegion(regionId || identity?.regionId);

        const groupId = `GRP_${this.groupCounter++}`;
        const members = new Map();
        members.set(socketId, {
            id: socketId,
            name: cleanPlayerName,
            handle: normalizeHandle(cleanPlayerName),
            ready: true,
            regionId: cleanRegion
        });

        const group = {
            groupId,
            name: cleanGroupName,
            leaderId: socketId,
            targetRegionId: cleanRegion,
            objective: cleanObjective,
            createdAt: Date.now(),
            members
        };

        this.groups.set(groupId, group);
        this.socketGroup.set(socketId, groupId);
        return { valid: true, group: this.serializeGroup(group) };
    }

    inviteToGroup(fromSocketId, targetSocketOrName) {
        const groupId = this.socketGroup.get(fromSocketId);
        const group = groupId ? this.groups.get(groupId) : null;
        if (!group) {
            return { valid: false, reason: 'Create an expedition group before sending invites.' };
        }
        if (group.leaderId !== fromSocketId) {
            return { valid: false, reason: 'Only the group leader can invite explorers.' };
        }
        if (group.members.size >= MAX_GROUP_SIZE) {
            return { valid: false, reason: `Expedition group is full (max ${MAX_GROUP_SIZE}).` };
        }

        let targetSocketId = null;
        if (this.identities.has(targetSocketOrName)) {
            targetSocketId = targetSocketOrName;
        } else {
            const online = this.getOnlineSocketIdsForHandle(targetSocketOrName);
            if (online.length > 0) targetSocketId = online[0];
        }

        if (!targetSocketId) {
            return { valid: false, reason: 'Target explorer is not online right now.' };
        }
        if (targetSocketId === fromSocketId || group.members.has(targetSocketId)) {
            return { valid: false, reason: 'That explorer is already in your group.' };
        }
        if (this.socketGroup.has(targetSocketId)) {
            return { valid: false, reason: 'That explorer is already in another group.' };
        }

        const leader = group.members.get(fromSocketId);
        const invite = {
            groupId: group.groupId,
            groupName: group.name,
            fromId: fromSocketId,
            fromName: leader ? leader.name : 'Leader',
            targetRegionId: group.targetRegionId,
            objective: group.objective,
            createdAt: Date.now()
        };

        let targetInvites = this.pendingGroupInvites.get(targetSocketId);
        if (!targetInvites) {
            targetInvites = new Map();
            this.pendingGroupInvites.set(targetSocketId, targetInvites);
        }
        targetInvites.set(group.groupId, invite);

        return { valid: true, targetSocketId, invite };
    }

    respondGroupInvite(socketId, groupId, accept, playerName = '') {
        const invites = this.pendingGroupInvites.get(socketId);
        if (!invites || !invites.has(groupId)) {
            return { valid: false, reason: 'Group invitation not found or expired.' };
        }

        const invite = invites.get(groupId);
        invites.delete(groupId);

        if (!accept) {
            return { valid: true, accepted: false, invite };
        }

        if (this.socketGroup.has(socketId)) {
            return { valid: false, reason: 'Leave your current group before joining another.' };
        }

        const group = this.groups.get(groupId);
        if (!group) {
            return { valid: false, reason: 'That expedition group no longer exists.' };
        }
        if (group.members.size >= MAX_GROUP_SIZE) {
            return { valid: false, reason: `Expedition group is full (max ${MAX_GROUP_SIZE}).` };
        }

        const identity = this.identities.get(socketId);
        const cleanName = Validation.sanitizePlayerName(playerName || identity?.displayName);
        group.members.set(socketId, {
            id: socketId,
            name: cleanName,
            handle: normalizeHandle(cleanName),
            ready: false,
            regionId: identity?.regionId || group.targetRegionId
        });
        this.socketGroup.set(socketId, groupId);

        return {
            valid: true,
            accepted: true,
            group: this.serializeGroup(group),
            memberIds: Array.from(group.members.keys())
        };
    }

    leaveGroup(socketId) {
        const groupId = this.socketGroup.get(socketId);
        if (!groupId) return null;

        this.socketGroup.delete(socketId);
        const group = this.groups.get(groupId);
        if (!group) return null;

        group.members.delete(socketId);

        if (group.members.size === 0) {
            this.groups.delete(groupId);
            return { disbanded: true, groupId, leftId: socketId, memberIds: [] };
        }

        let newLeaderId = null;
        if (group.leaderId === socketId) {
            newLeaderId = Array.from(group.members.keys())[0];
            group.leaderId = newLeaderId;
        }

        return {
            disbanded: false,
            groupId,
            leftId: socketId,
            newLeaderId,
            group: this.serializeGroup(group),
            memberIds: Array.from(group.members.keys())
        };
    }

    setGroupReady(socketId, ready) {
        const groupId = this.socketGroup.get(socketId);
        const group = groupId ? this.groups.get(groupId) : null;
        if (!group || !group.members.has(socketId)) {
            return { valid: false, reason: 'You are not in an expedition group.' };
        }

        group.members.get(socketId).ready = Boolean(ready);
        return {
            valid: true,
            group: this.serializeGroup(group),
            memberIds: Array.from(group.members.keys())
        };
    }

    updateGroupObjective(socketId, regionId, objective) {
        const groupId = this.socketGroup.get(socketId);
        const group = groupId ? this.groups.get(groupId) : null;
        if (!group) return { valid: false, reason: 'You are not in an expedition group.' };
        if (group.leaderId !== socketId) {
            return { valid: false, reason: 'Only the group leader can update the shared objective.' };
        }

        if (regionId) group.targetRegionId = normalizeRegion(regionId);
        if (typeof objective === 'string' && objective.trim().length > 0) {
            group.objective = Validation.sanitizeChatText(objective, 80);
        }

        return {
            valid: true,
            group: this.serializeGroup(group),
            memberIds: Array.from(group.members.keys())
        };
    }

    getGroupMemberIds(socketId) {
        const groupId = this.socketGroup.get(socketId);
        const group = groupId ? this.groups.get(groupId) : null;
        return group ? Array.from(group.members.keys()) : [];
    }

    getGroupSnapshotForSocket(socketId) {
        const groupId = this.socketGroup.get(socketId);
        const group = groupId ? this.groups.get(groupId) : null;
        return group ? this.serializeGroup(group) : null;
    }

    serializeGroup(group) {
        return {
            groupId: group.groupId,
            name: group.name,
            leaderId: group.leaderId,
            targetRegionId: group.targetRegionId,
            objective: group.objective,
            maxPlayers: MAX_GROUP_SIZE,
            members: Array.from(group.members.values())
        };
    }
}

module.exports = SocialManager;
