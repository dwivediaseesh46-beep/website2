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
	"strings"
	"sync"
	"time"

	"golang.org/x/crypto/scrypt"

	"github.com/google/uuid"
	_ "github.com/lib/pq"
)

// ========================================================================
// Finance-Grade API 3.0 Constants
// ========================================================================

const (
	portDefault   = "8089"
	issuer        = "savior-stj-fapi-3.0"
	audience      = "savior-enterprise-api"
	apiVersion    = "3.0.0"
	serviceName   = "savior-auth-go"

	// Security limits (VAPT hardening)
	maxFailedAttempts    = 5
	lockoutDuration      = 15 * time.Minute
	loginRateLimit       = 10 // requests per window
	loginRateWindow      = 1 * time.Minute
	registrationRateLimit = 5 // requests per window
	registrationRateWindow = 1 * time.Minute
	maxPasswordLength    = 128
	minPasswordLength    = 8
	maxIdentifierLength  = 254
)

// ========================================================================
// Config (single source of truth, overridable by env)
// ========================================================================

type DbConfig struct {
	Host     string
	Port     int
	User     string
	Password string
	Database string
	SSLMode  string
}

func loadDbConfig() DbConfig {
	port := 5432
	if v := os.Getenv("PGPORT"); v != "" {
		if n, err := fmt.Sscanf(v, "%d", &port); err != nil || n != 1 {
			port = 5432
		}
	}
	return DbConfig{
		Host:     envOr("PGHOST", "localhost"),
		Port:     port,
		User:     envOr("PGUSER", "admin"),
		Password: envOr("PGPASSWORD", "admin"),
		Database: envOr("PGDATABASE", "website"),
		SSLMode:  envOr("PGSSLMODE", "disable"),
	}
}

func envOr(key, def string) string {
	if v := os.Getenv(key); v != "" {
		return v
	}
	return def
}

func (c DbConfig) dsn() string {
	return fmt.Sprintf("host=%s port=%d user=%s password=%s dbname=%s sslmode=%s",
		c.Host, c.Port, c.User, c.Password, c.Database, c.SSLMode)
}

// ========================================================================
// VAPT Security State (Rate Limiting + Account Lockout)
// ========================================================================

type loginAttempt struct {
	count       int
	lockedUntil time.Time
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
	RoleApprover    AppRole = "approver"
	RoleCustomer    AppRole = "customer"
	RoleVendor      AppRole = "vendor"
	RoleViewer      AppRole = "viewer"
	RoleVisitor     AppRole = "visitor"
)

type UserProfileType string

const (
	ProfileStaff       UserProfileType = "staff"
	ProfileRecruitment UserProfileType = "recruitment"
	ProfileVisitor     UserProfileType = "visitor"
)

type DbUser struct {
	ID          string          `json:"id"`
	Username    string          `json:"username"`
	Email       string          `json:"email"`
	FullName    string          `json:"fullName"`
	Department  string          `json:"department"`
	Role        AppRole         `json:"role"`
	ProfileType UserProfileType `json:"profileType"`
	TenantID    string          `json:"tenantId"`
	CreatedID   string          `json:"createdId"`
	UpdatedID   string          `json:"updatedId"`
	CreatedDate string          `json:"createdDate"`
	UpdatedDate string          `json:"updatedDate"`
	CreatedAt   string          `json:"createdAt"`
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
	Role        AppRole         `json:"role"`
	ProfileType UserProfileType `json:"profileType"`
	Username    string          `json:"username"`
	TenantID    string          `json:"tenantId"`
	Iat         int64          `json:"iat"`
	Exp         int64          `json:"exp"`
}

var (
	db       *sql.DB
	jwtSecret []byte
)

// ========================================================================
// Tenant resolution (single source of truth)
// ========================================================================

// defaultTenantID is the enterprise default tenant used whenever a request
// carries no tenant context (bootstrap, self-registration, system jobs).
const defaultTenantID = "T20261215000001"

func tenantOrDefault(id string) string {
	id = strings.TrimSpace(id)
	if id == "" {
		return defaultTenantID
	}
	return id
}

// getTenantId resolves the tenant for the current request — the ONLY way
// handlers should read tenant context:
//  1. authenticated user's tenant (from DB via request context),
//  2. X-Tenant-Id header (gateway / tenant subdomain forwarding),
//  3. defaultTenantID.
func getTenantId(r *http.Request) string {
	if u := userFromContext(r); u != nil && strings.TrimSpace(u.TenantID) != "" {
		return strings.TrimSpace(u.TenantID)
	}
	if h := strings.TrimSpace(r.Header.Get("X-Tenant-Id")); h != "" {
		return h
	}
	return defaultTenantID
}

// ========================================================================
// UUID primary keys
// ========================================================================

func newUuid() string {
	return uuid.NewString()
}

// ========================================================================
// Exception handling
// ========================================================================

type AppError struct {
	StatusCode int
	Code       string
	Message    string
}

func (e *AppError) Error() string {
	return fmt.Sprintf("%s: %s", e.Code, e.Message)
}

func badRequest(code, message string) *AppError {
	return &AppError{StatusCode: 400, Code: code, Message: message}
}
func notFound(code, message string) *AppError {
	return &AppError{StatusCode: 404, Code: code, Message: message}
}
func unauthorized(code, message string) *AppError {
	return &AppError{StatusCode: 401, Code: code, Message: message}
}
func forbidden(code, message string) *AppError {
	return &AppError{StatusCode: 403, Code: code, Message: message}
}
func internalError(code, message string) *AppError {
	return &AppError{StatusCode: 500, Code: code, Message: message}
}

func isAppError(err error) *AppError {
	if e, ok := err.(*AppError); ok {
		return e
	}
	return nil
}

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
// Audit log (read/write/delete/add/approve and more)
// ========================================================================

type AuditAction string

const (
	AuditRead     AuditAction = "read"
	AuditCreate   AuditAction = "create"
	AuditUpdate   AuditAction = "update"
	AuditDelete   AuditAction = "delete"
	AuditApprove  AuditAction = "approve"
	AuditReject   AuditAction = "reject"
	AuditLogin    AuditAction = "login"
	AuditLogout   AuditAction = "logout"
	AuditBootstrap AuditAction = "bootstrap_admin"
	AuditDownload AuditAction = "download"
	AuditUpload   AuditAction = "upload"
)

type AuditEntry struct {
	Action    AuditAction
	Entity    string
	EntityID  *string
	ActorID   *string
	ActorRole *string
	IP        *string
	TenantID  *string
	Browser   *string
	Host      *string
	OldValue  any
	NewValue  any
	Metadata  map[string]any
}

func ptrString(s string) *string { return &s }

func auditLog(entry AuditEntry) {
	// Best-effort: audit failures must never break the request.
	ctx, cancel := context.WithTimeout(context.Background(), 2*time.Second)
	defer cancel()
	var actorID, actorRole, ip, entityID, tenantID, browser, host *string
	if entry.ActorID != nil {
		actorID = entry.ActorID
	}
	if entry.ActorRole != nil {
		actorRole = entry.ActorRole
	}
	if entry.IP != nil {
		ip = entry.IP
	}
	if entry.EntityID != nil {
		entityID = entry.EntityID
	}
	if entry.TenantID != nil {
		tenantID = entry.TenantID
	}
	if entry.Browser != nil {
		browser = entry.Browser
	}
	if entry.Host != nil {
		host = entry.Host
	}
	meta := "null"
	if entry.Metadata != nil {
		if b, err := json.Marshal(entry.Metadata); err == nil {
			meta = string(b)
		}
	}
	marshalAny := func(v any) any {
		if v == nil {
			return nil
		}
		b, err := json.Marshal(v)
		if err != nil {
			return nil
		}
		return string(b)
	}
	nowUTC := time.Now().UTC().Format(time.RFC3339Nano)
	_, err := db.ExecContext(ctx,
		`INSERT INTO audit_log (id, action, entity, entity_id, actor_id, actor_role, ip, metadata, created_at,
			tenant_id, client_browser, host, old_value, new_value, created_id, created_date, updated_id, updated_date)
		 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $5, $15, $5, $15)`,
		newUuid(), entry.Action, entry.Entity, entityID, actorID, actorRole, ip, meta,
		nowUTC, tenantID, browser, host, marshalAny(entry.OldValue), marshalAny(entry.NewValue), nowUTC,
	)
	if err != nil {
		fapiLog(LogError, "audit_log insert failed", map[string]any{"action": entry.Action, "entity": entry.Entity, "error": err.Error()})
	}
}

// auditLogFromRequest enriches an audit entry with everything needed for a
// finance-grade trail — tenant, system IP, client browser (User-Agent), host
// and the acting user — then writes it. Prefer this in HTTP handlers; use
// auditLog only for non-request (system) paths.
func auditLogFromRequest(r *http.Request, entry AuditEntry) {
	if entry.IP == nil {
		ip := clientIPFromRequest(r)
		entry.IP = &ip
	}
	if entry.Browser == nil {
		ua := r.UserAgent()
		entry.Browser = &ua
	}
	if entry.Host == nil {
		h := r.Host
		entry.Host = &h
	}
	if entry.TenantID == nil {
		t := getTenantId(r)
		entry.TenantID = &t
	}
	if u := userFromContext(r); u != nil {
		if entry.ActorID == nil {
			entry.ActorID = &u.ID
		}
		if entry.ActorRole == nil {
			role := string(u.Role)
			entry.ActorRole = &role
		}
	}
	auditLog(entry)
}

// logDocumentActivity records every document download/upload with document
// name and size so file movement is auditable end-to-end.
func logDocumentActivity(r *http.Request, action AuditAction, documentName, entity, entityID string, sizeBytes int) {
	entry := AuditEntry{
		Action:   action,
		Entity:   entity,
		EntityID: &entityID,
		Metadata: map[string]any{
			"documentName": documentName,
			"sizeBytes":    sizeBytes,
			"source":       "ui",
		},
	}
	auditLogFromRequest(r, entry)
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
		TenantID:    user.TenantID,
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
		`SELECT id, username, email, full_name, department, role, profile_type, password_hash,
			tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at
		 FROM users WHERE (lower(email) = $1 OR lower(username) = $1) AND deleted_at IS NULL`,
		normalized,
	)
	var u DbUserWithHash
	var role, profile, tenantID, createdID, updatedID string
	var createdDate, updatedDate time.Time
	err := row.Scan(&u.ID, &u.Username, &u.Email, &u.FullName, &u.Department, &role, &profile, &u.PasswordHash,
		&tenantID, &createdID, &updatedID, &createdDate, &updatedDate, &u.CreatedAt)
	if err != nil {
		if err == sql.ErrNoRows {
			return nil, nil
		}
		return nil, err
	}
	u.Role = AppRole(role)
	u.ProfileType = UserProfileType(profile)
	assignUserEnterpriseFields(&u.DbUser, tenantID, createdID, updatedID, createdDate, updatedDate)
	return &u, nil
}

func findUserById(id string) (*DbUser, error) {
	row := db.QueryRow(
		`SELECT id, username, email, full_name, department, role, profile_type,
			tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at
		 FROM users WHERE id = $1 AND deleted_at IS NULL`,
		id,
	)
	var u DbUser
	var role, profile, tenantID, createdID, updatedID string
	var createdDate, updatedDate time.Time
	err := row.Scan(&u.ID, &u.Username, &u.Email, &u.FullName, &u.Department, &role, &profile,
		&tenantID, &createdID, &updatedID, &createdDate, &updatedDate, &u.CreatedAt)
	if err != nil {
		if err == sql.ErrNoRows {
			return nil, nil
		}
		return nil, err
	}
	u.Role = AppRole(role)
	u.ProfileType = UserProfileType(profile)
	assignUserEnterpriseFields(&u, tenantID, createdID, updatedID, createdDate, updatedDate)
	return &u, nil
}

// assignUserEnterpriseFields populates tenant/audit columns scanned from
// TIMESTAMPTZ columns, formatting dates in UTC (RFC3339).
func assignUserEnterpriseFields(u *DbUser, tenantID, createdID, updatedID string, createdDate, updatedDate time.Time) {
	u.TenantID = tenantID
	u.CreatedID = createdID
	u.UpdatedID = updatedID
	u.CreatedDate = createdDate.UTC().Format(time.RFC3339)
	u.UpdatedDate = updatedDate.UTC().Format(time.RFC3339)
}

func countAdmins() (int, error) {
	var cnt int
	err := db.QueryRow(`SELECT COUNT(*) FROM users WHERE role IN ($1, $2) AND deleted_at IS NULL`, RoleTenantAdmin, RoleAdmin).Scan(&cnt)
	return cnt, err
}

func countUsers() (int, error) {
	var cnt int
	err := db.QueryRow(`SELECT COUNT(*) FROM users WHERE deleted_at IS NULL`).Scan(&cnt)
	return cnt, err
}

func countTenantAdmins() (int, error) {
	var cnt int
	err := db.QueryRow(`SELECT COUNT(*) FROM users WHERE role = $1 AND deleted_at IS NULL`, RoleTenantAdmin).Scan(&cnt)
	return cnt, err
}

func createUser(email, fullName, department, username, password string, role AppRole, profileType UserProfileType, tenantID, createdByID string) (*DbUser, error) {
	id := newUuid()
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
	nowUTC := time.Now().UTC()
	createdAt := nowUTC.Format(time.RFC3339)
	tenantID = tenantOrDefault(tenantID)
	if strings.TrimSpace(createdByID) == "" {
		createdByID = id
	}

	_, err := db.Exec(
		`INSERT INTO users (id, username, email, full_name, department, role, profile_type, password_hash,
			tenant_id, created_id, updated_id, created_date, updated_date, created_at)
		 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $10, $11, $11, $12)`,
		id, username, email, fullName, department, role, profile, passwordHash,
		tenantID, createdByID, createdAt, createdAt,
	)
	if err != nil {
		return nil, err
	}
	actorID := id
	auditLog(AuditEntry{
		Action:   AuditCreate,
		Entity:   "users",
		EntityID: &id,
		ActorID:  &actorID,
		ActorRole: ptrString(string(role)),
		Metadata: map[string]any{"email": email, "fullName": fullName},
	})
	return &DbUser{
		ID:          id,
		Username:    username,
		Email:       email,
		FullName:    fullName,
		Department:  department,
		Role:        role,
		ProfileType: profile,
		TenantID:    tenantID,
		CreatedID:   createdByID,
		UpdatedID:   createdByID,
		CreatedDate: createdAt,
		UpdatedDate: createdAt,
		CreatedAt:   createdAt,
	}, nil
}

func registerSessionJti(jti, userID string, expiresAt string) error {
	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()
	_, err := db.ExecContext(ctx, `DELETE FROM sessions WHERE expires_at <= $1`, time.Now().UTC().Format(time.RFC3339))
	if err != nil {
		return err
	}
	_, err = db.ExecContext(ctx,
		`INSERT INTO sessions (token_hash, user_id, expires_at, created_at)
		 VALUES ($1, $2, $3, $4)`,
		hashSessionToken(jti), userID, expiresAt, time.Now().UTC().Format(time.RFC3339),
	)
	if err != nil {
		return err
	}
	return nil
}

func getUserByActiveSessionJti(jti string) (*DbUser, error) {
	tokenHash := hashSessionToken(jti)
	now := time.Now().UTC().Format(time.RFC3339)
	row := db.QueryRow(
		`SELECT u.id, u.username, u.email, u.full_name, u.department, u.role, u.profile_type,
			u.tenant_id, COALESCE(u.created_id, ''), COALESCE(u.updated_id, ''), u.created_date, u.updated_date, u.created_at
		 FROM sessions s JOIN users u ON u.id = s.user_id
		 WHERE s.token_hash = $1 AND s.expires_at > $2 AND u.deleted_at IS NULL`,
		tokenHash, now,
	)
	var u DbUser
	var role, profile, tenantID, createdID, updatedID string
	var createdDate, updatedDate time.Time
	err := row.Scan(&u.ID, &u.Username, &u.Email, &u.FullName, &u.Department, &role, &profile,
		&tenantID, &createdID, &updatedID, &createdDate, &updatedDate, &u.CreatedAt)
	if err != nil {
		if err == sql.ErrNoRows {
			return nil, nil
		}
		return nil, err
	}
	u.Role = AppRole(role)
	u.ProfileType = UserProfileType(profile)
	assignUserEnterpriseFields(&u, tenantID, createdID, updatedID, createdDate, updatedDate)
	return &u, nil
}

func deleteSessionByJti(jti string) {
	if jti == "" {
		return
	}
	db.Exec(`DELETE FROM sessions WHERE token_hash = $1`, hashSessionToken(jti))
	auditLog(AuditEntry{
		Action: AuditLogout,
		Entity: "sessions",
		EntityID: ptrString(jti),
		Metadata: map[string]any{"revoked": true},
	})
}

func updateUserRoleAndProfile(id, fullName, department string, role AppRole, profileType UserProfileType, updatedByID string) (*DbUser, error) {
	existing, err := findUserById(id)
	if err != nil || existing == nil {
		return nil, err
	}
	nextFullName := existing.FullName
	if strings.TrimSpace(fullName) != "" {
		nextFullName = strings.TrimSpace(fullName)
	}
	nextDepartment := existing.Department
	if strings.TrimSpace(department) != "" {
		nextDepartment = strings.TrimSpace(department)
	}
	nextRole := existing.Role
	if role != "" {
		nextRole = role
	}
	nextProfile := existing.ProfileType
	if profileType != "" {
		nextProfile = profileType
	}
	nowUTC := time.Now().UTC().Format(time.RFC3339)
	_, err = db.Exec(
		`UPDATE users SET full_name = $1, department = $2, role = $3, profile_type = $4,
			updated_id = $5, updated_date = $6
		 WHERE id = $7 AND deleted_at IS NULL`,
		nextFullName, nextDepartment, nextRole, nextProfile, updatedByID, nowUTC, id,
	)
	if err != nil {
		return nil, err
	}
	auditLog(AuditEntry{
		Action:   AuditUpdate,
		Entity:   "users",
		EntityID: &id,
		ActorRole: ptrString(string(nextRole)),
		OldValue: map[string]any{
			"fullName": existing.FullName, "department": existing.Department,
			"role": existing.Role, "profileType": existing.ProfileType,
		},
		NewValue: map[string]any{
			"fullName": nextFullName, "department": nextDepartment,
			"role": nextRole, "profileType": nextProfile,
		},
		Metadata: map[string]any{"role": nextRole, "profileType": nextProfile},
	})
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
	_, err = db.Exec(`UPDATE users SET password_hash = $1, role = $2, profile_type = $3 WHERE id = $4`,
		passwordHash, nextRole, nextProfile, userID)
	if err != nil {
		return nil, err
	}
	auditLog(AuditEntry{
		Action:   AuditUpdate,
		Entity:   "users",
		EntityID: &userID,
		Metadata: map[string]any{"passwordChanged": true, "role": nextRole, "profileType": nextProfile},
	})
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
		_, err := db.Exec(`UPDATE users SET role = $1, profile_type = $2, password_hash = $3 WHERE id = $4`,
			RoleTenantAdmin, ProfileStaff, hashPassword(password), existing.ID)
		if err != nil {
			return nil, err
		}
		auditLog(AuditEntry{
			Action:   AuditUpdate,
			Entity:   "users",
			EntityID: &existing.ID,
			ActorRole: ptrString(string(RoleTenantAdmin)),
			Metadata: map[string]any{"envAdminUpsert": true},
		})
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
	return createUser(normalized, normalized, "STJ Tenant Admin", normalized, password, RoleTenantAdmin, ProfileStaff, defaultTenantID, "")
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
	ApiVersion      string `json:"apiVersion"`
	InteractionId   string `json:"interactionId"`
	Service         string `json:"service"`
	Timestamp       string `json:"timestamp"`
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
			ApiVersion:     apiVersion,
			InteractionId:  interactionId,
			Service:        serviceName,
			Timestamp:      time.Now().UTC().Format(time.RFC3339),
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
			ApiVersion:     apiVersion,
			InteractionId:  interactionId,
			Service:        serviceName,
			Timestamp:      time.Now().UTC().Format(time.RFC3339),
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
	CREATE EXTENSION IF NOT EXISTS pgcrypto;
	CREATE TABLE IF NOT EXISTS users (
		id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
		username TEXT UNIQUE NOT NULL,
		email TEXT UNIQUE NOT NULL,
		full_name TEXT NOT NULL,
		department TEXT NOT NULL,
		role TEXT NOT NULL,
		profile_type TEXT NOT NULL DEFAULT 'staff' CHECK (profile_type IN ('staff', 'recruitment', 'visitor')),
		password_hash TEXT NOT NULL,
		tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
		created_id TEXT,
		updated_id TEXT,
		created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
		updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
		created_at TEXT NOT NULL,
		deleted_at TIMESTAMPTZ
	);
	CREATE TABLE IF NOT EXISTS roles (
		id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
		code TEXT NOT NULL,
		label TEXT NOT NULL,
		description TEXT NOT NULL DEFAULT '',
		is_system BOOLEAN NOT NULL DEFAULT false,
		is_active BOOLEAN NOT NULL DEFAULT true,
		tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
		created_id TEXT,
		updated_id TEXT,
		created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
		updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
		created_at TEXT NOT NULL,
		updated_at TEXT NOT NULL,
		deleted_at TIMESTAMPTZ,
		UNIQUE (tenant_id, code)
	);
	CREATE INDEX IF NOT EXISTS idx_roles_code ON roles(lower(code));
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
		created_at TEXT NOT NULL DEFAULT now()
	);
	CREATE TABLE IF NOT EXISTS audit_log (
		id TEXT PRIMARY KEY,
		action TEXT NOT NULL CHECK (action IN ('read','create','update','delete','approve','reject','login','logout','bootstrap_admin','download','upload')),
		entity TEXT NOT NULL,
		entity_id TEXT,
		actor_id TEXT,
		actor_role TEXT,
		ip TEXT,
		metadata TEXT,
		tenant_id TEXT,
		client_browser TEXT,
		host TEXT,
		old_value TEXT,
		new_value TEXT,
		created_id TEXT,
		created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
		updated_id TEXT,
		updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
		created_at TEXT NOT NULL
	);
	CREATE INDEX IF NOT EXISTS idx_audit_log_created ON audit_log(created_at DESC);
	CREATE INDEX IF NOT EXISTS idx_audit_log_entity ON audit_log(entity, entity_id);
	CREATE INDEX IF NOT EXISTS idx_audit_log_actor ON audit_log(actor_id);
	CREATE TABLE IF NOT EXISTS leadership_team (
		id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
		name TEXT NOT NULL,
		title TEXT NOT NULL,
		category TEXT NOT NULL DEFAULT 'executive',
		message TEXT NOT NULL DEFAULT '',
		photo_url TEXT NOT NULL DEFAULT '',
		video_url TEXT NOT NULL DEFAULT '',
		sort_order INTEGER NOT NULL DEFAULT 0,
		is_active BOOLEAN NOT NULL DEFAULT true,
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
	migrateUsersRoleCheck(db)
	seedSystemRoles(db)
}

// migrateUsersRoleCheck prepares existing databases for the central
// data-grid model:
//   - adds users.deleted_at for soft deletes (records are never removed),
//   - drops the legacy users.role CHECK constraint; role validity is now
//     enforced in code against the roles catalog (see roleIsUsable), so new
//     roles added via the Roles grid become assignable immediately.
//
// Best-effort: on SQLite (no pg_constraint) it only adds the column if the
// driver supports it, and logs warnings otherwise.
func migrateUsersRoleCheck(db *sql.DB) {
	// Enterprise columns: tenant scoping + created/updated id & UTC dates.
	stmts := []string{
		`ALTER TABLE users ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ`,
		`ALTER TABLE users ADD COLUMN IF NOT EXISTS tenant_id TEXT NOT NULL DEFAULT 'T20261215000001'`,
		`ALTER TABLE users ADD COLUMN IF NOT EXISTS created_id TEXT`,
		`ALTER TABLE users ADD COLUMN IF NOT EXISTS updated_id TEXT`,
		`ALTER TABLE users ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now()`,
		`ALTER TABLE users ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now()`,
		`ALTER TABLE roles ADD COLUMN IF NOT EXISTS tenant_id TEXT NOT NULL DEFAULT 'T20261215000001'`,
		`ALTER TABLE roles ADD COLUMN IF NOT EXISTS created_id TEXT`,
		`ALTER TABLE roles ADD COLUMN IF NOT EXISTS updated_id TEXT`,
		`ALTER TABLE roles ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now()`,
		`ALTER TABLE roles ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now()`,
		`ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS tenant_id TEXT`,
		`ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS client_browser TEXT`,
		`ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS host TEXT`,
		`ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS old_value TEXT`,
		`ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS new_value TEXT`,
		`ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS created_id TEXT`,
		`ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now()`,
		`ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS updated_id TEXT`,
		`ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now()`,
		`CREATE INDEX IF NOT EXISTS idx_users_deleted_at ON users(deleted_at)`,
		`CREATE INDEX IF NOT EXISTS idx_users_tenant ON users(tenant_id)`,
		`CREATE INDEX IF NOT EXISTS idx_roles_tenant ON roles(tenant_id)`,
		// Backfill enterprise dates from legacy RFC3339 text timestamps.
		`UPDATE users SET created_date = created_at::timestamptz, updated_date = created_at::timestamptz WHERE created_at LIKE '20%'`,
		`UPDATE roles SET created_date = created_at::timestamptz, updated_date = updated_at::timestamptz WHERE created_at LIKE '20%'`,
	}
	for _, s := range stmts {
		if _, err := db.Exec(s); err != nil {
			log.Printf("schema migration warning (%s): %v", s, err)
		}
	}
	// Widen audit_log action CHECK to include download/upload document logs.
	var auditConstraint, auditDef string
	err := db.QueryRow(`
		SELECT conname, pg_get_constraintdef(oid)
		FROM pg_constraint
		WHERE conrelid = 'audit_log'::regclass AND contype = 'c'
		  AND pg_get_constraintdef(oid) LIKE '%bootstrap_admin%'
		LIMIT 1`).Scan(&auditConstraint, &auditDef)
	if err == nil && !strings.Contains(auditDef, "download") {
		if _, err := db.Exec(`ALTER TABLE audit_log DROP CONSTRAINT "` + auditConstraint + `"`); err != nil {
			log.Printf("audit action migration drop warning: %v", err)
		} else if _, err := db.Exec(`ALTER TABLE audit_log ADD CONSTRAINT audit_log_action_check CHECK (action IN ('read','create','update','delete','approve','reject','login','logout','bootstrap_admin','download','upload'))`); err != nil {
			log.Printf("audit action migration add warning: %v", err)
		}
	}
	// Drop the legacy users.role CHECK; catalog validation (roleIsUsable) governs.
	var constraintName, def string
	err = db.QueryRow(`
		SELECT conname, pg_get_constraintdef(oid)
		FROM pg_constraint
		WHERE conrelid = 'users'::regclass AND contype = 'c'
		  AND pg_get_constraintdef(oid) LIKE '%tenantadmin%'
		LIMIT 1`).Scan(&constraintName, &def)
	if err != nil {
		return
	}
	if _, err := db.Exec(`ALTER TABLE users DROP CONSTRAINT "` + constraintName + `"`); err != nil {
		log.Printf("role check migration drop warning: %v", err)
	}
}

// ========================================================================
// Roles Catalog (central data grid)
// ========================================================================

type DbRole struct {
	ID          string `json:"id"`
	Code        string `json:"code"`
	Label       string `json:"label"`
	Description string `json:"description"`
	IsSystem    bool   `json:"isSystem"`
	IsActive    bool   `json:"isActive"`
	UserCount   int    `json:"userCount"`
	TenantID    string `json:"tenantId"`
	CreatedID   string `json:"createdId"`
	UpdatedID   string `json:"updatedId"`
	CreatedDate string `json:"createdDate"`
	UpdatedDate string `json:"updatedDate"`
	CreatedAt   string `json:"createdAt"`
	UpdatedAt   string `json:"updatedAt"`
}

// seedSystemRoles ensures the built-in roles exist in the catalog. Runs on
// every boot; existing rows (including operator edits) are preserved.
func seedSystemRoles(db *sql.DB) {
	now := time.Now().UTC().Format(time.RFC3339)
	seeds := []struct{ code, label, desc string }{
		{"tenantadmin", "Tenant Admin", "Full tenant administration"},
		{"admin", "Admin", "Administrator access"},
		{"approver", "Approver", "Approvals: recruitment, visitor gate pass & CRM"},
		{"customer", "Customer", "Customer portal access"},
		{"vendor", "Vendor", "Supplier / vendor portal access"},
		{"viewer", "Viewer", "Read-only viewer"},
		{"visitor", "Visitor", "Visitor pass portal access"},
	}
	for _, s := range seeds {
		if _, err := db.Exec(
			`INSERT INTO roles (code, label, description, is_system, is_active, tenant_id, created_date, updated_date, created_at, updated_at)
			 VALUES ($1, $2, $3, true, true, $5, $4, $4, $4, $4)
			 ON CONFLICT DO NOTHING`,
			s.code, s.label, s.desc, now, defaultTenantID,
		); err != nil {
			log.Printf("seed role %s warning: %v", s.code, err)
		}
	}
}

// roleIsUsable reports whether a role code exists in the catalog for the
// tenant, is active and not soft-deleted. User create/update validates
// against this instead of a static CHECK constraint so Roles-grid additions
// are assignable at once.
func roleIsUsable(code, tenantID string) (bool, error) {
	var ok bool
	err := db.QueryRow(
		`SELECT EXISTS(SELECT 1 FROM roles WHERE lower(code) = lower($1) AND tenant_id = $2 AND is_active AND deleted_at IS NULL)`,
		strings.TrimSpace(code), tenantOrDefault(tenantID),
	).Scan(&ok)
	return ok, err
}

// validRoleCode enforces ^[a-z][a-z0-9_]{1,30}$ on a normalized role code.
func validRoleCode(code string) bool {
	if len(code) < 2 || len(code) > 31 {
		return false
	}
	for i, ch := range code {
		isLower := ch >= 'a' && ch <= 'z'
		isDigit := ch >= '0' && ch <= '9'
		if i == 0 {
			if !isLower {
				return false
			}
			continue
		}
		if !isLower && !isDigit && ch != '_' {
			return false
		}
	}
	return true
}

const roleSelectSQL = `SELECT r.id, r.code, r.label, r.description, r.is_system, r.is_active,
	r.tenant_id, COALESCE(r.created_id, ''), COALESCE(r.updated_id, ''), r.created_date, r.updated_date, r.created_at, r.updated_at,
	(SELECT COUNT(*) FROM users u WHERE lower(u.role) = lower(r.code) AND u.tenant_id = r.tenant_id AND u.deleted_at IS NULL) AS user_count
	FROM roles r`

func scanRole(row interface{ Scan(dest ...any) error }) (*DbRole, error) {
	var r DbRole
	var createdDate, updatedDate time.Time
	err := row.Scan(&r.ID, &r.Code, &r.Label, &r.Description, &r.IsSystem, &r.IsActive,
		&r.TenantID, &r.CreatedID, &r.UpdatedID, &createdDate, &updatedDate, &r.CreatedAt, &r.UpdatedAt, &r.UserCount)
	if err != nil {
		return nil, err
	}
	r.CreatedDate = createdDate.UTC().Format(time.RFC3339)
	r.UpdatedDate = updatedDate.UTC().Format(time.RFC3339)
	return &r, nil
}

func getRoleById(id, tenantID string) (*DbRole, error) {
	row := db.QueryRow(roleSelectSQL+` WHERE r.id = $1 AND r.tenant_id = $2 AND r.deleted_at IS NULL`, id, tenantOrDefault(tenantID))
	r, err := scanRole(row)
	if err != nil {
		if err == sql.ErrNoRows {
			return nil, nil
		}
		return nil, err
	}
	return r, nil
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
	return role == RoleTenantAdmin || role == RoleAdmin || role == RoleApprover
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
			fapiError(w, 403, "FORBIDDEN_ADMIN", "admin, tenantadmin or approver access required", interactionId)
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
		"authScheme":   "JWT Bearer (HS256 + JWT JTI Revocation)",
		"idFormat":     "UUID v4",
		"database":     "postgres",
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
		jti := newUuid()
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
		auditLog(AuditEntry{
			Action:   AuditLogin,
			Entity:   "users",
			EntityID: &adminUser.ID,
			ActorID:  &adminUser.ID,
			ActorRole: ptrString(string(adminUser.Role)),
			IP:       &clientIP,
			Metadata: map[string]any{"method": "password", "adminViaEnv": true},
		})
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
	jti := newUuid()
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
	auditLog(AuditEntry{
		Action:   AuditLogin,
		Entity:   "users",
		EntityID: &safeUser.ID,
		ActorID:  &safeUser.ID,
		ActorRole: ptrString(string(safeUser.Role)),
		IP:       &clientIP,
		Metadata: map[string]any{"method": "password"},
	})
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

	user, err := createUser(email, fullName, department, email, password, RoleViewer, ProfileStaff, defaultTenantID, "")
	if err != nil {
		fapiLog(LogError, "Failed to create user", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "failed to create user", interactionId)
		return
	}

	jti := newUuid()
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
	auditLog(AuditEntry{
		Action:   AuditCreate,
		Entity:   "users",
		EntityID: &user.ID,
		ActorID:  &user.ID,
		ActorRole: ptrString(string(user.Role)),
		IP:       &clientIP,
		Metadata: map[string]any{"email": user.Email, "fullName": user.FullName},
	})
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

	user, err := createUser(email, fullName, department, email, password, RoleTenantAdmin, ProfileStaff, defaultTenantID, "")
	if err != nil {
		fapiLog(LogError, "Failed to bootstrap admin", map[string]any{"interactionId": interactionId, "error": err.Error()})
		fapiError(w, 500, "INTERNAL_ERROR", "failed to create user", interactionId)
		return
	}

	jti := newUuid()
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
	auditLog(AuditEntry{
		Action:   AuditBootstrap,
		Entity:   "users",
		EntityID: &user.ID,
		ActorID:  &user.ID,
		ActorRole: ptrString(string(user.Role)),
		Metadata: map[string]any{"email": user.Email, "fullName": user.FullName},
	})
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
	switch r.Method {
	case http.MethodGet:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			interactionId := getInteractionId(r)
			tenantID := getTenantId(r)
			users := []DbUser{}
			rows, err := db.Query(`SELECT id, username, email, full_name, department, role, profile_type,
				tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at
				FROM users WHERE deleted_at IS NULL AND tenant_id = $1 ORDER BY created_at DESC`, tenantID)
			if err != nil {
				fapiLog(LogError, "Failed to list users", map[string]any{"interactionId": interactionId, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "database error", interactionId)
				return
			}
			defer rows.Close()
			for rows.Next() {
				var u DbUser
				var role, profile, rowTenantID, createdID, updatedID string
				var createdDate, updatedDate time.Time
				if err := rows.Scan(&u.ID, &u.Username, &u.Email, &u.FullName, &u.Department, &role, &profile,
					&rowTenantID, &createdID, &updatedID, &createdDate, &updatedDate, &u.CreatedAt); err != nil {
					continue
				}
				u.Role = AppRole(role)
				u.ProfileType = UserProfileType(profile)
				assignUserEnterpriseFields(&u, rowTenantID, createdID, updatedID, createdDate, updatedDate)
				users = append(users, u)
			}
			fapiJson(w, 200, map[string]any{
				"ok":       true,
				"tenantId": tenantID,
				"users":    users,
				"count":    len(users),
			}, interactionId)
		}))(w, r)
	case http.MethodPost:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			interactionId := getInteractionId(r)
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
				Email       string          `json:"email"`
				Username    string          `json:"username"`
				FullName    string          `json:"fullName"`
				Department  string          `json:"department"`
				Password    string          `json:"password"`
				Role        AppRole         `json:"role"`
				ProfileType UserProfileType `json:"profileType"`
			}
			if err := json.Unmarshal(body, &payload); err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", interactionId)
				return
			}
			email := sanitizeIdentifier(payload.Email)
			fullName := strings.TrimSpace(payload.FullName)
			department := strings.TrimSpace(payload.Department)
			username := strings.TrimSpace(payload.Username)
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
			if ok, pwdErr := isValidPassword(payload.Password); !ok {
				fapiError(w, 400, "VALIDATION_ERROR", pwdErr, interactionId)
				return
			}
			role := payload.Role
			if role == "" {
				role = RoleViewer
			}
			tenantID := getTenantId(r)
			if usable, _ := roleIsUsable(string(role), tenantID); !usable {
				fapiError(w, 400, "INVALID_ROLE", "role is not defined or inactive for this tenant", interactionId)
				return
			}
			if existing, _ := findUserByIdentifier(email); existing != nil {
				fapiError(w, 409, "DUPLICATE_ACCOUNT", "this email is already registered", interactionId)
				return
			}
			actorID := ""
			if actor := userFromContext(r); actor != nil {
				actorID = actor.ID
			}
			if department == "" {
				department = "Embedded R&D (Okhla HQ)"
			}
			user, err := createUser(email, fullName, department, username, payload.Password, role, payload.ProfileType, tenantID, actorID)
			if err != nil {
				fapiLog(LogError, "Failed to create user", map[string]any{"interactionId": interactionId, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to create user", interactionId)
				return
			}
			auditLogFromRequest(r, AuditEntry{
				Action:   AuditCreate,
				Entity:   "users",
				EntityID: &user.ID,
				NewValue: map[string]any{"email": user.Email, "role": user.Role, "profileType": user.ProfileType},
				Metadata: map[string]any{"via": "settings/users POST"},
			})
			fapiJson(w, 201, map[string]any{
				"ok":   true,
				"user": user,
			}, interactionId)
		}))(w, r)
	default:
		interactionId := getInteractionId(r)
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "GET or POST required", interactionId)
	}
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
				FullName    string          `json:"fullName"`
				Department  string          `json:"department"`
				Role        AppRole         `json:"role"`
				ProfileType UserProfileType `json:"profileType"`
			}
			if err := json.Unmarshal(body, &payload); err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", interactionId)
				return
			}
			tenantID := getTenantId(r)
			target, terr := findUserById(id)
			if terr != nil || target == nil || tenantOrDefault(target.TenantID) != tenantID {
				fapiError(w, 404, "USER_NOT_FOUND", "user not found", interactionId)
				return
			}
			if payload.Role != "" {
				if usable, _ := roleIsUsable(string(payload.Role), tenantID); !usable {
					fapiError(w, 400, "INVALID_ROLE", "role is not defined or inactive for this tenant", interactionId)
					return
				}
			}
			actorID := ""
			if actor := userFromContext(r); actor != nil {
				actorID = actor.ID
			}
			updated, err := updateUserRoleAndProfile(id, payload.FullName, payload.Department, payload.Role, payload.ProfileType, actorID)
			if err != nil {
				fapiLog(LogError, "Failed to update user", map[string]any{"interactionId": interactionId, "userId": id, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to update user", interactionId)
				return
			}
			if updated == nil {
				fapiError(w, 404, "USER_NOT_FOUND", "user not found", interactionId)
				return
			}
			auditLogFromRequest(r, AuditEntry{
				Action:   AuditUpdate,
				Entity:   "users",
				EntityID: &id,
				OldValue: map[string]any{
					"fullName": target.FullName, "department": target.Department,
					"role": target.Role, "profileType": target.ProfileType,
				},
				NewValue: map[string]any{
					"fullName": updated.FullName, "department": updated.Department,
					"role": updated.Role, "profileType": updated.ProfileType,
				},
				Metadata: map[string]any{"via": "settings/users PATCH"},
			})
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
			if err != nil || target == nil || tenantOrDefault(target.TenantID) != getTenantId(r) {
				fapiError(w, 404, "USER_NOT_FOUND", "user not found", interactionId)
				return
			}
			if target.Role == RoleTenantAdmin && cnt <= 1 {
				fapiError(w, 409, "LAST_TENANT_ADMIN", "cannot delete the only remaining TenantAdmin", interactionId)
				return
			}
			actorID := ""
			if actor := userFromContext(r); actor != nil {
				actorID = actor.ID
			}
			nowUTC := time.Now().UTC().Format(time.RFC3339)
			// Soft delete only: the row is retained (deleted_at stamped) so
			// history/audit joins stay intact; login & sessions are revoked.
			_, err = db.Exec(`UPDATE users SET deleted_at = now(), updated_id = $2, updated_date = $3
				WHERE id = $1 AND deleted_at IS NULL`, id, actorID, nowUTC)
			if err != nil {
				fapiLog(LogError, "Failed to soft delete user", map[string]any{"interactionId": interactionId, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to delete user", interactionId)
				return
			}
			_, _ = db.Exec(`DELETE FROM sessions WHERE user_id = $1`, id)
			auditLogFromRequest(r, AuditEntry{
				Action:   AuditDelete,
				Entity:   "users",
				EntityID: &id,
				OldValue: map[string]any{
					"email": target.Email, "fullName": target.FullName,
					"role": target.Role, "profileType": target.ProfileType,
				},
				Metadata: map[string]any{"softDelete": true, "deletedRole": target.Role, "deletedEmail": target.Email},
			})
			fapiLog(LogInfo, "User soft deleted", map[string]any{"interactionId": interactionId, "userId": id})
			fapiJson(w, 200, map[string]any{
				"ok":          true,
				"id":          id,
				"softDeleted": true,
				"message":     "User soft deleted; record retained in database",
			}, interactionId)
		}))(w, r)
	default:
		interactionId := getInteractionId(r)
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "PATCH or DELETE required", interactionId)
	}
}

// ========================================================================
// Roles Catalog Handlers (central data grid)
// ========================================================================

func handleRolesSettings(w http.ResponseWriter, r *http.Request) {
	switch r.Method {
	case http.MethodGet:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			interactionId := getInteractionId(r)
			tenantID := getTenantId(r)
			roles := []DbRole{}
			rows, err := db.Query(roleSelectSQL+` WHERE r.deleted_at IS NULL AND r.tenant_id = $1 ORDER BY r.is_system DESC, r.code ASC`, tenantID)
			if err != nil {
				fapiLog(LogError, "Failed to list roles", map[string]any{"interactionId": interactionId, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "database error", interactionId)
				return
			}
			defer rows.Close()
			for rows.Next() {
				role, err := scanRole(rows)
				if err != nil {
					continue
				}
				roles = append(roles, *role)
			}
			fapiJson(w, 200, map[string]any{
				"ok":       true,
				"tenantId": tenantID,
				"roles":    roles,
				"count":    len(roles),
			}, interactionId)
		}))(w, r)
	case http.MethodPost:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			interactionId := getInteractionId(r)
			body, err := io.ReadAll(r.Body)
			if err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid request body", interactionId)
				return
			}
			if len(body) > 16*1024 {
				fapiError(w, 413, "PAYLOAD_TOO_LARGE", "request body too large", interactionId)
				return
			}
			var payload struct {
				Code        string `json:"code"`
				Label       string `json:"label"`
				Description string `json:"description"`
			}
			if err := json.Unmarshal(body, &payload); err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", interactionId)
				return
			}
			code := strings.ToLower(strings.TrimSpace(payload.Code))
			label := strings.TrimSpace(payload.Label)
			description := strings.TrimSpace(payload.Description)
			if !validRoleCode(code) {
				fapiError(w, 400, "VALIDATION_ERROR", "role code must match ^[a-z][a-z0-9_]{1,30}$", interactionId)
				return
			}
			if label == "" || len(label) > 80 {
				fapiError(w, 400, "VALIDATION_ERROR", "label required (max 80 chars)", interactionId)
				return
			}
			if len(description) > 500 {
				fapiError(w, 400, "VALIDATION_ERROR", "description too long (max 500 chars)", interactionId)
				return
			}
			tenantID := getTenantId(r)
			actorID := ""
			if actor := userFromContext(r); actor != nil {
				actorID = actor.ID
			}
			nowUTC := time.Now().UTC().Format(time.RFC3339)

			// Existing (possibly soft-deleted) role with same code?
			var existingID string
			var existingDeleted bool
			qerr := db.QueryRow(`SELECT id, deleted_at IS NOT NULL FROM roles WHERE lower(code) = $1 AND tenant_id = $2`, code, tenantID).Scan(&existingID, &existingDeleted)
			if qerr == nil {
				if !existingDeleted {
					fapiError(w, 409, "DUPLICATE_ROLE", "a role with this code already exists", interactionId)
					return
				}
				// Resurrect soft-deleted role instead of inserting a duplicate.
				if _, err := db.Exec(`UPDATE roles SET label = $2, description = $3, is_active = true, deleted_at = NULL,
					updated_id = $4, updated_date = $5, updated_at = $5 WHERE id = $1`,
					existingID, label, description, actorID, nowUTC); err != nil {
					fapiLog(LogError, "Failed to restore role", map[string]any{"interactionId": interactionId, "error": err.Error()})
					fapiError(w, 500, "INTERNAL_ERROR", "failed to create role", interactionId)
					return
				}
				role, _ := getRoleById(existingID, tenantID)
				auditLogFromRequest(r, AuditEntry{
					Action:   AuditCreate,
					Entity:   "roles",
					EntityID: &existingID,
					NewValue: map[string]any{"code": code, "label": label, "description": description},
					Metadata: map[string]any{"restored": true},
				})
				fapiJson(w, 201, map[string]any{"ok": true, "role": role}, interactionId)
				return
			}

			newID := newUuid()
			if _, err := db.Exec(`INSERT INTO roles (id, code, label, description, is_system, is_active,
				tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
				VALUES ($1, $2, $3, $4, false, true, $5, $6, $6, $7, $7, $7, $7)`,
				newID, code, label, description, tenantID, actorID, nowUTC); err != nil {
				fapiLog(LogError, "Failed to create role", map[string]any{"interactionId": interactionId, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to create role", interactionId)
				return
			}
			role, _ := getRoleById(newID, tenantID)
			auditLogFromRequest(r, AuditEntry{
				Action:   AuditCreate,
				Entity:   "roles",
				EntityID: &newID,
				NewValue: map[string]any{"code": code, "label": label, "description": description},
			})
			fapiJson(w, 201, map[string]any{"ok": true, "role": role}, interactionId)
		}))(w, r)
	default:
		interactionId := getInteractionId(r)
		fapiError(w, 405, "METHOD_NOT_ALLOWED", "GET or POST required", interactionId)
	}
}

func handleRoleById(w http.ResponseWriter, r *http.Request) {
	id := strings.TrimPrefix(r.URL.Path, "/api/v3/settings/roles/")
	if id == "" || id == "/" {
		interactionId := getInteractionId(r)
		fapiError(w, 404, "ROLE_NOT_FOUND", "role not found", interactionId)
		return
	}

	switch r.Method {
	case http.MethodPatch:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			interactionId := getInteractionId(r)
			tenantID := getTenantId(r)
			existing, _ := getRoleById(id, tenantID)
			if existing == nil {
				fapiError(w, 404, "ROLE_NOT_FOUND", "role not found", interactionId)
				return
			}
			body, err := io.ReadAll(r.Body)
			if err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid request body", interactionId)
				return
			}
			var payload struct {
				Label       *string `json:"label"`
				Description *string `json:"description"`
				IsActive    *bool   `json:"isActive"`
			}
			if err := json.Unmarshal(body, &payload); err != nil {
				fapiError(w, 400, "VALIDATION_ERROR", "invalid JSON", interactionId)
				return
			}
			nextLabel, nextDesc, nextActive := existing.Label, existing.Description, existing.IsActive
			if payload.Label != nil {
				nextLabel = strings.TrimSpace(*payload.Label)
				if nextLabel == "" || len(nextLabel) > 80 {
					fapiError(w, 400, "VALIDATION_ERROR", "label required (max 80 chars)", interactionId)
					return
				}
			}
			if payload.Description != nil {
				nextDesc = strings.TrimSpace(*payload.Description)
				if len(nextDesc) > 500 {
					fapiError(w, 400, "VALIDATION_ERROR", "description too long (max 500 chars)", interactionId)
					return
				}
			}
			if payload.IsActive != nil {
				nextActive = *payload.IsActive
			}
			actorID := ""
			if actor := userFromContext(r); actor != nil {
				actorID = actor.ID
			}
			nowUTC := time.Now().UTC().Format(time.RFC3339)
			if _, err := db.Exec(`UPDATE roles SET label = $2, description = $3, is_active = $4,
				updated_id = $5, updated_date = $6, updated_at = $6
				WHERE id = $1 AND tenant_id = $7 AND deleted_at IS NULL`,
				id, nextLabel, nextDesc, nextActive, actorID, nowUTC, tenantID); err != nil {
				fapiLog(LogError, "Failed to update role", map[string]any{"interactionId": interactionId, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to update role", interactionId)
				return
			}
			updated, _ := getRoleById(id, tenantID)
			auditLogFromRequest(r, AuditEntry{
				Action:   AuditUpdate,
				Entity:   "roles",
				EntityID: &id,
				OldValue: map[string]any{"label": existing.Label, "description": existing.Description, "isActive": existing.IsActive},
				NewValue: map[string]any{"label": nextLabel, "description": nextDesc, "isActive": nextActive},
			})
			fapiJson(w, 200, map[string]any{"ok": true, "role": updated}, interactionId)
		}))(w, r)
	case http.MethodDelete:
		adminMiddleware(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			interactionId := getInteractionId(r)
			tenantID := getTenantId(r)
			existing, _ := getRoleById(id, tenantID)
			if existing == nil {
				fapiError(w, 404, "ROLE_NOT_FOUND", "role not found", interactionId)
				return
			}
			if existing.IsSystem {
				fapiError(w, 409, "SYSTEM_ROLE", "system roles cannot be deleted", interactionId)
				return
			}
			if existing.UserCount > 0 {
				fapiError(w, 409, "ROLE_IN_USE", "role has assigned users and cannot be deleted", interactionId)
				return
			}
			actorID := ""
			if actor := userFromContext(r); actor != nil {
				actorID = actor.ID
			}
			nowUTC := time.Now().UTC().Format(time.RFC3339)
			// Soft delete only: record retained for audit/history joins.
			if _, err := db.Exec(`UPDATE roles SET deleted_at = now(), updated_id = $2, updated_date = $3, updated_at = $3
				WHERE id = $1 AND tenant_id = $4 AND deleted_at IS NULL`,
				id, actorID, nowUTC, tenantID); err != nil {
				fapiLog(LogError, "Failed to soft delete role", map[string]any{"interactionId": interactionId, "error": err.Error()})
				fapiError(w, 500, "INTERNAL_ERROR", "failed to delete role", interactionId)
				return
			}
			auditLogFromRequest(r, AuditEntry{
				Action:   AuditDelete,
				Entity:   "roles",
				EntityID: &id,
				OldValue: map[string]any{"code": existing.Code, "label": existing.Label},
				Metadata: map[string]any{"softDelete": true},
			})
			fapiJson(w, 200, map[string]any{
				"ok":          true,
				"id":          id,
				"softDeleted": true,
				"message":     "Role soft deleted; record retained in database",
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
				if _, err := db.Exec(`INSERT INTO app_meta (key, value) VALUES ($1, $2) ON CONFLICT(key) DO UPDATE SET value = excluded.value`, k, v); err != nil {
					fapiLog(LogError, "Failed to save SMTP setting", map[string]any{"interactionId": iid, "key": k, "error": err.Error()})
					fapiError(w, 500, "INTERNAL_ERROR", "failed to save setting", iid)
					return
				}
			}
			actorID := "system"
			auditLog(AuditEntry{
				Action:   AuditUpdate,
				Entity:   "settings",
				EntityID: ptrString("smtp"),
				ActorID:  &actorID,
				Metadata: map[string]any{"keys": []string{"smtp_host", "smtp_port", "smtp_username", "smtp_from", "smtp_secure"}},
			})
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
	rows, err := db.Query(`SELECT key, value FROM app_meta WHERE key LIKE $1`, prefix+"%")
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
		var isActive bool
		if err := rows.Scan(&m.ID, &m.Name, &m.Title, &m.Category, &m.Message, &m.PhotoURL, &m.VideoURL, &m.SortOrder, &isActive, &m.CreatedAt, &m.UpdatedAt); err != nil {
			continue
		}
		m.IsActive = isActive
		members = append(members, m)
	}
	if members == nil {
		members = []LeadershipMember{}
	}
	return members, nil
}

func upsertLeadershipMember(id, name, title, category, message, photoUrl, videoUrl string, sortOrder int, isActive bool) (*LeadershipMember, error) {
	now := time.Now().UTC().Format(time.RFC3339)
	if id == "" {
		id = newUuid()
		_, err := db.Exec(`INSERT INTO leadership_team (id, name, title, category, message, photo_url, video_url, sort_order, is_active, created_at, updated_at) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11)`,
			id, name, title, category, message, photoUrl, videoUrl, sortOrder, isActive, now, now)
		if err != nil {
			return nil, err
		}
	} else {
		_, err := db.Exec(`UPDATE leadership_team SET name = $1, title = $2, category = $3, message = $4, photo_url = $5, video_url = $6, sort_order = $7, is_active = $8, updated_at = $9 WHERE id = $10`,
			name, title, category, message, photoUrl, videoUrl, sortOrder, isActive, now, id)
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
			auditLog(AuditEntry{
				Action:   AuditUpdate,
				Entity:   "leadership_team",
				EntityID: &id,
				Metadata: map[string]any{"name": name, "title": title, "category": category},
			})
			return &m, nil
		}
	}
	return nil, fmt.Errorf("leadership member not found after upsert: %s", id)
}

func deleteLeadershipMember(id string) error {
	_, err := db.Exec(`DELETE FROM leadership_team WHERE id = $1`, id)
	if err != nil {
		return err
	}
	auditLog(AuditEntry{
		Action:   AuditDelete,
		Entity:   "leadership_team",
		EntityID: &id,
		Metadata: map[string]any{"deleted": true},
	})
	return nil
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
			if strings.TrimSpace(payload.PhotoURL) != "" {
				docName := payload.PhotoURL
				if idx := strings.LastIndex(docName, "/"); idx >= 0 {
					docName = docName[idx+1:]
				}
				logDocumentActivity(r, AuditUpload, docName, "leadership_team", m.ID, len(payload.PhotoURL))
			}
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
			if strings.TrimSpace(payload.PhotoURL) != "" {
				docName := payload.PhotoURL
				if idx := strings.LastIndex(docName, "/"); idx >= 0 {
					docName = docName[idx+1:]
				}
				logDocumentActivity(r, AuditUpload, docName, "leadership_team", m.ID, len(payload.PhotoURL))
			}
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

	cfg := loadDbConfig()

	var err error
	db, err = sql.Open("postgres", cfg.dsn())
	if err != nil {
		log.Fatalf("failed to open database: %v", err)
	}
	defer db.Close()
	db.SetMaxOpenConns(10)
	db.SetMaxIdleConns(2)
	db.SetConnMaxLifetime(5 * time.Minute)

	if err := db.Ping(); err != nil {
		log.Fatalf("failed to ping database: %v", err)
	}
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
	mux.HandleFunc("/api/v3/settings/roles", handleRolesSettings)
	mux.HandleFunc("/api/v3/settings/roles/", handleRoleById)
	mux.HandleFunc("/api/v3/settings/smtp", handleSmtpSettings)
	mux.HandleFunc("/api/v3/settings/leadership", handleLeadershipSettings)
	mux.HandleFunc("/api/v3/settings/leadership/", handleLeadershipSettings)
	mux.HandleFunc("/api/v3/settings", handleGeneralSettings)
	mux.HandleFunc("/health", handleHealth)

	handler := recoveryMiddleware(securityHeadersMiddleware(loggingMiddleware(corsMiddleware(mux))))

	addr := fmt.Sprintf("0.0.0.0:%s", port)
	fapiLog(LogInfo, "SAVIOR Go Auth Service starting", map[string]any{
		"address": addr,
		"port":    port,
		"service": serviceName,
		"version": apiVersion,
		"database": "postgres",
	})
	if err := http.ListenAndServe(addr, handler); err != nil {
		fapiLog(LogError, "Server failed to start", map[string]any{"error": err.Error()})
		log.Fatalf("server failed: %v", err)
	}
}
