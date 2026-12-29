package main

import (
	"context"
	"database/sql"
	"encoding/json"
	"fmt"
	"math"
	"strconv"

	"github.com/heroiclabs/nakama-common/runtime"
)

const (
	matchTickRate     = 10
	defaultMaxPlayers = 32
	maxMessageLogs    = 200
	maxEmptyTicks     = 100
)

type PlayerState struct {
	Presence runtime.Presence
	IsReady  bool
}

type CustomData struct {
	HostCountryID string
	MaxPlayers    string
}

type MatchState struct {
	Players         map[string]*PlayerState
	PlayerCount     int
	HostUserID      string
	MaxPlayers      int
	CrossPlay       bool
	CustomData      CustomData
	Description     string
	GameType        string
	Password        string
	Platform        string
	Product         string
	Public          bool
	ServerName      string
	Version         string
	ScenarioPath    string
	Mod             string
	Tags            interface{}
	GameState       string
	EmptyTicks      int
	MessageLogCount int
}

type StellarisMatch struct{}

func InitModule(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, initializer runtime.Initializer) error {
	if err := initializer.RegisterMatch("jomini", newMatch); err != nil {
		logger.Error("RegisterMatch error: %v", err)
		return err
	}
	if err := initializer.RegisterRpc("list_matches", rpcListMatches); err != nil {
		logger.Error("RegisterRpc list_matches error: %v", err)
		return err
	}
	if err := initializer.RegisterRpc("create_jomini_match", rpcCreateJominiMatch); err != nil {
		logger.Error("RegisterRpc create_jomini_match error: %v", err)
		return err
	}
	logger.Info("Stellaris Go module loaded")
	return nil
}

func newMatch(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule) (runtime.Match, error) {
	return &StellarisMatch{}, nil
}

func rpcListMatches(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, payload string) (string, error) {
	minSize := 0
	maxSize := 100
	list, err := nk.MatchList(ctx, 50, true, "", &minSize, &maxSize, "")
	if err != nil {
		logger.Error("list_matches error: %v", err)
		return "", runtime.NewError("list_matches failed", 13)
	}
	logger.Info("list_matches raw count=%d", len(list))

	matches := make(map[string]interface{})
	for _, m := range list {
		if m == nil {
			continue
		}
		labelValue := m.GetLabel()
		if labelValue == nil {
			continue
		}
		var label map[string]interface{}
		if err := json.Unmarshal([]byte(labelValue.GetValue()), &label); err != nil {
			continue
		}
		if gameName, _ := label["game_name"].(string); gameName == "stellaris" {
			matches[m.GetMatchId()] = label
		}
	}

	response, err := json.Marshal(map[string]interface{}{"matches": matches})
	if err != nil {
		logger.Error("list_matches marshal error: %v", err)
		return "", runtime.NewError("list_matches failed", 13)
	}
	return string(response), nil
}

func rpcCreateJominiMatch(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, payload string) (string, error) {
	params := make(map[string]interface{})
	if payload != "" {
		if err := json.Unmarshal([]byte(payload), &params); err != nil {
			logger.Warn("create_jomini_match invalid payload: %v", err)
			params = make(map[string]interface{})
		}
	}

	userID, _ := ctx.Value(runtime.RUNTIME_CTX_USER_ID).(string)
	params["host_user_id"] = userID

	matchID, err := nk.MatchCreate(ctx, "jomini", params)
	if err != nil {
		logger.Error("create_jomini_match create error: %v", err)
		return "", runtime.NewError("match create failed", 13)
	}

	response, err := json.Marshal(map[string]string{"match_id": matchID})
	if err != nil {
		logger.Error("create_jomini_match marshal error: %v", err)
		return "", runtime.NewError("match create failed", 13)
	}
	return string(response), nil
}

func (m *StellarisMatch) MatchInit(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, params map[string]interface{}) (interface{}, int, string) {
	if params == nil {
		params = make(map[string]interface{})
	}

	customData, _ := params["custom_data"].(map[string]interface{})
	if customData == nil {
		customData = make(map[string]interface{})
	}

	maxPlayers := parsedMaxPlayers(params, customData)
	hostUserID := valueString(params["host_user_id"])
	if hostUserID == "" {
		hostUserID, _ = ctx.Value(runtime.RUNTIME_CTX_USER_ID).(string)
	}

	gameType := valueString(params["game_type"])
	if gameType == "" {
		gameType = "0"
	}

	tags := normalizeTags(params["tags"])

	state := &MatchState{
		Players:      make(map[string]*PlayerState),
		HostUserID:   hostUserID,
		MaxPlayers:   maxPlayers,
		CrossPlay:    valueBool(params["cross_play"]),
		CustomData:   CustomData{HostCountryID: valueString(customData["host_country_id"]), MaxPlayers: strconv.Itoa(maxPlayers)},
		Description:  valueString(params["description"]),
		GameType:     gameType,
		Password:     valueString(params["legacy_password"]),
		Platform:     valueString(params["platform"]),
		Product:      valueString(params["product"]),
		Public:       valueBool(params["public"]),
		ServerName:   valueString(params["server_name"]),
		Version:      valueString(params["version"]),
		ScenarioPath: valueString(params["scenario_path"]),
		Mod:          valueString(params["mod"]),
		Tags:         tags,
		GameState:    "lobby",
	}

	label, err := json.Marshal(state.makeLabel())
	if err != nil {
		logger.Error("MatchInit label marshal error: %v", err)
		return state, matchTickRate, "{}"
	}
	return state, matchTickRate, string(label)
}

func (m *StellarisMatch) MatchJoinAttempt(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, presence runtime.Presence, metadata map[string]string) (interface{}, bool, string) {
	s, ok := state.(*MatchState)
	if !ok || presence == nil {
		return state, false, "invalid match state or presence"
	}

	_, already := s.Players[presence.GetUserId()]
	accept := !already && s.PlayerCount < s.MaxPlayers
	logger.Info("joinAttempt user=%s host=%s already=%t count=%d max=%d accept=%t metadata=%v",
		presence.GetUserId(), s.HostUserID, already, s.PlayerCount, s.MaxPlayers, accept, metadata)

	if accept {
		s.Players[presence.GetUserId()] = &PlayerState{IsReady: false}
	}
	return s, accept, ""
}

func (m *StellarisMatch) MatchJoin(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, presences []runtime.Presence) interface{} {
	s, ok := state.(*MatchState)
	if !ok {
		return state
	}

	for _, p := range presences {
		if p == nil {
			continue
		}
		if s.Players[p.GetUserId()] == nil {
			s.Players[p.GetUserId()] = &PlayerState{}
		}
		s.Players[p.GetUserId()].Presence = p
	}

	s.PlayerCount = s.countPlayers()
	if s.PlayerCount >= s.MaxPlayers {
		s.GameState = "ingame"
	}
	logger.Info("matchJoin userIds=%d playerCount=%d", len(presences), s.PlayerCount)
	s.updateLabel(dispatcher, logger)
	return s
}

func (m *StellarisMatch) MatchLeave(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, presences []runtime.Presence) interface{} {
	s, ok := state.(*MatchState)
	if !ok {
		return state
	}

	for _, p := range presences {
		if p == nil {
			continue
		}
		delete(s.Players, p.GetUserId())
	}

	s.PlayerCount = s.countPlayers()
	if s.GameState == "ingame" && s.PlayerCount < s.MaxPlayers {
		s.GameState = "lobby"
	}
	s.updateLabel(dispatcher, logger)
	return s
}

func (m *StellarisMatch) MatchLoop(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, messages []runtime.MatchData) interface{} {
	s, ok := state.(*MatchState)
	if !ok {
		return state
	}

	if len(messages) > 0 && s.MessageLogCount < maxMessageLogs {
		for _, msg := range messages {
			if s.MessageLogCount >= maxMessageLogs {
				break
			}
			if msg == nil {
				continue
			}
			dataLen := len(msg.GetData())
			if msg.GetOpCode() != 255 || dataLen > 0 {
				logger.Info("matchMsg tick=%d from=%s op=%d len=%d", tick, msg.GetUserId(), msg.GetOpCode(), dataLen)
				s.MessageLogCount++
			}
		}
	}

	for _, msg := range messages {
		if msg == nil {
			continue
		}
		senderID := msg.GetUserId()
		targets := make([]runtime.Presence, 0)

		if senderID == s.HostUserID {
			for _, p := range s.Players {
				if p != nil && p.Presence != nil && p.Presence.GetUserId() != senderID {
					targets = append(targets, p.Presence)
				}
			}
		} else {
			if hostPlayer, exists := s.Players[s.HostUserID]; exists && hostPlayer != nil && hostPlayer.Presence != nil && hostPlayer.Presence.GetUserId() != senderID {
				targets = append(targets, hostPlayer.Presence)
			}
		}

		if len(targets) > 0 {
			if err := dispatcher.BroadcastMessage(msg.GetOpCode(), msg.GetData(), targets, msg, msg.GetReliable()); err != nil {
				logger.Error("broadcast error op=%d from=%s: %v", msg.GetOpCode(), senderID, err)
			}
		}
	}

	if s.PlayerCount == 0 {
		s.EmptyTicks++
	} else {
		s.EmptyTicks = 0
	}
	if s.EmptyTicks >= maxEmptyTicks {
		return nil
	}
	return s
}

func (m *StellarisMatch) MatchTerminate(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, graceSeconds int) interface{} {
	return state
}

func (m *StellarisMatch) MatchSignal(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, data string) (interface{}, string) {
	return state, data
}

func (s *MatchState) countPlayers() int {
	count := 0
	for _, p := range s.Players {
		if p != nil && p.Presence != nil {
			count++
		}
	}
	return count
}

func (s *MatchState) makeLabel() map[string]interface{} {
	return map[string]interface{}{
		"cross_play": s.CrossPlay,
		"custom_data": map[string]interface{}{
			"host_country_id": s.CustomData.HostCountryID,
			"max_players":     s.CustomData.MaxPlayers,
		},
		"description":     s.Description,
		"game_name":       "stellaris",
		"game_type":       s.GameType,
		"has_password":    s.Password != "",
		"password":        s.Password,
		"host_user_id":    s.HostUserID,
		"host_country_id": s.CustomData.HostCountryID,
		"mod":             s.Mod,
		"open":            s.PlayerCount < s.MaxPlayers && s.GameState == "lobby",
		"platform":        s.Platform,
		"presence_count":  s.PlayerCount,
		"product":         s.Product,
		"public":          s.Public,
		"scenario_path":   s.ScenarioPath,
		"senario":         s.ScenarioPath,
		"server_name":     s.ServerName,
		"status":          s.GameState,
		"tags":            s.Tags,
		"version":         s.Version,
	}
}

func (s *MatchState) updateLabel(dispatcher runtime.MatchDispatcher, logger runtime.Logger) {
	label, err := json.Marshal(s.makeLabel())
	if err != nil {
		logger.Error("match label marshal error: %v", err)
		return
	}
	if err := dispatcher.MatchLabelUpdate(string(label)); err != nil {
		logger.Error("match label update error: %v", err)
	}
}

func parsedMaxPlayers(params map[string]interface{}, customData map[string]interface{}) int {
	raw := customData["max_players"]
	if raw == nil {
		raw = params["max_players"]
	}
	if raw != nil {
		if n, err := strconv.Atoi(valueString(raw)); err == nil && n > 0 {
			return n
		}
	}
	return defaultMaxPlayers
}

func normalizeTags(v interface{}) interface{} {
	if v == nil {
		return []interface{}{}
	}
	encoded, err := json.Marshal(v)
	if err != nil || string(encoded) == "null" {
		return []interface{}{}
	}
	return v
}

func valueString(v interface{}) string {
	switch value := v.(type) {
	case string:
		return value
	case float64:
		if math.Trunc(value) == value {
			return strconv.FormatInt(int64(value), 10)
		}
		return strconv.FormatFloat(value, 'f', -1, 64)
	case float32:
		return strconv.FormatFloat(float64(value), 'f', -1, 32)
	case int:
		return strconv.Itoa(value)
	case int64:
		return strconv.FormatInt(value, 10)
	case bool:
		return strconv.FormatBool(value)
	case json.Number:
		return value.String()
	case nil:
		return ""
	default:
		return fmt.Sprint(value)
	}
}

func valueBool(v interface{}) bool {
	switch value := v.(type) {
	case bool:
		return value
	case string:
		parsed, err := strconv.ParseBool(value)
		return err == nil && parsed
	default:
		return false
	}
}
