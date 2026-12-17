package main

import (
	"context"
	"crypto/hmac"
	"crypto/rand"
	"crypto/sha256"
	"crypto/subtle"
	"database/sql"
	"encoding/base64"
	"encoding/hex"
	"encoding/json"
	"fmt"
	"io"
	"log"
	"net"
	"net/http"
	"os"
	"path/filepath"
	"strings"
	"sync"
	"time"

	"golang.org/x/crypto/scrypt"

	_ "modernc.org/sqlite"
)

// ========================================================================
// Finance-Grade API 3.0 Constants
// ========================================================================

const (
	dbDefaultPath = "data/savior.sqlite"
	portDefault   = "8089"
	issuer        = "savior-stj-fapi-3.0"
	audience      = "savior-enterprise-api"
	apiVersion    = "3.0.0"
	serviceName   = "savior-auth-go"

	// Security limits (VAPT hardening)
	maxFailedAttempts    = 5
	lockoutDuration      = 15 * time.Minute
	loginRateLimit       = 10      // requests per window
	loginRateWindow      = 1 * time.Minute
	registrationRateLimit = 5      // requests per window
	registrationRateWindow = 1 * time.Minute
	maxPasswordLength    = 128
	minPasswordLength    = 8
	maxIdentifierLength  = 254
)

// ========================================================================
// VAPT Security State (Rate Limiting + Account Lockout)
// ========================================================================

type loginAttempt struct {
	count        int
	lockedUntil  time.Time
}

var (
	loginAttemptsMu sync.Mutex
	loginAttempts   = make(map[string]*loginAttempt) // key -> attempts

	rateLimitMu   sync.Mutex
	rateLimitWins = make(map[string][]time.Time) // key -> timestamps
)

func isRateLimited(key string, limit int, window time.Duration) bool {
	rateLimitMu.Lock()
	defer rateLimitMu.Unlock()
	now := time.Now()
	ts, exists := rateLimitWins[key]
	if !exists {
		ts = []time.Time{}
	}
	cutoff := now.Add(-window)
	valid := ts[:0]
	for _, t := range ts {
		if t.After(cutoff) {
			valid = append(valid, t)
		}
	}
	if len(valid) >= limit {
		rateLimitWins[key] = valid
		return true
	}
	valid = append(valid, now)
	rateLimitWins[key] = valid
	return false
}

func recordFailedAttempt(identifier string) {
	loginAttemptsMu.Lock()
	defer loginAttemptsMu.Unlock()
	a, exists := loginAttempts[identifier]
	if !exists {
		a = &loginAttempt{}
		loginAttempts[identifier] = a
	}
	a.count++
	if a.count >= maxFailedAttempts {
		a.lockedUntil = time.Now().Add(lockoutDuration)
		fapiLog(LogWarn, "ACCOUNT LOCKED", map[string]any{
			"identifier":      identifier,
			"failedAttempts":  a.count,
			"lockedUntil":     a.lockedUntil.UTC().Format(time.RFC3339),
		})
	}
}

func clearFailedAttempts(identifier string) {
	loginAttemptsMu.Lock()
	defer loginAttemptsMu.Unlock()
	delete(loginAttempts, identifier)
}

func isAccountLocked(identifier string) (bool, time.Time) {
	loginAttemptsMu.Lock()
	defer loginAttemptsMu.Unlock()
	a, exists := loginAttempts[identifier]
	if !exists {
		return false, time.Time{}
	}
	if a.lockedUntil.IsZero() || time.Now().After(a.lockedUntil) {
		return false, time.Time{}
	}
	return true, a.lockedUntil
}

// ========================================================================
// Security Headers Middleware (VAPT)
// ========================================================================

func securityHeadersMiddleware(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		if r.TLS != nil {
			w.Header().Set("Strict-Transport-Security", "max-age=31536000; includeSubDomains; preload")
		}
		w.Header().Set("X-Content-Type-Options", "nosniff")
		w.Header().Set("X-Frame-Options", "DENY")
		w.Header().Set("X-XSS-Protection", "1; mode=block")
		w.Header().Set("Referrer-Policy", "strict-origin-when-cross-origin")
		w.Header().Set("Permissions-Policy", "geolocation=(), microphone=(), camera=()")
		w.Header().Set("Content-Security-Policy", "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; connect-src 'self' http://localhost:3000 http://localhost:8080; frame-ancestors 'none';")
		next.ServeHTTP(w, r)
	})
}

// ========================================================================
// Input Validation Helpers
// ========================================================================

func isValidEmail(email string) bool {
	if len(email) == 0 || len(email) > maxIdentifierLength {
		return false
	}
	if !strings.Contains(email, "@") {
		return false
	}
	parts := strings.Split(email, "@")
	if len(parts) != 2 {
		return false
	}
	if len(parts[0]) == 0 || len(parts[1]) == 0 {
		return false
	}
	if !strings.Contains(parts[1], ".") {
		return false
	}
	return true
}

func isValidPassword(password string) (bool, string) {
	if len(password) < minPasswordLength {
		return false, "password must be at least 8 characters"
	}
	if len(password) > maxPasswordLength {
		return false, "password too long"
	}
	hasUpper := false
	hasLower := false
	hasDigit := false
	for _, ch := range password {
		switch {
		case ch >= 'A' && ch <= 'Z':
			hasUpper = true
		case ch >= 'a' && ch <= 'z':
			hasLower = true
		case ch >= '0' && ch <= '9':
			hasDigit = true
		}
	}
	if !hasUpper || !hasLower || !hasDigit {
		return false, "password must contain uppercase, lowercase, and a digit"
	}
	return true, ""
}

func sanitizeIdentifier(input string) string {
	return strings.TrimSpace(strings.ToLower(input))
}

func clientIPFromRequest(r *http.Request) string {
	// API Gateway / proxy friendly: check X-Forwarded-For first
	if xff := r.Header.Get("X-Forwarded-For"); xff != "" {
		parts := strings.Split(xff, ",")
		return strings.TrimSpace(parts[0])
	}
	if xri := r.Header.Get("X-Real-IP"); xri != "" {
		return xri
	}
	if ip, _, err := net.SplitHostPort(r.RemoteAddr); err == nil {
		return ip
	}
	return r.RemoteAddr
}

// ========================================================================
// Domain Types
// ========================================================================

type AppRole string

const (
	RoleTenantAdmin AppRole = "tenantadmin"
	RoleAdmin       AppRole = "admin"
	RoleViewer      AppRole = "viewer"
	RoleVisitor     AppRole = "visitor"
)

type UserProfileType string

const (
	ProfileStaff       UserProfileType = "staff"
	ProfileRecruitment UserProfileType = "recruitment"
	ProfileVisitor     UserProfileType = "visitor"
)

// ========================================================================
// Domain Types
// ========================================================================

type DbUser struct {
	ID          string         `json:"id"`
	Username    string         `json:"username"`
	Email       string         `json:"email"`
	FullName    string         `json:"fullName"`
	Department  string         `json:"department"`
	Role        AppRole        `json:"role"`
	ProfileType UserProfileType `json:"profileType"`
	CreatedAt   string         `json:"createdAt"`
}

type DbUserWithHash struct {
	DbUser
	PasswordHash string `json:"-"`
}

type LeadershipMember struct {
	ID        string `json:"id"`
	Name      string `json:"name"`
	Title     string `json:"title"`
	Category  string `json:"category"`
	Message   string `json:"message"`
	PhotoURL  string `json:"photoUrl"`
	VideoURL  string `json:"videoUrl"`
	SortOrder int    `json:"sortOrder"`
	IsActive  bool   `json:"isActive"`
	CreatedAt string `json:"createdAt"`
	UpdatedAt string `json:"updatedAt"`
}

type JwtClaims struct {
	Sub         string         `json:"sub"`
	Jti         string         `json:"jti"`
	Iss         string         `json:"iss"`
	Aud         string         `json:"aud"`
	Role        AppRole        `json:"role"`
	ProfileType UserProfileType `json:"profileType"`
	Username    string         `json:"username"`
	Iat         int64          `json:"iat"`
	Exp         int64          `json:"exp"`
}

var (
	db       *sql.DB
	jwtSecret []byte
)

// ========================================================================
// Structured Logging (Finance-Grade)
// ========================================================================

type LogLevel string

const (
	LogInfo  LogLevel = "INFO"
	LogWarn  LogLevel = "WARN"
	LogError LogLevel = "ERROR"
	LogDebug LogLevel = "DEBUG"
)

func fapiLog(level LogLevel, msg string, fields map[string]any) {
	entry := map[string]any{
		"timestamp": time.Now().UTC().Format(time.RFC3339Nano),
		"level":     level,
		"service":   serviceName,
		"message":   msg,
	}
	for k, v := range fields {
		entry[k] = v
	}
	b, _ := json.Marshal(entry)
	log.Println(string(b))
}

// ========================================================================
// Crypto Utilities
// ========================================================================

func base64UrlEncode(data []byte) string {
	return base64.URLEncoding.WithPadding(base64.NoPadding).EncodeToString(data)
}

func base64UrlDecode(s string) ([]byte, error) {
	if len(s)%4 != 0 {
		s += strings.Repeat("=", 4-len(s)%4)
	}
	return base64.URLEncoding.WithPadding(base64.NoPadding).DecodeString(s)
}

func randomHex(n int) string {
	b := make([]byte, n)
	if _, err := rand.Read(b); err != nil {
		for i := range b {
			b[i] = byte((i*7 + 3) % 16)
		}
	}
	return hex.EncodeToString(b)
}

func hashPassword(password string) string {
	salt := randomHex(16)
	dk, err := scrypt.Key([]byte(password), []byte(salt), 1<<14, 8, 1, 64)
	if err != nil {
		fapiLog(LogError, "scrypt key derivation failed", map[string]any{"error": err.Error()})
		return ""
	}
	return salt + ":" + hex.EncodeToString(dk)
}

func verifyPassword(password, storedHash string) bool {
	parts := strings.Split(storedHash, ":")
	if len(parts) != 2 {
		return false
	}
	salt, expectedHex := parts[0], parts[1]
	expected, err := hex.DecodeString(expectedHex)
	if err != nil {
		return false
	}
	dk, err := scrypt.Key([]byte(password), []byte(salt), 1<<14, 8, 1, 64)
	if err != nil {
		return false
	}
	if len(dk) != len(expected) {
		return false
	}
	return subtle.ConstantTimeCompare(dk, expected) == 1
}

func hashSessionToken(token string) string {
	h := sha256.Sum256([]byte(token))
	return hex.EncodeToString(h[:])
}

// ========================================================================
// JWT
// ========================================================================

func issueJwt(user DbUser, jti string, expiresAt int64) (string, error) {
	header := map[string]string{"alg": "HS256", "typ": "JWT"}
	headerB, _ := json.Marshal(header)
	headerSeg := base64UrlEncode(headerB)

	payload := JwtClaims{
		Sub:         user.ID,
		Jti:         jti,
		Iss:         issuer,
		Aud:         audience,
		Role:        user.Role,
		ProfileType: user.ProfileType,
		Username:    user.Username,
		Iat:         time.Now().Unix(),
		Exp:         expiresAt,
	}
	payloadB, _ := json.Marshal(payload)
	payloadSeg := base64UrlEncode(payloadB)

	signingInput := headerSeg + "." + payloadSeg
	mac := hmac.New(sha256.New, jwtSecret)
	mac.Write([]byte(signingInput))
	sigSeg := base64UrlEncode(mac.Sum(nil))

	return signingInput + "." + sigSeg, nil
}

func verifyJwtToken(token string) (*JwtClaims, error) {
	parts := strings.Split(token, ".")
	if len(parts) != 3 {
		return nil, fmt.Errorf("invalid token")
	}
	headerSeg, payloadSeg, sigSeg := parts[0], parts[1], parts[2]

	mac := hmac.New(sha256.New, jwtSecret)
	mac.Write([]byte(headerSeg + "." + payloadSeg))
	expectedSig := mac.Sum(nil)

	providedSig, err := base64UrlDecode(sigSeg)
	if err != nil {
		return nil, fmt.Errorf("invalid signature")
	}
	if subtle.ConstantTimeCompare(expectedSig, providedSig) != 1 {
		return nil, fmt.Errorf("invalid signature")
	}

	payloadB, err := base64UrlDecode(payloadSeg)
	if err != nil {
		return nil, fmt.Errorf("invalid payload")
	}
	var claims JwtClaims
	if err := json.Unmarshal(payloadB, &claims); err != nil {
		return nil, fmt.Errorf("invalid payload")
	}
	if claims.Exp <= time.Now().Unix() {
		return nil, fmt.Errorf("token expired")
	}
	if claims.Iss != issuer || claims.Aud != audience {
		return nil, fmt.Errorf("invalid issuer/audience")
	}
	return &claims, nil
}

func extractBearerToken(r *http.Request) string {
	auth := r.Header.Get("Authorization")
	if !strings.HasPrefix(auth, "Bearer ") {
		return ""
	}
	return strings.TrimPrefix(auth, "Bearer ")
}

// ========================================================================
// Database Helpers
// ========================================================================

func findUserByIdentifier(identifier string) (*DbUserWithHash, error) {
	normalized := strings.TrimSpace(strings.ToLower(identifier))
	row := db.QueryRow(
		`SELECT id, username, email, full_name, department, role, profile_type, password_hash, created_at
		 FROM users WHERE lower(email) = ? OR lower(username) = ?`,
		normalized, normalized,
	)
	var u DbUserWithHash
	var role, profile string
	err := row.Scan(&u.ID, &u.Username, &u.Email, &u.FullName, &u.Department, &role, &profile, &u.PasswordHash, &u.CreatedAt)
	if err != nil {
		if err == sql.ErrNoRows {
			return nil, nil
		}
		return nil, err
	}
	u.Role = AppRole(role)
	u.ProfileType = UserProfileType(profile)
	return &u, nil
}

func findUserById(id string) (*DbUser, error) {
	row := db.QueryRow(
		`SELECT id, username, email, full_name, department, role, profile_type, created_at
		 FROM users WHERE id = ?`,
		id,
	)
	var u DbUser
	var role, profile string
	err := row.Scan(&u.ID, &u.Username, &u.Email, &u.FullName, &u.Department, &role, &profile, &u.CreatedAt)
	if err != nil {
		if err == sql.ErrNoRows {
			return nil, nil
		}
		return nil, err
	}
	u.Role = AppRole(role)
	u.ProfileType = UserProfileType(profile)
	return &u, nil
}

func countAdmins() (int, error) {
	var cnt int
	err := db.QueryRow(`SELECT COUNT(*) FROM users WHERE role IN ('tenantadmin', 'admin')`).Scan(&cnt)
	return cnt, err
}

func countUsers() (int, error) {
	var cnt int
	err := db.QueryRow(`SELECT COUNT(*) FROM users`).Scan(&cnt)
	return cnt, err
}

func countTenantAdmins() (int, error) {
	var cnt int
	err := db.QueryRow(`SELECT COUNT(*) FROM users WHERE role = 'tenantadmin'`).Scan(&cnt)
	return cnt, err
}

func createUser(email, fullName, department, username, password string, role AppRole, profileType UserProfileType) (*DbUser, error) {
	id := fmt.Sprintf("%s-%s-%s-%s-%s", randomHex(8), randomHex(4), randomHex(4), randomHex(4), randomHex(12))
	if username == "" {
		username = email
	}
	profile := profileType
	if profile == "" {
		if role == RoleVisitor {
			profile = ProfileVisitor
		} else {
			profile = ProfileStaff
		}
	}
	passwordHash := hashPassword(password)
	createdAt := time.Now().UTC().Format(time.RFC3339)

	_, err := db.Exec(
		`INSERT INTO users (id, username, email, full_name, department, role, profile_type, password_hash, created_at)
		 VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)`,
		id, username, email, fullName, department, role, profile, passwordHash, createdAt,
	)
	if err != nil {
		return nil, err
	}
	return &DbUser{
		ID:         id,
		Username:   username,
		Email:      email,
		FullName:   fullName,
		Department: department,
		Role:       role,
		ProfileType: profile,
		CreatedAt:  createdAt,
	}, nil
}

func registerSessionJti(jti, userID string, expiresAt string) error {
	db.Exec(`DELETE FROM sessions WHERE expires_at <= ?`, time.Now().UTC().Format(time.RFC3339))
	_, err := db.Exec(
		`INSERT INTO sessions (token_hash, user_id, expires_at, created_at)
		 VALUES (?, ?, ?, ?)`,
		hashSessionToken(jti), userID, expiresAt, time.Now().UTC().Format(time.RFC3339),
	)
	return err
}

func getUserByActiveSessionJti(jti string) (*DbUser, error) {
	tokenHash := hashSessionToken(jti)
	now := time.Now().UTC().Format(time.RFC3339)
	row := db.QueryRow(
		`SELECT u.id, u.username, u.email, u.full_name, u.department, u.role, u.profile_type, u.created_at
		 FROM sessions s JOIN users u ON u.id = s.user_id
		 WHERE s.token_hash = ? AND s.expires_at > ?`,
		tokenHash, now,
	)
	var u DbUser
	var role, profile string
	err := row.Scan(&u.ID, &u.Username, &u.Email, &u.FullName, &u.Department, &role, &profile, &u.CreatedAt)
	if err != nil {
		if err == sql.ErrNoRows {
			return nil, nil
		}
		return nil, err
	}
	u.Role = AppRole(role)
	u.ProfileType = UserProfileType(profile)
	return &u, nil
}

func deleteSessionByJti(jti string) {
	if jti == "" {
		return
	}
	db.Exec(`DELETE FROM sessions WHERE token_hash = ?`, hashSessionToken(jti))
}

func updateUserRoleAndProfile(id string, role AppRole, profileType UserProfileType) (*DbUser, error) {
	_, err := db.Exec(`UPDATE users SET role = ?, profile_type = ? WHERE id = ?`, role, profileType, id)
	if err != nil {
		return nil, err
	}
	return findUserById(id)
}

func resetUserPasswordAndProfile(userID, password string, role *AppRole, profileType *UserProfileType) (*DbUser, error) {
	existing, err := findUserById(userID)
	if err != nil || existing == nil {
		return nil, err
	}
	passwordHash := hashPassword(password)
	nextRole := existing.Role
	if role != nil {
		nextRole = *role
	}
	nextProfile := existing.ProfileType
	if profileType != nil {
		nextProfile = *profileType
	}
	_, err = db.Exec(`UPDATE users SET password_hash = ?, role = ?, profile_type = ? WHERE id = ?`,
		passwordHash, nextRole, nextProfile, userID)
	if err != nil {
		return nil, err
	}
	return findUserById(userID)
}

func findUserByEmail(email string) (*DbUserWithHash, error) {
	return findUserByIdentifier(email)
}

func generateUniqueUsername(prefix, fullName string) string {
	slug := strings.ToLower(fullName)
	slug = strings.Map(func(r rune) rune {
		if (r >= 'a' && r <= 'z') || (r >= '0' && r <= '9') {
			return r
		}
		return -1
	}, slug)
	if len(slug) > 8 {
		slug = slug[:8]
	}
	if slug == "" {
		slug = "user"
	}
	return fmt.Sprintf("%s_%s_%s", prefix, slug, randomHex(2))
}

func generateTemporaryPassword() string {
	token := randomHex(6)
	return fmt.Sprintf("Stj#%s9", token)
}

func upsertEnvAdminUser(email, password string) (*DbUser, error) {
	normalized := strings.TrimSpace(strings.ToLower(email))
	existing, err := findUserByEmail(normalized)
	if err != nil {
		return nil, err
	}
	if existing != nil {
		_, err := db.Exec(`UPDATE users SET role = 'tenantadmin', profile_type = 'staff', password_hash = ? WHERE id = ?`,
			hashPassword(password), existing.ID)
		if err != nil {
			return nil, err
		}
		return &DbUser{
			ID:         existing.ID,
			Username:   existing.Username,
			Email:      existing.Email,
			FullName:   existing.FullName,
			Department: existing.Department,
			Role:       RoleTenantAdmin,
			ProfileType: ProfileStaff,
			CreatedAt:  existing.CreatedAt,
		}, nil
	}
	return createUser(normalized, normalized, "STJ Tenant Admin", normalized, password, RoleTenantAdmin, ProfileStaff)
}

// ========================================================================
// Finance-Grade API 3.0 Response Helpers
// ========================================================================

type FapiEnvelope struct {
	Ok   bool        `json:"ok"`
	Data interface{} `json:"data,omitempty"`
	Error *FapiErrorBody `json:"error,omitempty"`
	Meta *FapiMeta `json:"meta"`
}

type FapiErrorBody struct {
	Status int    `json:"status"`
	Code   string `json:"code"`
	Error  string `json:"error"`
}

type FapiMeta struct {
	ApiVersion   string `json:"apiVersion"`
	InteractionId string `json:"interactionId"`
	Service      string `json:"service"`
	Timestamp    string `json:"timestamp"`
}

func fapiJson(w http.ResponseWriter, status int, data interface{}, interactionId string) {
	w.Header().Set("Content-Type", "application/json")
	w.Header().Set("x-fapi-api-version", apiVersion)
	w.Header().Set("x-fapi-interaction-id", interactionId)
	w.Header().Set("x-content-type-options", "nosniff")
	w.Header().Set("cache-control", "no-store")
	w.WriteHeader(status)
	json.NewEncoder(w).Encode(FapiEnvelope{
		Ok:   status >= 200 && status < 300,
		Data: data,
		Meta: &FapiMeta{
			ApiVersion:   apiVersion,
			InteractionId: interactionId,
			Service:      serviceName,
			Timestamp:    time.Now().UTC().Format(time.RFC3339),
		},
	})
}

func fapiError(w http.ResponseWriter, status int, code, message string, interactionId string) {
	w.Header().Set("Content-Type", "application/json")
	w.Header().Set("x-fapi-api-version", apiVersion)
	w.Header().Set("x-fapi-interaction-id", interactionId)
	w.Header().Set("x-content-type-options", "nosniff")
	w.Header().Set("cache-control", "no-store")
	w.WriteHeader(status)
	json.NewEncoder(w).Encode(FapiEnvelope{
		Ok: false,
		Error: &FapiErrorBody{
			Status: status,
			Code:   code,
			Error:  message,
		},
		Meta: &FapiMeta{
			ApiVersion:   apiVersion,
			InteractionId: interactionId,
			Service:      serviceName,
			Timestamp:    time.Now().UTC().Format(time.RFC3339),
		},
	})
}

func getInteractionId(r *http.Request) string {
	id := r.Header.Get("x-fapi-interaction-id")
	if id == "" {
		id = randomHex(16)
	}
	return id
}

// ========================================================================
// Enterprise Middleware: Panic Recovery + Request Logging
// ========================================================================

func recoveryMiddleware(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		defer func() {
			if rec := recover(); rec != nil {
				interactionId := getInteractionId(r)
				fapiLog(LogError, "PANIC RECOVERED", map[string]any{
					"interactionId": interactionId,
					"panic":         fmt.Sprintf("%v", rec),
					"method":        r.Method,
					"path":          r.URL.Path,
				})
				fapiError(w, 500, "INTERNAL_SERVER_ERROR", "An unexpected server error occurred", interactionId)
			}
		}()
		next.ServeHTTP(w, r)
	})
}

func loggingMiddleware(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		start := time.Now()
		interactionId := getInteractionId(r)
		w.Header().Set("x-fapi-interaction-id", interactionId)

		// Wrap ResponseWriter to capture status code
		rw := &responseWriter{ResponseWriter: w, statusCode: 200}
		next.ServeHTTP(rw, r)

		duration := time.Since(start)
		fapiLog(LogInfo, "REQUEST", map[string]any{
			"interactionId": interactionId,
			"method":        r.Method,
			"path":          r.URL.Path,
			"status":        rw.statusCode,
			"durationMs":    duration.Milliseconds(),
			"remoteAddr":    r.RemoteAddr,
		})
	})
}

type responseWriter struct {
	http.ResponseWriter
	statusCode int
}

func (rw *responseWriter) WriteHeader(code int) {
	rw.statusCode = code
	rw.ResponseWriter.WriteHeader(code)
}

func initSchema(db *sql.DB) {
	schema := `
	PRAGMA foreign_keys = ON;
	CREATE TABLE IF NOT EXISTS users (
		id TEXT PRIMARY KEY,
		username TEXT UNIQUE NOT NULL,
		email TEXT UNIQUE NOT NULL,
		full_name TEXT NOT NULL,
		department TEXT NOT NULL,
		role TEXT NOT NULL CHECK (role IN ('tenantadmin', 'admin', 'viewer', 'visitor')),
		profile_type TEXT NOT NULL DEFAULT 'staff' CHECK (profile_type IN ('staff', 'recruitment', 'visitor')),
		password_hash TEXT NOT NULL,
		created_at TEXT NOT NULL
	);
	CREATE TABLE IF NOT EXISTS sessions (
		token_hash TEXT PRIMARY KEY,
		user_id TEXT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
		expires_at TEXT NOT NULL,
		created_at TEXT NOT NULL
	);
	CREATE INDEX IF NOT EXISTS idx_sessions_user_id ON sessions(user_id);
	CREATE TABLE IF NOT EXISTS app_meta (
		key TEXT PRIMARY KEY,
		value TEXT NOT NULL,
		created_at TEXT NOT NULL DEFAULT (datetime('now'))
	);
	CREATE TABLE IF NOT EXISTS leadership_team (
		id TEXT PRIMARY KEY,
		name TEXT NOT NULL,
		title TEXT NOT NULL,
		category TEXT NOT NULL DEFAULT 'executive',
		message TEXT NOT NULL DEFAULT '',
		photo_url TEXT NOT NULL DEFAULT '',
		video_url TEXT NOT NULL DEFAULT '',
		sort_order INTEGER NOT NULL DEFAULT 0,
		is_active INTEGER NOT NULL DEFAULT 1,
		created_at TEXT NOT NULL,
		updated_at TEXT NOT NULL
	);
	CREATE INDEX IF NOT EXISTS idx_leadership_sort ON leadership_team(sort_order);
	CREATE INDEX IF NOT EXISTS idx_leadership_category ON leadership_team(category);
	CREATE INDEX IF NOT EXISTS idx_users_email ON users(lower(email));
	CREATE INDEX IF NOT EXISTS idx_users_username ON users(lower(username));
`
	if _, err := db.Exec(schema); err != nil {
		log.Printf("schema init warning: %v", err)
	}
}

func corsMiddleware(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		origin := r.Header.Get("Origin")
		allowedOrigins := []string{
			"http://localhost:3000",
			"http://localhost:5173",
			"http://127.0.0.1:3000",
			"http://127.0.0.1:5173",
		}
		allowOrigin := "*"
		for _, o := range allowedOrigins {
			if o == origin {
				allowOrigin = origin
				break
			}
		}
		w.Header().Set("Access-Control-Allow-Origin", allowOrigin)
		w.Header().Set("Access-Control-Allow-Credentials", "true")
		w.Header().Set("Access-Control-Allow-Methods", "GET, POST, PUT, PATCH, DELETE, OPTIONS")
		w.Header().Set("Access-Control-Allow-Headers", "Content-Type, Authorization, x-fapi-interaction-id, x-fapi-api-version")

		if r.Method == http.MethodOptions {
			w.WriteHeader(http.StatusNoContent)
			return
		}
		next.ServeHTTP(w, r)
	})
}

// ========================================================================
// Admin Middleware
// ========================================================================

func isAdminOrTenantAdmin(role AppRole) bool {
	return role == RoleTenantAdmin || role == RoleAdmin
}

func adminMiddleware(next http.HandlerFunc) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		token := extractBearerToken(r)
		if token == "" {
			interactionId := getInteractionId(r)
			fapiError(w, 401, "AUTH_REQUIRED", "valid JWT Bearer authentication required", interactionId)
			return
		}
		claims, err := verifyJwtToken(token)
		if err != nil {
			interactionId := getInteractionId(r)
			fapiError(w, 401, "AUTH_REQUIRED", "invalid or expired token", interactionId)
			return
		}
		if !isAdminOrTenantAdmin(claims.Role) {
			interactionId := getInteractionId(r)
			fapiError(w, 403, "FORBIDDEN_ADMIN", "admin or tenantadmin access required", interactionId)
			return
		}
		user, err := getUserByActiveSessionJti(claims.Jti)
		if err != nil || user == nil {
			interactionId := getInteractionId(r)
			fapiError(w, 401, "AUTH_REQUIRED", "session not found or revoked", interactionId)
			return
		}
		r = r.WithContext(contextWithUser(r.Context(), user))
		next.ServeHTTP(w, r)
	}
}

type contextKey string

const userContextKey contextKey = "currentUser"

func contextWithUser(ctx context.Context, u *DbUser) context.Context {
	return context.WithValue(ctx, userContextKey, u)
}

func userFromContext(r *http.Request) *DbUser {
	if u, ok := r.Context().Value(userContextKey).(*DbUser); ok {
		return u
	}
	return nil
}

// ========================================================================
// Auth Handlers
// ========================================================================

func handleHealth(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	fapiJson(w, 200, map[string]any{
		"ok":           true,
		"service":      serviceName,
		"apiVersion":   apiVersion,
		"authScheme":   "JWT Bearer (HS256 + SQLite JTI Revocation)",
		"idFormat":     "UUID v4",
		"database":     "sqlite",
	}, interactionId)
}

func handleAuthStatus(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	if r.Method != http.MethodGet {
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "GET required", interactionId)
		return
	}
	envAdmin := os.Getenv("SAVIOR_ADMIN_PASSCODE") != ""
	hasAdmin := false
	cnt, err := countAdmins()
	if err == nil {
		hasAdmin = cnt > 0 || envAdmin
	}
	userCnt, _ := countUsers()
	fapiJson(w, 200, map[string]any{
		"ok":                 true,
		"hasAdmin":           hasAdmin,
		"envAdminConfigured": envAdmin,
		"userCount":          userCnt,
	}, interactionId)
}

func handleLogin(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	if r.Method != http.MethodPost {
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "POST required", interactionId)
		return
	}

	// VAPT: Rate limiting per client IP (API Gateway-friendly via X-Forwarded-For)
	clientIP := clientIPFromRequest(r)
	if isRateLimited("login:"+clientIP, loginRateLimit, loginRateWindow) {
		fapiLog(LogWarn, "LOGIN RATE LIMITED", map[string]any{"interactionId": interactionId, "clientIP": clientIP})
		fapiError(w, 429, "RATE_LIMITED", "Too many login attempts. Please try again later.", interactionId)
		return
	}

	body, err := io.ReadAll(r.Body)
	if err != nil {
		fapiError(w, 400, "VALIDATION_ERROR", "invalid request body", interactionId)
		return
	}
	if len(body) > 64*1024 {
		fapiError(w, 413, "PAYLOAD_TOO_LARGE", "request body too large", interactionId)
		return
	}
	var payload struct {
		Identifier string `json:"identifier"`
		Username   string `json:"username"`
		Email      string `json:"email"`
		Password   string `json:"password"`
	}
	if err := json.Unmarshal(body, &payload); err != nil {
		fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", interactionId)
		return
	}

	identifier := sanitizeIdentifier(payload.Identifier)
	if identifier == "" {
		identifier = sanitizeIdentifier(payload.Email)
		if identifier == "" {
			identifier = sanitizeIdentifier(payload.Username)
		}
	}
	password := payload.Password

	if identifier == "" || password == "" {
		fapiError(w, 400, "VALIDATION_ERROR", "username or email and password are required", interactionId)
		return
	}
	if len(identifier) > maxIdentifierLength {
		fapiError(w, 400, "VALIDATION_ERROR", "identifier too long", interactionId)
		return
	}

	// VAPT: Check account lockout
	if locked, lockedUntil := isAccountLocked(identifier); locked {
		fapiLog(LogWarn, "LOGIN ACCOUNT LOCKED", map[string]any{"interactionId": interactionId, "identifier": identifier, "lockedUntil": lockedUntil.UTC().Format(time.RFC3339)})
		fapiError(w, 423, "ACCOUNT_LOCKED", "Account temporarily locked due to multiple failed attempts. Please try again later.", interactionId)
		return
	}

	envPasscode := os.Getenv("SAVIOR_ADMIN_PASSCODE")
	envEmail := strings.ToLower(os.Getenv("SAVIOR_ADMIN_EMAIL"))
	if envEmail == "" {
		envEmail = "admin@saviorstj.com"
	}

	// VAPT: Constant-time comparison to prevent timing attacks
	if envPasscode != "" && identifier == envEmail {
		if subtle.ConstantTimeCompare([]byte(password), []byte(envPasscode)) != 1 {
			recordFailedAttempt(identifier)
			fapiLog(LogWarn, "Failed admin login attempt", map[string]any{"interactionId": interactionId, "email": identifier, "clientIP": clientIP})
			fapiError(w, 401, "INVALID_CREDENTIALS", "invalid username/email or password", interactionId)
			return
		}
		clearFailedAttempts(identifier)
		adminUser, err := upsertEnvAdminUser(envEmail, password)
		if err != nil {
			fapiLog(LogError, "Failed to upsert env admin", map[string]any{"interactionId": interactionId, "error": err.Error()})
			fapiError(w, 500, "INTERNAL_ERROR", "failed to upsert admin", interactionId)
			return
		}
		jti := fmt.Sprintf("%s-%s-%s-%s-%s", randomHex(8), randomHex(4), randomHex(4), randomHex(4), randomHex(12))
		expiresAt := time.Now().Add(24 * time.Hour).UTC().Unix()
		token, err := issueJwt(*adminUser, jti, expiresAt)
		if err != nil {
			fapiLog(LogError, "Failed to issue JWT", map[string]any{"interactionId": interactionId, "error": err.Error()})
			fapiError(w, 500, "INTERNAL_ERROR", "failed to issue token", interactionId)
			return
		}
		if err := registerSessionJti(jti, adminUser.ID, time.Unix(expiresAt, 0).UTC().Format(time.RFC3339)); err != nil {
			fapiLog(LogError, "Failed to register session JTI", map[string]any{"interactionId": interactionId, "error": err.Error()})
			fapiError(w, 500, "INTERNAL_ERROR", "failed to register session", interactionId)
			return
		}
		fapiLog(LogInfo, "Admin login successful", map[string]any{"interactionId": interactionId, "userId": adminUser.ID, "role": adminUser.Role, "clientIP": clientIP})
		fapiJson(w, 200, map[string]any{
			"ok":           true,
			"token":        token,
			"tokenType":    "Bearer",
			"expiresAt":    time.Unix(expiresAt, 0).UTC().Format(time.RFC3339),
			"user":         adminUser,
		}, interactionId)
		return
	}

	user, err := findUserByIdentifier(identifier)
	if err != nil {
		fapiLog(LogError, "Database error during login", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "database error", interactionId)
		return
	}
	if user == nil || !verifyPassword(password, user.PasswordHash) {
		recordFailedAttempt(identifier)
		fapiLog(LogWarn, "Failed login attempt", map[string]any{"interactionId": interactionId, "identifier": identifier, "clientIP": clientIP})
		fapiError(w, 401, "INVALID_CREDENTIALS", "invalid username/email or password", interactionId)
		return
	}

	clearFailedAttempts(identifier)

	safeUser := &DbUser{
		ID:          user.ID,
		Username:    user.Username,
		Email:       user.Email,
		FullName:    user.FullName,
		Department:  user.Department,
		Role:        user.Role,
		ProfileType: user.ProfileType,
		CreatedAt:   user.CreatedAt,
	}
	jti := fmt.Sprintf("%s-%s-%s-%s-%s", randomHex(8), randomHex(4), randomHex(4), randomHex(4), randomHex(12))
	expiresAt := time.Now().Add(24 * time.Hour).UTC().Unix()
	token, err := issueJwt(*safeUser, jti, expiresAt)
	if err != nil {
		fapiLog(LogError, "Failed to issue JWT", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "failed to issue token", interactionId)
		return
	}
	if err := registerSessionJti(jti, safeUser.ID, time.Unix(expiresAt, 0).UTC().Format(time.RFC3339)); err != nil {
		fapiLog(LogError, "Failed to register session JTI", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "failed to register session", interactionId)
		return
	}
	fapiLog(LogInfo, "User login successful", map[string]any{"interactionId": interactionId, "userId": safeUser.ID, "role": safeUser.Role, "clientIP": clientIP})
	fapiJson(w, 200, map[string]any{
		"ok":           true,
		"token":        token,
		"tokenType":    "Bearer",
		"expiresAt":    time.Unix(expiresAt, 0).UTC().Format(time.RFC3339),
		"user":         safeUser,
	}, interactionId)
}

func handleRegister(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	if r.Method != http.MethodPost {
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "POST required", interactionId)
		return
	}

	// VAPT: Rate limiting per client IP
	clientIP := clientIPFromRequest(r)
	if isRateLimited("register:"+clientIP, registrationRateLimit, registrationRateWindow) {
		fapiLog(LogWarn, "REGISTRATION RATE LIMITED", map[string]any{"interactionId": interactionId, "clientIP": clientIP})
		fapiError(w, 429, "RATE_LIMITED", "Too many registration attempts. Please try again later.", interactionId)
		return
	}

	body, err := io.ReadAll(r.Body)
	if err != nil {
		fapiError(w, 400, "VALIDATION_ERROR", "invalid request body", interactionId)
		return
	}
	if len(body) > 64*1024 {
		fapiError(w, 413, "PAYLOAD_TOO_LARGE", "request body too large", interactionId)
		return
	}
	var payload struct {
		Email      string `json:"email"`
		FullName   string `json:"fullName"`
		Department string `json:"department"`
		Password   string `json:"password"`
	}
	if err := json.Unmarshal(body, &payload); err != nil {
		fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", interactionId)
		return
	}

	email := sanitizeIdentifier(payload.Email)
	fullName := strings.TrimSpace(payload.FullName)
	department := strings.TrimSpace(payload.Department)
	password := payload.Password

	if !isValidEmail(email) {
		fapiError(w, 400, "VALIDATION_ERROR", "valid email required", interactionId)
		return
	}
	if fullName == "" || len(fullName) > 120 {
		fapiError(w, 400, "VALIDATION_ERROR", "full name required (max 120 chars)", interactionId)
		return
	}
	if len(department) > 120 {
		fapiError(w, 400, "VALIDATION_ERROR", "department too long", interactionId)
		return
	}
	ok, pwdErr := isValidPassword(password)
	if !ok {
		fapiError(w, 400, "VALIDATION_ERROR", pwdErr, interactionId)
		return
	}

	if department == "" {
		department = "Embedded R&D (Okhla HQ)"
	}

	existing, _ := findUserByIdentifier(email)
	if existing != nil {
		fapiError(w, 409, "DUPLICATE_ACCOUNT", "this email is already registered", interactionId)
		return
	}

	user, err := createUser(email, fullName, department, email, password, RoleViewer, ProfileStaff)
	if err != nil {
		fapiLog(LogError, "Failed to create user", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "failed to create user", interactionId)
		return
	}

	jti := fmt.Sprintf("%s-%s-%s-%s-%s", randomHex(8), randomHex(4), randomHex(4), randomHex(4), randomHex(12))
	expiresAt := time.Now().Add(24 * time.Hour).UTC().Unix()
	token, err := issueJwt(*user, jti, expiresAt)
	if err != nil {
		fapiLog(LogError, "Failed to issue JWT", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "failed to issue token", interactionId)
		return
	}
	if err := registerSessionJti(jti, user.ID, time.Unix(expiresAt, 0).UTC().Format(time.RFC3339)); err != nil {
		fapiLog(LogError, "Failed to register session JTI", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "failed to register session", interactionId)
		return
	}
	fapiLog(LogInfo, "User registration successful", map[string]any{"interactionId": interactionId, "userId": user.ID, "email": user.Email, "clientIP": clientIP})
	fapiJson(w, 201, map[string]any{
		"ok":           true,
		"token":        token,
		"tokenType":    "Bearer",
		"expiresAt":    time.Unix(expiresAt, 0).UTC().Format(time.RFC3339),
		"user":         user,
	}, interactionId)
}

func handleBootstrapAdmin(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	if r.Method != http.MethodPost {
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "POST required", interactionId)
		return
	}
	envAdmin := os.Getenv("SAVIOR_ADMIN_PASSCODE") != ""
	cntAdmins, _ := countAdmins()
	if envAdmin || cntAdmins > 0 {
		fapiError(w, 403, "ADMIN_BOOTSTRAP_LOCKED", "initial tenant admin setup is already locked", interactionId)
		return
	}

	body, err := io.ReadAll(r.Body)
	if err != nil {
		fapiError(w, 400, "VALIDATION_ERROR", "invalid request body", interactionId)
		return
	}
	var payload struct {
		Email      string `json:"email"`
		FullName   string `json:"fullName"`
		Department string `json:"department"`
		Password   string `json:"password"`
	}
	if err := json.Unmarshal(body, &payload); err != nil {
		fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", interactionId)
		return
	}

	email := strings.TrimSpace(strings.ToLower(payload.Email))
	fullName := strings.TrimSpace(payload.FullName)
	department := strings.TrimSpace(payload.Department)
	password := payload.Password

	if !strings.Contains(email, "@") || fullName == "" || len(password) < 8 {
		fapiError(w, 400, "VALIDATION_ERROR", "valid email, full name, and password (min 8 chars) required", interactionId)
		return
	}
	if department == "" {
		department = "Embedded R&D (Okhla HQ)"
	}

	existing, _ := findUserByIdentifier(email)
	if existing != nil {
		fapiError(w, 409, "DUPLICATE_ACCOUNT", "an account with this email already exists", interactionId)
		return
	}

	user, err := createUser(email, fullName, department, email, password, RoleTenantAdmin, ProfileStaff)
	if err != nil {
		fapiLog(LogError, "Failed to bootstrap admin", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "failed to create user", interactionId)
		return
	}

	jti := fmt.Sprintf("%s-%s-%s-%s-%s", randomHex(8), randomHex(4), randomHex(4), randomHex(4), randomHex(12))
	expiresAt := time.Now().Add(24 * time.Hour).UTC().Unix()
	token, err := issueJwt(*user, jti, expiresAt)
	if err != nil {
		fapiLog(LogError, "Failed to issue JWT", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "failed to issue token", interactionId)
		return
	}
	if err := registerSessionJti(jti, user.ID, time.Unix(expiresAt, 0).UTC().Format(time.RFC3339)); err != nil {
		fapiLog(LogError, "Failed to register session JTI", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "failed to register session", interactionId)
		return
	}
	fapiLog(LogInfo, "TenantAdmin bootstrapped", map[string]any{"interactionId": interactionId, "userId": user.ID, "email": user.Email})
	fapiJson(w, 201, map[string]any{
		"ok":           true,
		"token":        token,
		"tokenType":    "Bearer",
		"expiresAt":    time.Unix(expiresAt, 0).UTC().Format(time.RFC3339),
		"user":         user,
	}, interactionId)
}

func handleMe(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	if r.Method != http.MethodGet {
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "GET required", interactionId)
		return
	}
	token := extractBearerToken(r)
	if token == "" {
		fapiError(w, 401, "AUTH_REQUIRED", "valid JWT Bearer authentication required", interactionId)
		return
	}
	claims, err := verifyJwtToken(token)
	if err != nil {
		fapiError(w, 401, "AUTH_REQUIRED", "invalid or expired token", interactionId)
		return
	}
	user, err := getUserByActiveSessionJti(claims.Jti)
	if err != nil || user == nil {
		fapiError(w, 401, "AUTH_REQUIRED", "session not found or revoked", interactionId)
		return
	}
	w.Header().Set("x-fapi-auth-date", time.Unix(claims.Iat, 0).UTC().Format(time.RFC3339))
	fapiJson(w, 200, map[string]any{
		"ok":      true,
		"user":    user,
		"claims":  claims,
	}, interactionId)
}

func handleLogout(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	if r.Method != http.MethodPost {
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "POST required", interactionId)
		return
	}
	token := extractBearerToken(r)
	if token != "" {
		claims, err := verifyJwtToken(token)
		if err == nil && claims.Jti != "" {
			deleteSessionByJti(claims.Jti)
			fapiLog(LogInfo, "User logout", map[string]any{"interactionId": interactionId, "jti": claims.Jti})
		}
	}
	fapiJson(w, 200, map[string]any{
		"ok":           true,
		"revoked":      true,
	}, interactionId)
}

// ========================================================================
// User Lookup (Public - for recruitment/visitor user provisioning)
// ========================================================================

func handleUserLookup(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	if r.Method != http.MethodGet {
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "GET required", interactionId)
		return
	}
	email := strings.TrimSpace(strings.ToLower(r.URL.Query().Get("email")))
	if email == "" {
		fapiError(w, 400, "VALIDATION_ERROR", "email query parameter required", interactionId)
		return
	}
	user, err := findUserByIdentifier(email)
	if err != nil {
		fapiLog(LogError, "Database error during user lookup", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "database error", interactionId)
		return
	}
	if user == nil {
		fapiJson(w, 200, map[string]any{
			"ok":     true,
			"exists": false,
			"user":   nil,
		}, interactionId)
		return
	}
	fapiJson(w, 200, map[string]any{
		"ok":     true,
		"exists": true,
		"user": map[string]any{
			"id":          user.ID,
			"username":    user.Username,
			"email":       user.Email,
			"fullName":    user.FullName,
			"department":  user.Department,
			"role":        user.Role,
			"profileType": user.ProfileType,
			"createdAt":   user.CreatedAt,
		},
	}, interactionId)
}

// ========================================================================
// Settings Handlers (Enterprise Admin)
// ========================================================================

func handleListUsers(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		interactionId := getInteractionId(r)
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "GET required", interactionId)
		return
	}
	adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		interactionId := getInteractionId(r)
		users := []DbUser{}
		rows, err := db.Query(`SELECT id, username, email, full_name, department, role, profile_type, created_at FROM users ORDER BY created_at DESC`)
		if err != nil {
			fapiLog(LogError, "Failed to list users", map[string]any{"interactionId": interactionId, "error": err.Error()})
			fapiError(w, 500, "INTERNAL_ERROR", "database error", interactionId)
			return
		}
		defer rows.Close()
		for rows.Next() {
			var u DbUser
			var role, profile string
			if err := rows.Scan(&u.ID, &u.Username, &u.Email, &u.FullName, &u.Department, &role, &profile, &u.CreatedAt); err != nil {
				continue
			}
			u.Role = AppRole(role)
			u.ProfileType = UserProfileType(profile)
			users = append(users, u)
		}
		fapiJson(w, 200, map[string]any{
			"ok":   true,
			"users": users,
			"count": len(users),
		}, interactionId)
	}))(w, r)
}

func handleUserById(w http.ResponseWriter, r *http.Request) {
	id := strings.TrimPrefix(r.URL.Path, "/api/v3/settings/users/")
	if id == "" || id == "/" {
		interactionId := getInteractionId(r)
		fapiError(w, 404, "USER_NOT_FOUND", "user not found", interactionId)
		return
	}

	switch r.Method {
	case http.MethodPatch:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			interactionId := getInteractionId(r)
			body, err := io.ReadAll(r.Body)
			if err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid request body", interactionId)
				return
			}
			var payload struct {
				Role       AppRole        `json:"role"`
				ProfileType UserProfileType `json:"profileType"`
			}
			if err := json.Unmarshal(body, &payload); err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", interactionId)
				return
			}
			updated, err := updateUserRoleAndProfile(id, payload.Role, payload.ProfileType)
			if err != nil {
				fapiLog(LogError, "Failed to update user", map[string]any{"interactionId": interactionId, "userId": id, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to update user", interactionId)
				return
			}
			if updated == nil {
				fapiError(w, 404, "USER_NOT_FOUND", "user not found", interactionId)
				return
			}
			fapiLog(LogInfo, "User role/profile updated", map[string]any{"interactionId": interactionId, "userId": id, "role": payload.Role, "profileType": payload.ProfileType})
			fapiJson(w, 200, map[string]any{
				"ok":  true,
				"user": updated,
			}, interactionId)
		}))(w, r)
	case http.MethodDelete:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			interactionId := getInteractionId(r)
			cnt, _ := countTenantAdmins()
			target, err := findUserById(id)
			if err != nil || target == nil {
				fapiError(w, 404, "USER_NOT_FOUND", "user not found", interactionId)
				return
			}
			if target.Role == RoleTenantAdmin && cnt <= 1 {
				fapiError(w, 409, "LAST_TENANT_ADMIN", "cannot delete the only remaining TenantAdmin", interactionId)
				return
			}
			_, err = db.Exec(`DELETE FROM users WHERE id = ?`, id)
			if err != nil {
				fapiLog(LogError, "Failed to delete user", map[string]any{"interactionId": interactionId, "userId": id, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to delete user", interactionId)
				return
			}
			fapiLog(LogInfo, "User deleted", map[string]any{"interactionId": interactionId, "userId": id})
			fapiJson(w, 200, map[string]any{
				"ok":  true,
				"id": id,
			}, interactionId)
		}))(w, r)
	default:
		interactionId := getInteractionId(r)
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "PATCH or DELETE required", interactionId)
	}
}

func handleSmtpSettings(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	switch r.Method {
	case http.MethodGet:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			iid := getInteractionId(r)
			smtp := getSettingMap("smtp_")
			fapiJson(w, 200, map[string]any{
				"ok":   true,
				"smtp": smtp,
			}, iid)
		}))(w, r)
	case http.MethodPut:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			iid := getInteractionId(r)
			body, err := io.ReadAll(r.Body)
			if err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid request body", iid)
				return
			}
			var payload struct {
				Host     string `json:"host"`
				Port     int    `json:"port"`
				Username string `json:"username"`
				Password string `json:"password"`
				From     string `json:"from"`
				Secure   bool   `json:"secure"`
			}
			if err := json.Unmarshal(body, &payload); err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", iid)
				return
			}
			settings := map[string]string{
				"smtp_host":     payload.Host,
				"smtp_port":     fmt.Sprintf("%d", payload.Port),
				"smtp_username": payload.Username,
				"smtp_password": payload.Password,
				"smtp_from":     payload.From,
				"smtp_secure":   fmt.Sprintf("%t", payload.Secure),
			}
			for k, v := range settings {
				if _, err := db.Exec(`INSERT INTO app_meta (key, value) VALUES (?, ?) ON CONFLICT(key) DO UPDATE SET value = excluded.value`, k, v); err != nil {
					fapiLog(LogError, "Failed to save SMTP setting", map[string]any{"interactionId": iid, "key": k, "error": err.Error()})
					fapiError(w, 500, "INTERNAL_ERROR", "failed to save setting", iid)
					return
				}
			}
			fapiLog(LogInfo, "SMTP settings updated", map[string]any{"interactionId": iid})
			fapiJson(w, 200, map[string]any{
				"ok":   true,
				"smtp": settings,
			}, iid)
		}))(w, r)
	default:
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "GET or PUT required", interactionId)
	}
}

func handleGeneralSettings(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	if r.Method != http.MethodGet {
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "GET required", interactionId)
		return
	}
	adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		iid := getInteractionId(r)
		settings := getSettingMap("")
		fapiJson(w, 200, map[string]any{
			"ok":       true,
			"settings": settings,
		}, iid)
	}))(w, r)
}

func getSettingMap(prefix string) map[string]string {
	result := map[string]string{}
	rows, err := db.Query(`SELECT key, value FROM app_meta WHERE key LIKE ?`, prefix+"%")
	if err != nil {
		return result
	}
	defer rows.Close()
	for rows.Next() {
		var k, v string
		if err := rows.Scan(&k, &v); err != nil {
			continue
		}
		if prefix != "" {
			k = strings.TrimPrefix(k, prefix)
		}
		result[k] = v
	}
	return result
}

// ========================================================================
// Leadership Team Settings (Enterprise Admin)
// ========================================================================

func listLeadershipMembers() ([]LeadershipMember, error) {
	rows, err := db.Query(`SELECT id, name, title, category, message, photo_url, video_url, sort_order, is_active, created_at, updated_at FROM leadership_team ORDER BY sort_order ASC, created_at ASC`)
	if err != nil {
		return nil, err
	}
	defer rows.Close()
	var members []LeadershipMember
	for rows.Next() {
		var m LeadershipMember
		var isActive int
		if err := rows.Scan(&m.ID, &m.Name, &m.Title, &m.Category, &m.Message, &m.PhotoURL, &m.VideoURL, &m.SortOrder, &isActive, &m.CreatedAt, &m.UpdatedAt); err != nil {
			continue
		}
		m.IsActive = isActive == 1
		members = append(members, m)
	}
	if members == nil {
		members = []LeadershipMember{}
	}
	return members, nil
}

func upsertLeadershipMember(id, name, title, category, message, photoUrl, videoUrl string, sortOrder int, isActive bool) (*LeadershipMember, error) {
	now := time.Now().UTC().Format(time.RFC3339)
	var active int
	if isActive {
		active = 1
	}
	if id == "" {
		id = fmt.Sprintf("%s-%s-%s-%s-%s", randomHex(8), randomHex(4), randomHex(4), randomHex(4), randomHex(12))
		_, err := db.Exec(`INSERT INTO leadership_team (id, name, title, category, message, photo_url, video_url, sort_order, is_active, created_at, updated_at) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
			id, name, title, category, message, photoUrl, videoUrl, sortOrder, active, now, now)
		if err != nil {
			return nil, err
		}
	} else {
		_, err := db.Exec(`UPDATE leadership_team SET name = ?, title = ?, category = ?, message = ?, photo_url = ?, video_url = ?, sort_order = ?, is_active = ?, updated_at = ? WHERE id = ?`,
			name, title, category, message, photoUrl, videoUrl, sortOrder, active, now, id)
		if err != nil {
			return nil, err
		}
	}
	members, err := listLeadershipMembers()
	if err != nil {
		return nil, err
	}
	for _, m := range members {
		if m.ID == id {
			return &m, nil
		}
	}
	return nil, fmt.Errorf("leadership member not found after upsert: %s", id)
}

func deleteLeadershipMember(id string) error {
	_, err := db.Exec(`DELETE FROM leadership_team WHERE id = ?`, id)
	return err
}

func handleLeadershipSettings(w http.ResponseWriter, r *http.Request) {
	interactionId := getInteractionId(r)
	switch r.Method {
	case http.MethodGet:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			iid := getInteractionId(r)
			members, err := listLeadershipMembers()
			if err != nil {
				fapiLog(LogError, "Failed to list leadership members", map[string]any{"interactionId": iid, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to load leadership team", iid)
				return
			}
			fapiJson(w, 200, map[string]any{
				"ok":        true,
				"leadership": members,
			}, iid)
		}))(w, r)
	case http.MethodPost:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			iid := getInteractionId(r)
			body, err := io.ReadAll(r.Body)
			if err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid request body", iid)
				return
			}
			var payload struct {
				ID        string `json:"id"`
				Name      string `json:"name"`
				Title     string `json:"title"`
				Category  string `json:"category"`
				Message   string `json:"message"`
				PhotoURL  string `json:"photoUrl"`
				VideoURL  string `json:"videoUrl"`
				SortOrder int    `json:"sortOrder"`
				IsActive  bool   `json:"isActive"`
			}
			if err := json.Unmarshal(body, &payload); err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", iid)
				return
			}
			if payload.Name == "" || payload.Title == "" {
				fapiError(w, 400, "VALIDATION_ERROR", "name and title are required", iid)
				return
			}
			if payload.Category == "" {
				payload.Category = "executive"
			}
			m, err := upsertLeadershipMember(payload.ID, payload.Name, payload.Title, payload.Category, payload.Message, payload.PhotoURL, payload.VideoURL, payload.SortOrder, payload.IsActive)
			if err != nil {
				fapiLog(LogError, "Failed to create leadership member", map[string]any{"interactionId": iid, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to create leadership member", iid)
				return
			}
			fapiLog(LogInfo, "Leadership member created", map[string]any{"interactionId": iid, "id": m.ID})
			fapiJson(w, 201, map[string]any{
				"ok":         true,
				"leadership": m,
			}, iid)
		}))(w, r)
	case http.MethodPatch:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			iid := getInteractionId(r)
			id := strings.TrimPrefix(r.URL.Path, "/api/v3/settings/leadership/")
			if id == "" || id == "/" {
				fapiError(w, 404, "NOT_FOUND", "leadership member not found", iid)
				return
			}
			body, err := io.ReadAll(r.Body)
			if err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid request body", iid)
				return
			}
			var payload struct {
				Name      string `json:"name"`
				Title     string `json:"title"`
				Category  string `json:"category"`
				Message   string `json:"message"`
				PhotoURL  string `json:"photoUrl"`
				VideoURL  string `json:"videoUrl"`
				SortOrder int    `json:"sortOrder"`
				IsActive  bool   `json:"isActive"`
			}
			if err := json.Unmarshal(body, &payload); err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", iid)
				return
			}
			if payload.Category == "" {
				payload.Category = "executive"
			}
			m, err := upsertLeadershipMember(id, payload.Name, payload.Title, payload.Category, payload.Message, payload.PhotoURL, payload.VideoURL, payload.SortOrder, payload.IsActive)
			if err != nil {
				fapiLog(LogError, "Failed to update leadership member", map[string]any{"interactionId": iid, "id": id, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to update leadership member", iid)
				return
			}
			fapiLog(LogInfo, "Leadership member updated", map[string]any{"interactionId": iid, "id": id})
			fapiJson(w, 200, map[string]any{
				"ok":         true,
				"leadership": m,
			}, iid)
		}))(w, r)
	case http.MethodDelete:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			iid := getInteractionId(r)
			id := strings.TrimPrefix(r.URL.Path, "/api/v3/settings/leadership/")
			if id == "" || id == "/" {
				fapiError(w, 404, "NOT_FOUND", "leadership member not found", iid)
				return
			}
			if err := deleteLeadershipMember(id); err != nil {
				fapiLog(LogError, "Failed to delete leadership member", map[string]any{"interactionId": iid, "id": id, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to delete leadership member", iid)
				return
			}
			fapiLog(LogInfo, "Leadership member deleted", map[string]any{"interactionId": iid, "id": id})
			fapiJson(w, 200, map[string]any{
				"ok":  true,
				"id": id,
			}, iid)
		}))(w, r)
	default:
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "GET, POST, PATCH, or DELETE required", interactionId)
	}
}

// ========================================================================
// Main
// ========================================================================

func main() {
	log.SetFlags(log.LstdFlags | log.Lshortfile)

	dbPath := os.Getenv("SAVIOR_DB_PATH")
	if dbPath == "" {
		dbPath = dbDefaultPath
	}
	if !filepath.IsAbs(dbPath) {
		wd, err := os.Getwd()
		if err == nil {
			dbPath = filepath.Join(wd, dbPath)
		}
	}

	var err error
	db, err = sql.Open("sqlite", dbPath)
	if err != nil {
		log.Fatalf("failed to open database: %v", err)
	}
	defer db.Close()
	db.SetMaxOpenConns(1)
	db.Exec(`PRAGMA journal_mode = WAL;`)
	initSchema(db)

	secret := os.Getenv("SAVIOR_JWT_SECRET")
	if secret == "" {
		secret = randomHex(32)
		fapiLog(LogWarn, "SAVIOR_JWT_SECRET not set, using random fallback (JWTs will invalidate on restart)", nil)
	}
	jwtSecret = []byte(secret)

	port := os.Getenv("PORT")
	if port == "" {
		port = portDefault
	}

	mux := http.NewServeMux()
	mux.HandleFunc("/api/v3/auth/status", handleAuthStatus)
	mux.HandleFunc("/api/v3/auth/login", handleLogin)
	mux.HandleFunc("/api/v3/auth/register", handleRegister)
	mux.HandleFunc("/api/v3/auth/bootstrap-admin", handleBootstrapAdmin)
	mux.HandleFunc("/api/v3/auth/me", handleMe)
	mux.HandleFunc("/api/v3/auth/logout", handleLogout)
	mux.HandleFunc("/api/v3/users/lookup", handleUserLookup)
	mux.HandleFunc("/api/v3/settings/users", handleListUsers)
	mux.HandleFunc("/api/v3/settings/users/", handleUserById)
	mux.HandleFunc("/api/v3/settings/smtp", handleSmtpSettings)
	mux.HandleFunc("/api/v3/settings/leadership", handleLeadershipSettings)
	mux.HandleFunc("/api/v3/settings/leadership/", handleLeadershipSettings)
	mux.HandleFunc("/api/v3/settings", handleGeneralSettings)
	mux.HandleFunc("/health", handleHealth)

	// Middleware stack: recovery -> security headers -> logging -> cors -> mux
	handler := recoveryMiddleware(securityHeadersMiddleware(loggingMiddleware(corsMiddleware(mux))))

	addr := fmt.Sprintf("0.0.0.0:%s", port)
	fapiLog(LogInfo, "SAVIOR Go Auth Service starting", map[string]any{
		"address": addr,
		"port":    port,
		"service": serviceName,
		"version": apiVersion,
	})
	if err := http.ListenAndServe(addr, handler); err != nil {
		fapiLog(LogError, "Server failed to start", map[string]any{"error": err.Error()})
		log.Fatalf("server failed: %v", err)
	}
}
