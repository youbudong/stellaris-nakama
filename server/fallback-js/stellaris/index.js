/*
 * Minimal Stellaris Nakama test module.
 * Based on Puyodead1/nakama-stellaris (MIT), with a generic match-data relay.
 *
 * Registers:
 *   RPC list_matches
 *   RPC create_jomini_match
 *   match handler "jomini"
 */

function InitModule(ctx, logger, nk, initializer) {
    initializer.registerMatch("jomini", {
        matchInit: matchInit,
        matchJoinAttempt: matchJoinAttempt,
        matchJoin: matchJoin,
        matchLeave: matchLeave,
        matchLoop: matchLoop,
        matchTerminate: matchTerminate,
        matchSignal: matchSignal
    });
    initializer.registerRpc("list_matches", rpcListMatches);
    initializer.registerRpc("create_jomini_match", rpcCreateJominiMatch);
    logger.info("Stellaris test module loaded");
}

function rpcListMatches(ctx, logger, nk, payload) {
    var list = nk.matchList(50, true, "", 0, 100, "");
    logger.info("list_matches raw count=%d", list.length);
    var matches = {};
    for (var i = 0; i < list.length; i++) {
        var m = list[i];
        try {
            var label = JSON.parse(m.label || "{}");
            if (label.game_name === "stellaris") {
                matches[m.matchId] = label;
            }
        } catch (e) {
            // ignore malformed labels
        }
    }
    return JSON.stringify({ matches: matches });
}

function rpcCreateJominiMatch(ctx, logger, nk, payload) {
    var params = {};
    try {
        params = JSON.parse(payload || "{}");
    } catch (e) {
        params = {};
    }
    params.host_user_id = ctx.userId;
    var matchId = nk.matchCreate("jomini", params);
    return JSON.stringify({ match_id: matchId });
}

function makeLabel(state) {
    return {
        cross_play: state.crossPlay,
        custom_data: {
            host_country_id: state.customData.hostCountryId,
            max_players: state.customData.maxPlayers
        },
        description: state.description,
        game_name: "stellaris",
        game_type: state.gameType,
        has_password: !!state.password,
        password: state.password,
        host_user_id: state.hostUserId,
        host_country_id: state.customData.hostCountryId,
        mod: state.mod,
        open: state.playerCount < state.maxPlayers && state.gameState === "lobby",
        platform: state.platform,
        presence_count: state.playerCount,
        product: state.product,
        public: state.public,
        scenario_path: state.scenarioPath,
        senario: state.scenarioPath,
        server_name: state.serverName,
        status: state.gameState,
        tags: state.tags,
        version: state.version
    };
}

function updateLabel(dispatcher, state) {
    state.label = makeLabel(state);
    dispatcher.matchLabelUpdate(JSON.stringify(state.label));
}

function matchInit(ctx, logger, nk, params) {
    params = params || {};
    var custom = params.custom_data || {};
    var maxPlayers = Number(custom.max_players || params.max_players || 32);
    if (!maxPlayers || maxPlayers < 1) {
        maxPlayers = 32;
    }

    var state = {
        players: {},
        playerCount: 0,
        hostUserId: params.host_user_id || ctx.userId || "",
        maxPlayers: maxPlayers,
        crossPlay: !!params.cross_play,
        customData: {
            hostCountryId: custom.host_country_id || "",
            maxPlayers: String(maxPlayers)
        },
        description: params.description || "",
        gameType: params.game_type || "0",
        password: params.legacy_password || "",
        platform: params.platform || "",
        product: params.product || "",
        public: !!params.public,
        serverName: params.server_name || "",
        version: params.version || "",
        scenarioPath: params.scenario_path || "",
        mod: params.mod || "",
        tags: params.tags || [],
        gameState: "lobby",
        emptyTicks: 0,
        messageLogCount: 0,
        label: {}
    };

    state.label = makeLabel(state);
    return { state: state, tickRate: 10, label: JSON.stringify(state.label) };
}

function matchJoinAttempt(ctx, logger, nk, dispatcher, tick, state, presence, metadata) {
    var already = !!state.players[presence.userId];
    var accept = !already && state.playerCount < state.maxPlayers;
    var metadataText = "";
    try { metadataText = JSON.stringify(metadata); } catch (e) { metadataText = "(unserializable)"; }
    logger.info("joinAttempt user=" + presence.userId + " host=" + state.hostUserId + " already=" + already + " count=" + state.playerCount + " max=" + state.maxPlayers + " accept=" + accept + " metadata=" + metadataText);
    if (accept) {
        state.players[presence.userId] = { presence: null, isReady: false };
    }
    return { state: state, accept: accept };
}

function matchJoin(ctx, logger, nk, dispatcher, tick, state, presences) {
    for (var i = 0; i < presences.length; i++) {
        var p = presences[i];
        if (!state.players[p.userId]) {
            state.players[p.userId] = { presence: null, isReady: false };
        }
        state.players[p.userId].presence = p;
    }
    state.playerCount = countPlayers(state);
    if (state.playerCount >= state.maxPlayers) {
        state.gameState = "ingame";
    }
    logger.info("matchJoin userIds=" + presences.length + " playerCount=" + state.playerCount);
    updateLabel(dispatcher, state);
    return { state: state };
}

function countPlayers(state) {
    var n = 0;
    var keys = Object.keys(state.players);
    for (var i = 0; i < keys.length; i++) {
        if (state.players[keys[i]].presence) {
            n++;
        }
    }
    return n;
}

function matchLeave(ctx, logger, nk, dispatcher, tick, state, presences) {
    for (var i = 0; i < presences.length; i++) {
        delete state.players[presences[i].userId];
    }
    state.playerCount = countPlayers(state);
    if (state.gameState === "ingame" && state.playerCount < state.maxPlayers) {
        state.gameState = "lobby";
    }
    updateLabel(dispatcher, state);
    return { state: state };
}

function matchLoop(ctx, logger, nk, dispatcher, tick, state, messages) {
    if (messages.length > 0 && state.messageLogCount < 200) {
        for (var mi = 0; mi < messages.length && state.messageLogCount < 200; mi++) {
            var lm = messages[mi];
            if (lm && lm.sender) {
                var dataLen = ((lm.data && lm.data.length) ? lm.data.length : 0);
                if (lm.opCode !== 255 || dataLen > 0) {
                    logger.info("matchMsg tick=" + tick + " from=" + lm.sender.userId + " op=" + lm.opCode + " len=" + dataLen);
                    state.messageLogCount++;
                }
            }
        }
    }
    for (var i = 0; i < messages.length; i++) {
        var msg = messages[i];
        if (!msg || !msg.sender) {
            continue;
        }
        var targets = [];
        if (msg.sender.userId === state.hostUserId) {
            var keys = Object.keys(state.players);
            for (var j = 0; j < keys.length; j++) {
                var presence = state.players[keys[j]].presence;
                if (presence && presence.userId !== msg.sender.userId) {
                    targets.push(presence);
                }
            }
        } else {
            var hostPlayer = state.players[state.hostUserId];
            if (hostPlayer && hostPlayer.presence && hostPlayer.presence.userId !== msg.sender.userId) {
                targets.push(hostPlayer.presence);
            }
        }
        if (targets.length > 0) {
            dispatcher.broadcastMessage(msg.opCode, msg.data, targets, msg.sender, msg.reliable);
        }
    }

    if (state.playerCount === 0) {
        state.emptyTicks++;
    } else {
        state.emptyTicks = 0;
    }
    if (state.emptyTicks >= 100) {
        return null;
    }
    return { state: state };
}

function matchTerminate(ctx, logger, nk, dispatcher, tick, state, graceSeconds) {
    return { state: state };
}

function matchSignal(ctx, logger, nk, dispatcher, tick, state, data) {
    return { state: state, data: data };
}
