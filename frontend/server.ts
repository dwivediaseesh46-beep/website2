import 'dotenv/config';
import express, { NextFunction, Request, Response, Router } from 'express';
import crypto from 'crypto';
import http from 'http';
import path from 'path';
import { fileURLToPath } from 'url';
import { GoogleGenAI } from '@google/genai';
import {
  AppRole,
  approveVisitorPass,
  CandidateDocCategory,
  confirmCandidateApplicationInterview,
  confirmVisitorPassSubmission,
  countTenantAdmins,
  countUsers,
  DbCandidateApplication,
  DbCandidateDocument,
  DbEmailDispatch,
  DbEmployeeMedia,
  DbInterviewSchedule,
  DbSubmissionRecord,
  DbVacancy,
  DbVisitorPass,
  deleteCandidateDocumentById,
  deleteEmployeeMediaById,
  deleteVacancyById,
  findCandidateApplicationById,
  findCandidateDocumentById,
  findEmployeeMediaById,
  findVacancyById,
  findVisitorPassById,
  getIdempotentResponse,
  insertCandidateApplication,
  insertCandidateDocument,
  insertEmailDispatch,
  insertEmployeeMedia,
  insertSubmission,
  insertVacancy,
  insertVisitorPass,
  rejectVisitorPass,
  listAllUsers,
  listCandidateApplications,
  listCandidateApplicationsByUserId,
  listCandidateDocumentsByApplication,
  listCandidateDocumentsByUser,
  listEmailDispatches,
  listEmployeeMedia,
  listInterviewSchedules,
  listInterviewSchedulesByUserId,
  listSubmissions,
  listVacancies,
  listVisitorPasses,
  listVisitorPassesByUserId,
  sanitizeMediaDataUrl,
  sanitizePhotoDataUrl,
  saveIdempotentResponse,
  submitSelfAssessment,
  listSelfAssessments,
  getSelfAssessmentById,
  listAssessmentMasters,
  getAssessmentMasterById,
  createAssessmentMaster,
  updateAssessmentMaster,
  deleteAssessmentMaster,
  updateVacancyStatus,
  upsertInterviewSchedule,
  UserProfileType,
  UpdateAssessmentMasterInput,
} from './db.ts';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

const PORT = Number(process.env.PORT || 5173);
const isProduction = process.env.NODE_ENV === 'production';

// JWT HS256 signing key read from server env with runtime CSPRNG fallback (never hardcoded)
const JWT_SIGNING_SECRET =
  process.env.SAVIOR_JWT_SECRET?.trim() || crypto.randomBytes(32).toString('hex');
const JWT_ISSUER = 'savior-stj-fapi-3.0';
const JWT_AUDIENCE = 'savior-enterprise-api';
const FAPI_API_VERSION = '3.0.0';
const UUID_V4_RE =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

interface JwtClaims {
  sub: string;
  jti: string;
  iss: string;
  aud: string;
  role: AppRole;
  profileType: UserProfileType;
  username: string;
  iat: number;
  exp: number;
}

function base64UrlEncode(input: Buffer | string): string {
  const buf = typeof input === 'string' ? Buffer.from(input, 'utf8') : input;
  return buf.toString('base64').replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '');
}

function base64UrlDecode(segment: string): Buffer {
  const normalized = segment.replace(/-/g, '+').replace(/_/g, '/');
  const pad = normalized.length % 4 === 0 ? '' : '='.repeat(4 - (normalized.length % 4));
  return Buffer.from(normalized + pad, 'base64');
}

const GO_AUTH_BASE = process.env.GO_AUTH_BASE || 'http://localhost:8089';

interface GoUser {
  id: string;
  username: string;
  email: string;
  fullName: string;
  department: string;
  role: string;
  profileType: string;
  createdAt: string;
}

interface GoAuthStatus {
  ok: boolean;
  data: {
    hasAdmin: boolean;
    envAdminConfigured: boolean;
    userCount: number;
  };
}

interface GoUserLookup {
  ok: boolean;
  data: {
    exists: boolean;
    user: GoUser | null;
  };
}

async function goAuthFetch(path: string, token?: string, body?: unknown): Promise<globalThis.Response> {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
  };
  if (token) headers.Authorization = `Bearer ${token}`;
  return fetch(`${GO_AUTH_BASE}${path}`, {
    method: body ? 'POST' : 'GET',
    headers,
    ...(body ? { body: JSON.stringify(body) } : {}),
  });
}

async function goLookupUserByEmail(email: string): Promise<GoUser | null> {
  try {
    const res = await fetch(`${GO_AUTH_BASE}/api/v3/users/lookup?email=${encodeURIComponent(email)}`);
    if (!res.ok) return null;
    const data: GoUserLookup = await res.json();
    return data.data?.exists ? data.data.user : null;
  } catch {
    return null;
  }
}

async function goRegisterUser(input: {
  email: string;
  fullName: string;
  department: string;
  password: string;
}): Promise<{ ok: boolean; user?: GoUser; error?: string }> {
  try {
    const res = await goAuthFetch('/api/v3/auth/register', undefined, input);
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      return { ok: false, error: err.error || 'Registration failed' };
    }
    const data = await res.json();
    return { ok: true, user: data.data?.user };
  } catch {
    return { ok: false, error: 'Unable to reach authentication server' };
  }
}

async function goVerifySession(token: string): Promise<{ ok: boolean; user?: GoUser }> {
  try {
    const res = await goAuthFetch('/api/v3/auth/me', token);
    if (!res.ok) return { ok: false };
    const data = await res.json();
    return { ok: true, user: data.data?.user };
  } catch {
    return { ok: false };
  }
}

async function goAuthenticate(req: Request, res: Response): Promise<GoUser | null> {
  const header = req.headers.authorization;
  if (!header || !header.startsWith('Bearer ')) {
    fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
    return null;
  }
  const token = header.slice(7).trim();
  const session = await goVerifySession(token);
  if (!session.ok || !session.user) {
    fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
    return null;
  }
  return session.user;
}

function isInternalStaff(user: { role: string; profileType: string }): boolean {
  return user.profileType === 'staff' && user.role !== 'visitor';
}

function isAdminOrTenantAdmin(role: string): boolean {
  return role === 'tenantadmin' || role === 'admin';
}

function safeEqualText(a: string, b: string): boolean {
  const bufA = Buffer.from(a, 'utf8');
  const bufB = Buffer.from(b, 'utf8');
  if (bufA.length !== bufB.length) return false;
  return crypto.timingSafeEqual(bufA, bufB);
}

function generateTemporaryPassword(): string {
  // High-entropy temporary credential issued during HR / Gate approval
  const token = crypto.randomBytes(6).toString('base64url');
  return `Stj#${token}9`;
}

function generateUniqueUsername(prefix: string, fullName: string): string {
  const slug = fullName
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '')
    .slice(0, 8) || 'user';
  const rand = crypto.randomBytes(2).toString('hex');
  return `${prefix}_${slug}_${rand}`;
}

interface FapiLocals {
  interactionId: string;
}

function getInteractionId(res: Response): string {
  const locals = res.locals as Partial<FapiLocals>;
  return locals.interactionId || crypto.randomUUID();
}

function fapiJson(
  res: Response,
  statusCode: number,
  body: Record<string, unknown>
): void {
  res.status(statusCode).json({
    apiVersion: FAPI_API_VERSION,
    interactionId: getInteractionId(res),
    ...body,
  });
}

function fapiError(
  res: Response,
  statusCode: number,
  code: string,
  message: string
): void {
  res.status(statusCode).json({
    ok: false,
    apiVersion: FAPI_API_VERSION,
    interactionId: getInteractionId(res),
    status: statusCode,
    code,
    error: message,
  });
}

function fapiV3Middleware(req: Request, res: Response, next: NextFunction): void {
  const rawInteraction = req.headers['x-fapi-interaction-id'];
  const interactionId =
    typeof rawInteraction === 'string' && UUID_V4_RE.test(rawInteraction.trim())
      ? rawInteraction.trim()
      : crypto.randomUUID();

  (res.locals as FapiLocals).interactionId = interactionId;
  res.setHeader('x-fapi-interaction-id', interactionId);
  res.setHeader('x-fapi-api-version', FAPI_API_VERSION);
  res.setHeader('x-content-type-options', 'nosniff');
  res.setHeader('cache-control', 'no-store');

  const rawCustomerIp = req.headers['x-fapi-customer-ip-address'];
  if (typeof rawCustomerIp === 'string' && rawCustomerIp.trim()) {
    res.setHeader('x-fapi-customer-ip-address', rawCustomerIp.trim().slice(0, 64));
  }

  next();
}

function checkIdempotency(
  req: Request,
  userId: string
): { key: string; cached: { statusCode: number; body: Record<string, unknown> } | null } | null {
  const raw = req.headers['idempotency-key'] ?? req.headers['x-idempotency-key'];
  if (typeof raw !== 'string' || !raw.trim()) return null;
  const key = raw.trim().slice(0, 128);
  const cached = getIdempotentResponse(key, req.method, req.path, userId);
  return { key, cached };
}

const SAVIOR_SYSTEM_INSTRUCTION = `You are the SAVIOR Enterprise Solutions Copilot for STJ Electronics Pvt. Ltd. (established 1984, headquarters at X-51 Okhla Industrial Area Phase-2, New Delhi - 110020, India; phone +91 11 6564 6000 / +91 11 4981 6000).

100% In-House STJ Electronics Engineering (Hardware to Software — Zero Outsourcing):
- Everything from hardware PCB schematics and embedded firmware to all software applications, mobile apps, and integration APIs is developed exclusively in-house by STJ Electronics Pvt. Ltd.
- 40+ years of indigenous in-house biometric hardware & software R&D and manufacturing in India.
- Scale: 30,000+ site installations, 15,000+ enterprise AMC customers, 50+ regional support hubs across India.
- ISO Certified: ISO 9000 (Quality Management) and ISO 27000 (Information Security); CRISIL SE1A rated since 2005.
- NIST 805 Standard Qualified using Zero-Trust Architecture (ZTA), DPDP Act 2023 compliant, TLS 1.2/1.3, PQC compliant, Finance-Grade API 3.0 standard with UUID v4 identifiers and JWT Bearer authentication.
- Enterprise portals include Employee Zone (4 RBAC roles: tenantadmin, admin, viewer, visitor), Recruitment Candidate Portal (with HR interview confirmation, document upload, and interview calendar sync), and Visitor Pass Gate Portal (with request, admin approval, emailed credentials link, photo + visit hours confirmation).`;

function buildApiRouter(): Router {
  const router = Router();
  router.use(fapiV3Middleware);

  router.get('/health', (_req: Request, res: Response) => {
    fapiJson(res, 200, {
      ok: true,
      service: 'savior-enterprise-app',
      storage: 'sqlite',
      apiStandard: 'Finance-Grade API 3.0',
      authScheme: 'JWT Bearer (HS256 + SQLite JTI Revocation)',
      idFormat: 'RFC 4122 UUID v4',
    });
  });

  router.get('/.well-known/fapi-profile', (_req: Request, res: Response) => {
    fapiJson(res, 200, {
      ok: true,
      fapiVersion: FAPI_API_VERSION,
      issuer: JWT_ISSUER,
      audience: JWT_AUDIENCE,
      signingAlgorithm: 'HS256',
      roles: ['tenantadmin', 'admin', 'viewer', 'visitor'],
      profiles: ['staff', 'recruitment', 'visitor'],
      idFormat: 'UUIDv4',
    });
  });

  /* ======================================================================
   * Authentication & JWT Bearer Session Routes
   * ==================================================================== */
  // NOTE: Auth endpoints (/auth/*) are now handled by the Go Auth Service
  // running on port 8080. The frontend calls it directly via AUTH_BASE.
  // This Node server no longer mounts auth routes.

  /* ======================================================================
   * 4-Role User & Profile Governance (TenantAdmin / Admin)
   * ==================================================================== */

  router.get('/users', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(res, 403, 'FORBIDDEN', 'Admin or TenantAdmin access required to view user directory.');
      return;
    }
    const users = listAllUsers(200);
    fapiJson(res, 200, { ok: true, count: users.length, users });
  });

  router.post('/users', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (session.role !== 'tenantadmin') {
      fapiError(
        res,
        403,
        'FORBIDDEN_TENANT_ADMIN',
        'Only TenantAdmin can provision accounts with arbitrary RBAC roles.'
      );
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const email = typeof body.email === 'string' ? body.email.trim().toLowerCase() : '';
    const username =
      typeof body.username === 'string' && body.username.trim()
        ? body.username.trim().toLowerCase()
        : email;
    const fullName = typeof body.fullName === 'string' ? body.fullName.trim() : '';
    const department =
      typeof body.department === 'string' && body.department.trim()
        ? body.department.trim()
        : 'Embedded R&D (Okhla HQ)';
    const password = typeof body.password === 'string' ? body.password : '';
    const roleRaw = body.role;
    const role: AppRole | null =
      roleRaw === 'tenantadmin' ||
      roleRaw === 'admin' ||
      roleRaw === 'viewer' ||
      roleRaw === 'visitor'
        ? roleRaw
        : null;
    const profileRaw = body.profileType;
    const profileType: UserProfileType =
      profileRaw === 'recruitment' || profileRaw === 'visitor' || profileRaw === 'staff'
        ? profileRaw
        : role === 'visitor'
          ? 'visitor'
          : 'staff';

    if (!email || !email.includes('@') || !fullName || password.length < 8 || !role) {
      fapiError(
        res,
        400,
        'VALIDATION_ERROR',
        'Valid email, full name, role (tenantadmin/admin/viewer/visitor), and password (min 8 chars) are required.'
      );
      return;
    }

    if ((await goLookupUserByEmail(email)) || (await goLookupUserByEmail(username))) {
      fapiError(res, 409, 'DUPLICATE_ACCOUNT', 'Email or username already exists.');
      return;
    }

    const created = await goRegisterUser({
      email,
      fullName: fullName.slice(0, 120),
      department: department.slice(0, 120),
      password,
    });
    if (!created.ok || !created.user) {
      fapiError(res, 400, 'VALIDATION_ERROR', created.error || 'Failed to create user.');
      return;
    }
    fapiJson(res, 201, { ok: true, user: created.user });
  });

  router.patch('/users/:id/role', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (session.role !== 'tenantadmin') {
      fapiError(
        res,
        403,
        'FORBIDDEN_TENANT_ADMIN',
        'Only TenantAdmin can modify RBAC roles and profile types.'
      );
      return;
    }

    const { id } = req.params;
    const body = (req.body ?? {}) as Record<string, unknown>;
    const roleRaw = body.role;
    const nextRole: AppRole | null =
      roleRaw === 'tenantadmin' ||
      roleRaw === 'admin' ||
      roleRaw === 'viewer' ||
      roleRaw === 'visitor'
        ? roleRaw
        : null;
    if (!nextRole) {
      fapiError(
        res,
        400,
        'VALIDATION_ERROR',
        'Role must be one of: tenantadmin, admin, viewer, visitor.'
      );
      return;
    }

    const profileRaw = body.profileType;
    const nextProfile: UserProfileType =
      profileRaw === 'staff' || profileRaw === 'recruitment' || profileRaw === 'visitor'
        ? profileRaw
        : nextRole === 'visitor'
          ? 'visitor'
          : 'staff';

    try {
      const goRes = await fetch(`${GO_AUTH_BASE}/api/v3/settings/users/${id}`, {
        method: 'PATCH',
        headers: {
          'Content-Type': 'application/json',
          Authorization: `Bearer ${req.headers.authorization?.slice(7)}`,
        },
        body: JSON.stringify({ role: nextRole, profileType: nextProfile }),
      });
      if (!goRes.ok) {
        const err = await goRes.json().catch(() => ({}));
        fapiError(res, goRes.status, err.code || 'UPDATE_FAILED', err.error || 'Failed to update user.');
        return;
      }
      const data = await goRes.json();
      fapiJson(res, 200, { ok: true, user: data.data?.user });
    } catch {
      fapiError(res, 500, 'INTERNAL_ERROR', 'Failed to update user.');
    }
  });

  /* ======================================================================
   * SAVIOR AI Copilot
   * ==================================================================== */

  router.post('/ai-copilot', async (req: Request, res: Response) => {
    const apiKey = process.env.GEMINI_API_KEY;
    if (!apiKey || apiKey === 'MY_GEMINI_API_KEY') {
      fapiError(
        res,
        503,
        'AI_KEY_UNCONFIGURED',
        'GEMINI_API_KEY is not configured. Add your Gemini API key in Settings > Secrets to enable live AI Copilot responses.'
      );
      return;
    }

    const body = req.body as {
      prompt?: unknown;
      mode?: unknown;
      basket?: unknown;
    };
    const prompt = typeof body.prompt === 'string' ? body.prompt.trim() : '';
    const mode = typeof body.mode === 'string' ? body.mode.trim() : 'all-in-one';
    const basket = Array.isArray(body.basket)
      ? body.basket.filter((item): item is string => typeof item === 'string')
      : [];

    if (!prompt) {
      fapiError(res, 400, 'VALIDATION_ERROR', 'Prompt text is required.');
      return;
    }

    const contextualPrompt = [
      `Active Copilot Mode: ${mode}`,
      basket.length > 0 ? `User Quote Basket Items: ${basket.join(', ')}` : '',
      `User Query: ${prompt}`,
    ]
      .filter(Boolean)
      .join('\n');

    try {
      const ai = new GoogleGenAI({
        apiKey,
        httpOptions: {
          headers: {
            'User-Agent': 'aistudio-build',
          },
        },
      });

      const response = await ai.models.generateContent({
        model: 'gemini-4-hydrogen',
        contents: contextualPrompt,
        config: {
          systemInstruction: SAVIOR_SYSTEM_INSTRUCTION,
        },
      });

      const reply = response.text?.trim();
      if (!reply) {
        fapiError(
          res,
          502,
          'EMPTY_AI_RESPONSE',
          'Gemini returned an empty response. Please try rephrasing your query.'
        );
        return;
      }

      fapiJson(res, 200, { ok: true, reply });
    } catch (err: unknown) {
      const message =
        err instanceof Error ? err.message : 'Unexpected error calling Gemini API.';
      const status =
        message.includes('403') || message.includes('PERMISSION_DENIED')
          ? 403
          : message.includes('429') || message.includes('RESOURCE_EXHAUSTED')
            ? 429
            : message.includes('400') || message.includes('API_KEY_INVALID')
              ? 400
              : 502;
      fapiError(res, status, 'AI_UPSTREAM_ERROR', message);
    }
  });

  /* ======================================================================
   * Enterprise CRM Submissions & Ledger (UUID Reference IDs)
   * ==================================================================== */

  router.post('/submissions', async (req: Request, res: Response) => {
    const payload = (req.body ?? {}) as Record<string, unknown>;
    const type =
      typeof payload.type === 'string' && payload.type.trim()
        ? payload.type.trim().slice(0, 64)
        : 'crm_enquiry';

    const referenceId = crypto.randomUUID();
    const record: DbSubmissionRecord = {
      referenceId,
      type,
      createdAt: new Date().toISOString(),
      payload,
    };

    insertSubmission(record);

    fapiJson(res, 201, {
      ok: true,
      id: referenceId,
      referenceId,
      type: record.type,
      createdAt: record.createdAt,
    });
  });

  router.get('/submissions', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'Sign in required to view enquiry submissions.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(
        res,
        403,
        'FORBIDDEN_ADMIN',
        'Admin or TenantAdmin access required to view enterprise submissions.'
      );
      return;
    }
    const submissions = listSubmissions(200);
    fapiJson(res, 200, {
      ok: true,
      count: submissions.length,
      submissions,
    });
  });

  /* ======================================================================
   * Employee Zone Rotational Media Showcase
   * ==================================================================== */

  router.get('/employee-zone', (_req: Request, res: Response) => {
    const items = listEmployeeMedia(100);
    fapiJson(res, 200, {
      ok: true,
      count: items.length,
      items,
    });
  });

  router.post('/employee-zone', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(
        res,
        401,
        'AUTH_REQUIRED',
        'Staff JWT sign-in required before uploading photos, videos, or other media.'
      );
      return;
    }
    if (!isInternalStaff(session)) {
      fapiError(
        res,
        403,
        'FORBIDDEN_STAFF_ONLY',
        'Only STJ Staff accounts (TenantAdmin, Admin, or Staff Viewer) can upload Employee Zone media.'
      );
      return;
    }

    const idem = checkIdempotency(req, session.id);
    if (idem?.cached) {
      fapiJson(res, idem.cached.statusCode, idem.cached.body);
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const title = typeof body.title === 'string' ? body.title.trim().slice(0, 160) : '';

    if (!title) {
      fapiError(res, 400, 'VALIDATION_ERROR', 'Media title is required.');
      return;
    }

    const rawMediaType = typeof body.mediaType === 'string' ? body.mediaType.trim() : 'other';
    const mediaType: 'photo' | 'video' | 'other' =
      rawMediaType === 'photo' || rawMediaType === 'video' ? rawMediaType : 'other';

    const safeMediaUrl = sanitizeMediaDataUrl(body.mediaUrl);
    const item: DbEmployeeMedia = {
      id: crypto.randomUUID(),
      userId: session.id,
      title,
      uploaderName: session.fullName,
      department:
        typeof body.department === 'string' && body.department.trim()
          ? body.department.trim().slice(0, 120)
          : session.department,
      mediaType,
      fileName:
        typeof body.fileName === 'string' && body.fileName.trim()
          ? body.fileName.trim().slice(0, 180)
          : 'uploaded-media',
      mimeType:
        typeof body.mimeType === 'string' && body.mimeType.trim()
          ? body.mimeType.trim().slice(0, 120)
          : 'application/octet-stream',
      fileSizeBytes:
        typeof body.fileSizeBytes === 'number' && Number.isFinite(body.fileSizeBytes)
          ? Math.max(0, Math.floor(body.fileSizeBytes))
          : 0,
      caption:
        typeof body.caption === 'string' && body.caption.trim()
          ? body.caption.trim().slice(0, 800)
          : 'Shared via SAVIOR Employee Zone portal.',
      mediaUrl: safeMediaUrl,
      createdAt: new Date().toISOString(),
    };

    insertEmployeeMedia(item);
    const responseBody = { ok: true, item };
    if (idem) {
      saveIdempotentResponse(idem.key, req.method, req.path, session.id, 201, responseBody);
    }
    fapiJson(res, 201, responseBody);
  });

  router.delete('/employee-zone/:id', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'Staff JWT authentication required.');
      return;
    }

    const { id } = req.params;
    const existing = findEmployeeMediaById(id);
    if (!existing) {
      fapiError(res, 404, 'MEDIA_NOT_FOUND', 'Media item not found.');
      return;
    }

    if (existing.userId !== session.id && !isAdminOrTenantAdmin(session.role)) {
      fapiError(
        res,
        403,
        'FORBIDDEN_OWNER_OR_ADMIN',
        'Only the uploader, Admin, or TenantAdmin can remove this media item.'
      );
      return;
    }

    deleteEmployeeMediaById(id);
    fapiJson(res, 200, { ok: true, id });
  });

  /* ======================================================================
   * Recruitment Vacancies (Live Sync to Careers Page)
   * ==================================================================== */

  router.get('/vacancies', async (req: Request, res: Response) => {
    const wantsAll = req.query.scope === 'all';
    let session = null;
    if (wantsAll) {
      const header = req.headers.authorization;
      if (header?.startsWith('Bearer ')) {
        const token = header.slice(7).trim();
        const sess = await goVerifySession(token);
        if (sess.ok && sess.user) {
          session = sess.user;
        }
      }
    }
    const includeClosed = Boolean(wantsAll && session && isInternalStaff(session));
    const vacancies = listVacancies(includeClosed, 100);
    fapiJson(res, 200, {
      ok: true,
      count: vacancies.length,
      vacancies,
    });
  });

  router.post('/vacancies', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'Staff JWT sign-in required to post vacancies.');
      return;
    }
    if (!isInternalStaff(session)) {
      fapiError(
        res,
        403,
        'FORBIDDEN_STAFF_ONLY',
        'Only internal STJ staff accounts can post recruitment vacancies.'
      );
      return;
    }

    const idem = checkIdempotency(req, session.id);
    if (idem?.cached) {
      fapiJson(res, idem.cached.statusCode, idem.cached.body);
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const title = typeof body.title === 'string' ? body.title.trim().slice(0, 140) : '';
    const description =
      typeof body.description === 'string' ? body.description.trim().slice(0, 1000) : '';

    if (!title || !description) {
      fapiError(
        res,
        400,
        'VALIDATION_ERROR',
        'Vacancy role title and job description are required.'
      );
      return;
    }

    const department =
      typeof body.department === 'string' && body.department.trim()
        ? body.department.trim().slice(0, 80).toUpperCase()
        : session.department.toUpperCase();
    const locations =
      typeof body.locations === 'string' && body.locations.trim()
        ? body.locations.trim().slice(0, 160)
        : 'New Delhi (Okhla Phase-2 HQ)';
    const employmentType =
      typeof body.employmentType === 'string' && body.employmentType.trim()
        ? body.employmentType.trim().slice(0, 40)
        : 'Full-Time';
    const experience =
      typeof body.experience === 'string' && body.experience.trim()
        ? body.experience.trim().slice(0, 60)
        : '2–5 Years';

    const vacancy: DbVacancy = {
      id: crypto.randomUUID(),
      userId: session.id,
      postedBy: session.fullName,
      title,
      department,
      locations,
      employmentType,
      experience,
      description,
      status: 'open',
      createdAt: new Date().toISOString(),
      closedAt: null,
    };

    insertVacancy(vacancy);
    const responseBody = { ok: true, vacancy };
    if (idem) {
      saveIdempotentResponse(idem.key, req.method, req.path, session.id, 201, responseBody);
    }
    fapiJson(res, 201, responseBody);
  });

  router.patch('/vacancies/:id/status', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'Staff JWT sign-in required to update vacancy status.');
      return;
    }
    if (!isInternalStaff(session)) {
      fapiError(res, 403, 'FORBIDDEN_STAFF_ONLY', 'Staff access required to modify vacancies.');
      return;
    }

    const { id } = req.params;
    const existing = findVacancyById(id);
    if (!existing) {
      fapiError(res, 404, 'VACANCY_NOT_FOUND', 'Recruitment vacancy not found.');
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const nextStatus = body.status === 'closed' ? 'closed' : body.status === 'open' ? 'open' : null;
    if (!nextStatus) {
      fapiError(res, 400, 'VALIDATION_ERROR', 'Status must be "open" or "closed".');
      return;
    }

    const updated = updateVacancyStatus(id, nextStatus);
    fapiJson(res, 200, { ok: true, vacancy: updated });
  });

  router.delete('/vacancies/:id', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'Staff JWT sign-in required.');
      return;
    }

    const { id } = req.params;
    const existing = findVacancyById(id);
    if (!existing) {
      fapiError(res, 404, 'VACANCY_NOT_FOUND', 'Recruitment vacancy not found.');
      return;
    }

    if (existing.userId !== session.id && !isAdminOrTenantAdmin(session.role)) {
      fapiError(
        res,
        403,
        'FORBIDDEN_OWNER_OR_ADMIN',
        'Only the vacancy creator, Admin, or TenantAdmin can delete this posting.'
      );
      return;
    }

    deleteVacancyById(id);
    fapiJson(res, 200, { ok: true, id });
  });

  /* ======================================================================
   * Recruitment Candidate Workflow: Apply -> HR Confirm -> Credentials ->
   * Educational Documents Upload -> Interview Calendar -> Employee Display
   * ==================================================================== */

  router.post('/recruitment/apply', async (req: Request, res: Response) => {
    const body = (req.body ?? {}) as Record<string, unknown>;
    const fullName = typeof body.fullName === 'string' ? body.fullName.trim().slice(0, 120) : '';
    const email = typeof body.email === 'string' ? body.email.trim().toLowerCase().slice(0, 160) : '';
    const phone = typeof body.phone === 'string' ? body.phone.trim().slice(0, 40) : '';
    const preferredCity =
      typeof body.preferredCity === 'string' && body.preferredCity.trim()
        ? body.preferredCity.trim().slice(0, 80)
        : 'New Delhi (Okhla HQ)';
    const roleTitle =
      typeof body.roleTitle === 'string' && body.roleTitle.trim()
        ? body.roleTitle.trim().slice(0, 140)
        : 'General Talent Pool';
    const vacancyId =
      typeof body.vacancyId === 'string' && body.vacancyId.trim()
        ? body.vacancyId.trim().slice(0, 80)
        : null;
    const summary = typeof body.summary === 'string' ? body.summary.trim().slice(0, 1500) : '';
    const resumeFileName =
      typeof body.resumeFileName === 'string' ? body.resumeFileName.trim().slice(0, 180) : '';
    const resumeMimeType =
      typeof body.resumeMimeType === 'string' ? body.resumeMimeType.trim().slice(0, 120) : '';
    const safeResumeUrl = sanitizeMediaDataUrl(body.resumeDataUrl);

    if (!fullName || !email || !email.includes('@') || !phone || !summary) {
      fapiError(
        res,
        400,
        'VALIDATION_ERROR',
        'Full name, valid email ID, phone number, and experience summary are required.'
      );
      return;
    }

    const appId = crypto.randomUUID();
    const now = new Date().toISOString();
    const record: DbCandidateApplication = {
      id: appId,
      vacancyId,
      roleTitle,
      fullName,
      email,
      phone,
      preferredCity,
      summary,
      resumeFileName,
      resumeMimeType,
      resumeDataUrl: safeResumeUrl,
      profileType: 'recruitment',
      status: 'pending_hr',
      candidateUserId: null,
      candidateUsername: '',
      confirmedBy: '',
      hrNotes: '',
      createdAt: now,
      confirmedAt: null,
    };

    insertCandidateApplication(record);
    insertSubmission({
      referenceId: appId,
      type: 'career_application',
      createdAt: now,
      payload: {
        name: fullName,
        email,
        phone,
        city: preferredCity,
        role: roleTitle,
        profileType: 'recruitment',
        hasResumeFile: Boolean(safeResumeUrl),
      },
    });

    fapiJson(res, 201, {
      ok: true,
      id: appId,
      profileType: 'recruitment',
      application: record,
    });
  });

  router.get('/recruitment/applications', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }

    if (isAdminOrTenantAdmin(session.role) || isInternalStaff(session)) {
      const applications = listCandidateApplications(150);
      fapiJson(res, 200, { ok: true, count: applications.length, applications });
      return;
    }

    if (session.profileType === 'recruitment') {
      const applications = listCandidateApplicationsByUserId(session.id);
      fapiJson(res, 200, { ok: true, count: applications.length, applications });
      return;
    }

    fapiError(res, 403, 'FORBIDDEN', 'Not permitted to access recruitment applications.');
  });

  router.post('/recruitment/applications/:id/confirm-interview', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(
        res,
        403,
        'FORBIDDEN_HR_ADMIN',
        'Only HR Admin or TenantAdmin can confirm a candidate for interview and dispatch login credentials.'
      );
      return;
    }

    const { id } = req.params;
    const application = findCandidateApplicationById(id);
    if (!application) {
      fapiError(res, 404, 'APPLICATION_NOT_FOUND', 'Candidate application not found.');
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const hrNotes = typeof body.hrNotes === 'string' ? body.hrNotes.trim().slice(0, 600) : '';

    const temporaryPassword = generateTemporaryPassword();
    let candidateUser = await goLookupUserByEmail(application.email);
    let candidateUsername = candidateUser?.username || '';

    if (!candidateUser) {
      candidateUsername = generateUniqueUsername('cand', application.fullName);
      const registered = await goRegisterUser({
        email: application.email,
        fullName: application.fullName,
        department: `Recruitment · ${application.roleTitle}`,
        password: temporaryPassword,
      });
      if (registered.ok && registered.user) {
        candidateUser = registered.user;
        candidateUsername = candidateUser.username;
      }
    } else {
      candidateUsername = candidateUser.username;
    }

    if (!candidateUser) {
      fapiError(res, 500, 'INTERNAL_ERROR', 'Failed to resolve candidate user.');
      return;
    }

    const updatedApp = confirmCandidateApplicationInterview({
      applicationId: id,
      candidateUserId: candidateUser.id,
      candidateUsername,
      confirmedBy: session.fullName,
      hrNotes:
        hrNotes ||
        'Shortlisted by STJ HR Desk. Please upload your educational certificates and choose your interview calendar slot.',
    });

    const portalPath = `/recruitment-portal?username=${encodeURIComponent(candidateUsername)}&applicationId=${encodeURIComponent(id)}`;
    const dispatch: DbEmailDispatch = {
      id: crypto.randomUUID(),
      category: 'recruitment_interview',
      relatedId: id,
      recipientEmail: application.email,
      recipientName: application.fullName,
      usernameIssued: candidateUsername,
      portalPath,
      subject: `STJ Electronics (SAVIOR) Interview Confirmed — ${application.roleTitle}`,
      bodyPreview: `Dear ${application.fullName}, your resume for ${application.roleTitle} is confirmed for interview. Sign in at ${portalPath} with username "${candidateUsername}" (or email ${application.email}) and your issued temporary password to upload all educational documents and book your interview calendar slot.`,
      sentBy: session.fullName,
      createdAt: new Date().toISOString(),
    };
    insertEmailDispatch(dispatch);

    fapiJson(res, 200, {
      ok: true,
      application: updatedApp,
      emailDispatch: dispatch,
      issuedCredentials: {
        email: application.email,
        username: candidateUsername,
        temporaryPassword,
        profileType: 'recruitment',
        role: candidateUser.role,
        portalPath,
      },
    });
  });

  router.get('/recruitment/my-portal', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'Sign in with your candidate credentials first.');
      return;
    }

    const applications = isAdminOrTenantAdmin(session.role)
      ? listCandidateApplications(50)
      : listCandidateApplicationsByUserId(session.id);
    const documents = isAdminOrTenantAdmin(session.role)
      ? applications.flatMap((a) => listCandidateDocumentsByApplication(a.id))
      : listCandidateDocumentsByUser(session.id);
    const schedules = isAdminOrTenantAdmin(session.role)
      ? listInterviewSchedules(100)
      : listInterviewSchedulesByUserId(session.id);

    fapiJson(res, 200, {
      ok: true,
      profileType: session.profileType,
      applications,
      documents,
      schedules,
    });
  });

  router.post('/recruitment/documents', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const applicationId = typeof body.applicationId === 'string' ? body.applicationId.trim() : '';
    const title = typeof body.title === 'string' ? body.title.trim().slice(0, 140) : '';
    const fileName = typeof body.fileName === 'string' ? body.fileName.trim().slice(0, 180) : '';
    const mimeType =
      typeof body.mimeType === 'string' && body.mimeType.trim()
        ? body.mimeType.trim().slice(0, 120)
        : 'application/pdf';
    const notes = typeof body.notes === 'string' ? body.notes.trim().slice(0, 400) : '';
    const fileSizeBytes =
      typeof body.fileSizeBytes === 'number' && Number.isFinite(body.fileSizeBytes)
        ? Math.max(0, Math.floor(body.fileSizeBytes))
        : 0;
    const rawCat = body.docCategory;
    const docCategory: CandidateDocCategory =
      rawCat === 'education_certificate' ||
      rawCat === 'marksheet' ||
      rawCat === 'resume_cv' ||
      rawCat === 'id_proof' ||
      rawCat === 'experience_letter'
        ? rawCat
        : 'other';

    const application = findCandidateApplicationById(applicationId);
    if (!application) {
      fapiError(res, 404, 'APPLICATION_NOT_FOUND', 'Candidate application not found.');
      return;
    }

    if (
      application.candidateUserId !== session.id &&
      !isAdminOrTenantAdmin(session.role)
    ) {
      fapiError(
        res,
        403,
        'FORBIDDEN_OWNER',
        'You can only upload documents to your own confirmed recruitment application.'
      );
      return;
    }

    const safeFileUrl = sanitizeMediaDataUrl(body.fileDataUrl);
    if (!title || !fileName || !safeFileUrl) {
      fapiError(
        res,
        400,
        'VALIDATION_ERROR',
        'Document title and a supported PDF, image, or Office document file are required.'
      );
      return;
    }

    const docRecord: DbCandidateDocument = {
      id: crypto.randomUUID(),
      applicationId,
      userId: application.candidateUserId || session.id,
      docCategory,
      title,
      fileName,
      mimeType,
      fileSizeBytes,
      fileDataUrl: safeFileUrl,
      notes,
      uploadedAt: new Date().toISOString(),
    };

    insertCandidateDocument(docRecord);
    fapiJson(res, 201, { ok: true, document: docRecord });
  });

  router.delete('/recruitment/documents/:id', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }

    const { id } = req.params;
    const existing = findCandidateDocumentById(id);
    if (!existing) {
      fapiError(res, 404, 'DOCUMENT_NOT_FOUND', 'Candidate document not found.');
      return;
    }

    if (existing.userId !== session.id && !isAdminOrTenantAdmin(session.role)) {
      fapiError(res, 403, 'FORBIDDEN_OWNER', 'Only the candidate or Admin can remove this document.');
      return;
    }

    deleteCandidateDocumentById(id);
    fapiJson(res, 200, { ok: true, id });
  });

  router.get('/recruitment/documents/by-application/:appId', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }

    const { appId } = req.params;
    const appRecord = findCandidateApplicationById(appId);
    if (!appRecord) {
      fapiError(res, 404, 'APPLICATION_NOT_FOUND', 'Application not found.');
      return;
    }

    if (!isInternalStaff(session) && appRecord.candidateUserId !== session.id) {
      fapiError(res, 403, 'FORBIDDEN', 'Not permitted to inspect documents for this application.');
      return;
    }

    const documents = listCandidateDocumentsByApplication(appId);
    fapiJson(res, 200, {
      ok: true,
      application: appRecord,
      count: documents.length,
      documents,
    });
  });

  router.post('/recruitment/calendar', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const applicationId = typeof body.applicationId === 'string' ? body.applicationId.trim() : '';
    const interviewDate = typeof body.interviewDate === 'string' ? body.interviewDate.trim() : '';
    const interviewTime = typeof body.interviewTime === 'string' ? body.interviewTime.trim() : '';
    const rawMode = body.interviewMode;
    const interviewMode: DbInterviewSchedule['interviewMode'] =
      rawMode === 'Video Call' || rawMode === 'Regional Hub'
        ? rawMode
        : 'In-Person (Okhla HQ)';
    const panelNotes =
      typeof body.panelNotes === 'string' ? body.panelNotes.trim().slice(0, 600) : '';

    const application = findCandidateApplicationById(applicationId);
    if (!application) {
      fapiError(res, 404, 'APPLICATION_NOT_FOUND', 'Confirmed candidate application not found.');
      return;
    }

    if (
      application.candidateUserId !== session.id &&
      !isAdminOrTenantAdmin(session.role)
    ) {
      fapiError(
        res,
        403,
        'FORBIDDEN_OWNER',
        'Only the confirmed candidate or HR Admin can schedule this interview slot.'
      );
      return;
    }

    if (!interviewDate || !interviewTime) {
      fapiError(res, 400, 'VALIDATION_ERROR', 'Interview date and time slot are required.');
      return;
    }

    const now = new Date().toISOString();
    const saved = upsertInterviewSchedule({
      id: crypto.randomUUID(),
      applicationId,
      userId: application.candidateUserId || session.id,
      candidateName: application.fullName,
      candidateEmail: application.email,
      roleTitle: application.roleTitle,
      interviewDate,
      interviewTime,
      interviewMode,
      panelNotes,
      status: 'scheduled',
      createdAt: now,
      updatedAt: now,
    });

    fapiJson(res, 201, { ok: true, schedule: saved });
  });

  router.get('/recruitment/calendar', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }

    if (isInternalStaff(session)) {
      const schedules = listInterviewSchedules(200).map((slot) => ({
        ...slot,
        documentCount: listCandidateDocumentsByApplication(slot.applicationId).length,
      }));
      fapiJson(res, 200, { ok: true, count: schedules.length, schedules });
      return;
    }

    if (session.profileType === 'recruitment') {
      const schedules = listInterviewSchedulesByUserId(session.id).map((slot) => ({
        ...slot,
        documentCount: listCandidateDocumentsByApplication(slot.applicationId).length,
      }));
      fapiJson(res, 200, { ok: true, count: schedules.length, schedules });
      return;
    }

    fapiError(res, 403, 'FORBIDDEN', 'Visitor accounts cannot access internal interview calendars.');
  });

  /* ======================================================================
   * Visitor Pass Workflow: Request -> Admin Approve -> Emailed Link & Creds
   * -> Visitor Login & Submit Photo + Visit Details + Hours -> Confirmed Pass
   * ==================================================================== */

  router.post('/visitors/requests', async (req: Request, res: Response) => {
    const body = (req.body ?? {}) as Record<string, unknown>;
    const fullName = typeof body.fullName === 'string' ? body.fullName.trim().slice(0, 120) : '';
    const email = typeof body.email === 'string' ? body.email.trim().toLowerCase().slice(0, 160) : '';
    const phone = typeof body.phone === 'string' ? body.phone.trim().slice(0, 40) : '';
    const organization =
      typeof body.organization === 'string' ? body.organization.trim().slice(0, 140) : '';
    const purposeOfVisit =
      typeof body.purposeOfVisit === 'string' ? body.purposeOfVisit.trim().slice(0, 300) : '';
    const departmentToVisit =
      typeof body.departmentToVisit === 'string'
        ? body.departmentToVisit.trim().slice(0, 120)
        : '';
    const preferredDate =
      typeof body.preferredDate === 'string' ? body.preferredDate.trim().slice(0, 40) : '';
    const requestedTime =
      typeof body.requestedTime === 'string' && body.requestedTime.trim()
        ? body.requestedTime.trim().slice(0, 40)
        : '10:00';
    const visitHours =
      typeof body.visitHours === 'string' && body.visitHours.trim()
        ? body.visitHours.trim().slice(0, 40)
        : '2 Hours';
    const notes = typeof body.notes === 'string' ? body.notes.trim().slice(0, 500) : '';

    if (!fullName || !email || !email.includes('@') || !phone || !purposeOfVisit || !departmentToVisit || !preferredDate) {
      fapiError(
        res,
        400,
        'VALIDATION_ERROR',
        'Full name, email ID, contact number, purpose of visit, department to visit, and preferred date are required.'
      );
      return;
    }

    const passId = crypto.randomUUID();
    const now = new Date().toISOString();
    const passRecord: DbVisitorPass = {
      id: passId,
      visitorUserId: null,
      visitorUsername: '',
      fullName,
      email,
      phone,
      organization,
      purposeOfVisit,
      departmentToVisit,
      preferredDate,
      requestedTime,
      visitHours,
      photoDataUrl: '',
      notes,
      status: 'pending_approval',
      approvedBy: '',
      requestedAt: now,
      approvedAt: null,
      confirmedAt: null,
    };

    insertVisitorPass(passRecord);
    insertSubmission({
      referenceId: passId,
      type: 'visitor_pass_request',
      createdAt: now,
      payload: {
        fullName,
        email,
        phone,
        organization,
        purposeOfVisit,
        departmentToVisit,
        preferredDate,
        requestedTime,
        visitHours,
      },
    });

    fapiJson(res, 201, {
      ok: true,
      id: passId,
      passRequest: passRecord,
    });
  });

  router.get('/visitors/requests', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }

    if (isInternalStaff(session)) {
      const passes = listVisitorPasses(150);
      fapiJson(res, 200, { ok: true, count: passes.length, passes });
      return;
    }

    if (session.role === 'visitor' || session.profileType === 'visitor') {
      const passes = listVisitorPassesByUserId(session.id);
      fapiJson(res, 200, { ok: true, count: passes.length, passes });
      return;
    }

    fapiError(res, 403, 'FORBIDDEN', 'Not permitted to access visitor pass records.');
  });

  router.post('/visitors/requests/:id/approve', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(
        res,
        403,
        'FORBIDDEN_ADMIN',
        'Only Admin or TenantAdmin can approve visitor pass requests and issue gate credentials.'
      );
      return;
    }

    const { id } = req.params;
    const passReq = findVisitorPassById(id);
    if (!passReq) {
      fapiError(res, 404, 'PASS_NOT_FOUND', 'Visitor pass request not found.');
      return;
    }

    const temporaryPassword = generateTemporaryPassword();
    let visitorUser = await goLookupUserByEmail(passReq.email);
    let visitorUsername = visitorUser?.username || '';

    if (!visitorUser) {
      visitorUsername = generateUniqueUsername('vis', passReq.fullName);
      const registered = await goRegisterUser({
        email: passReq.email,
        fullName: passReq.fullName,
        department: `Visitor · ${passReq.departmentToVisit}`,
        password: temporaryPassword,
      });
      if (registered.ok && registered.user) {
        visitorUser = registered.user;
        visitorUsername = visitorUser.username;
      }
    } else {
      visitorUsername = visitorUser.username;
    }

    if (!visitorUser) {
      fapiError(res, 500, 'INTERNAL_ERROR', 'Failed to resolve visitor user.');
      return;
    }

    const updated = approveVisitorPass({
      passId: id,
      visitorUserId: visitorUser.id,
      visitorUsername,
      approvedBy: session.fullName,
    });

    const portalPath = `/visitor-pass?passId=${encodeURIComponent(id)}&username=${encodeURIComponent(visitorUsername)}`;
    const dispatch: DbEmailDispatch = {
      id: crypto.randomUUID(),
      category: 'visitor_pass',
      relatedId: id,
      recipientEmail: passReq.email,
      recipientName: passReq.fullName,
      usernameIssued: visitorUsername,
      portalPath,
      subject: `STJ Electronics Visitor Pass Pre-Approved — ${passReq.departmentToVisit}`,
      bodyPreview: `Dear ${passReq.fullName}, your visit request (${passReq.purposeOfVisit}) for ${passReq.departmentToVisit} on ${passReq.preferredDate} has been approved. Open ${portalPath} and sign in with username "${visitorUsername}" (or email ${passReq.email}) and your temporary password to upload your photo and confirm visit hours.`,
      sentBy: session.fullName,
      createdAt: new Date().toISOString(),
    };
    insertEmailDispatch(dispatch);

    fapiJson(res, 200, {
      ok: true,
      passRequest: updated,
      emailDispatch: dispatch,
      issuedCredentials: {
        email: passReq.email,
        username: visitorUsername,
        temporaryPassword,
        role: visitorUser.role,
        profileType: visitorUser.profileType,
        portalPath,
      },
    });
  });

  router.post('/visitors/requests/:id/reject', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(res, 403, 'FORBIDDEN_ADMIN', 'Only Admin or TenantAdmin can reject visitor requests.');
      return;
    }

    const { id } = req.params;
    const passReq = findVisitorPassById(id);
    if (!passReq) {
      fapiError(res, 404, 'PASS_NOT_FOUND', 'Visitor pass request not found.');
      return;
    }

    const updated = rejectVisitorPass(id, session.fullName);
    fapiJson(res, 200, { ok: true, passRequest: updated });
  });

  router.get('/visitors/my-pass', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'Sign in with your approved visitor pass credentials.');
      return;
    }

    const passes = isAdminOrTenantAdmin(session.role)
      ? listVisitorPasses(50)
      : listVisitorPassesByUserId(session.id);
    fapiJson(res, 200, { ok: true, passes });
  });

  router.post('/visitors/passes/:id/confirm', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'Sign in with your approved visitor credentials first.');
      return;
    }

    const { id } = req.params;
    const passReq = findVisitorPassById(id);
    if (!passReq) {
      fapiError(res, 404, 'PASS_NOT_FOUND', 'Visitor pass record not found.');
      return;
    }

    if (
      passReq.visitorUserId !== session.id &&
      !isAdminOrTenantAdmin(session.role)
    ) {
      fapiError(
        res,
        403,
        'FORBIDDEN_OWNER',
        'You can only confirm and upload a photo for your own approved visitor pass.'
      );
      return;
    }

    if (passReq.status === 'rejected' || passReq.status === 'pending_approval') {
      fapiError(
        res,
        409,
        'PASS_NOT_APPROVED',
        'This visitor pass must be approved by an Admin before final confirmation.'
      );
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const fullName =
      typeof body.fullName === 'string' && body.fullName.trim()
        ? body.fullName.trim().slice(0, 120)
        : passReq.fullName;
    const email =
      typeof body.email === 'string' && body.email.trim()
        ? body.email.trim().toLowerCase().slice(0, 160)
        : passReq.email;
    const phone =
      typeof body.phone === 'string' && body.phone.trim()
        ? body.phone.trim().slice(0, 40)
        : passReq.phone;
    const organization =
      typeof body.organization === 'string'
        ? body.organization.trim().slice(0, 140)
        : passReq.organization;
    const purposeOfVisit =
      typeof body.purposeOfVisit === 'string' && body.purposeOfVisit.trim()
        ? body.purposeOfVisit.trim().slice(0, 300)
        : passReq.purposeOfVisit;
    const departmentToVisit =
      typeof body.departmentToVisit === 'string' && body.departmentToVisit.trim()
        ? body.departmentToVisit.trim().slice(0, 120)
        : passReq.departmentToVisit;
    const preferredDate =
      typeof body.preferredDate === 'string' && body.preferredDate.trim()
        ? body.preferredDate.trim().slice(0, 40)
        : passReq.preferredDate;
    const requestedTime =
      typeof body.requestedTime === 'string' && body.requestedTime.trim()
        ? body.requestedTime.trim().slice(0, 40)
        : passReq.requestedTime;
    const visitHours =
      typeof body.visitHours === 'string' && body.visitHours.trim()
        ? body.visitHours.trim().slice(0, 40)
        : passReq.visitHours;
    const notes =
      typeof body.notes === 'string' ? body.notes.trim().slice(0, 500) : passReq.notes;
    const safePhoto = sanitizePhotoDataUrl(body.photoDataUrl) || passReq.photoDataUrl;

    if (!safePhoto) {
      fapiError(
        res,
        400,
        'PHOTO_REQUIRED',
        'A valid visitor photograph (JPG, PNG, or WebP) is required to issue the confirmed gate pass.'
      );
      return;
    }

    const confirmed = confirmVisitorPassSubmission({
      passId: id,
      fullName,
      email,
      phone,
      organization,
      purposeOfVisit,
      departmentToVisit,
      preferredDate,
      requestedTime,
      visitHours,
      photoDataUrl: safePhoto,
      notes,
    });

    fapiJson(res, 200, { ok: true, visitorPass: confirmed });
  });

  router.get('/email-dispatches', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(
        res,
        403,
        'FORBIDDEN_ADMIN',
        'Admin or TenantAdmin access required to inspect dispatched credentials emails.'
      );
      return;
    }
    const dispatches = listEmailDispatches(100);
    fapiJson(res, 200, { ok: true, count: dispatches.length, dispatches });
  });

  /* ======================================================================
   * Self-Assessment Masters (Admin-managed dropdown data)
   * ==================================================================== */

  router.get('/assessment/masters', (req: Request, res: Response) => {
    const category = typeof req.query.category === 'string' ? req.query.category : undefined;
    const activeOnly = req.query.active !== 'false';
    const masters = listAssessmentMasters(category, activeOnly);
    fapiJson(res, 200, { ok: true, count: masters.length, masters });
  });

  router.post('/assessment/masters', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(res, 403, 'FORBIDDEN_ADMIN', 'Admin or TenantAdmin access required.');
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const category = typeof body.category === 'string' ? body.category.trim() : '';
    const code = typeof body.code === 'string' ? body.code.trim() : '';
    const label = typeof body.label === 'string' ? body.label.trim() : '';
    const description = typeof body.description === 'string' ? body.description.trim() : '';
    const sortOrder =
      typeof body.sortOrder === 'number' && Number.isFinite(body.sortOrder)
        ? Math.floor(body.sortOrder)
        : 0;
    const isActive = body.isActive !== false;

    if (!category || !code || !label) {
      fapiError(res, 400, 'VALIDATION_ERROR', 'Category, code, and label are required.');
      return;
    }

    const created = createAssessmentMaster({
      category,
      code,
      label,
      description,
      sortOrder,
      isActive,
    });
    fapiJson(res, 201, { ok: true, master: created });
  });

  router.patch('/assessment/masters/:id', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(res, 403, 'FORBIDDEN_ADMIN', 'Admin or TenantAdmin access required.');
      return;
    }

    const { id } = req.params;
    const existing = getAssessmentMasterById(id);
    if (!existing) {
      fapiError(res, 404, 'MASTER_NOT_FOUND', 'Assessment master entry not found.');
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const update: UpdateAssessmentMasterInput = {};
    if (typeof body.category === 'string') update.category = body.category.trim();
    if (typeof body.code === 'string') update.code = body.code.trim();
    if (typeof body.label === 'string') update.label = body.label.trim();
    if (typeof body.description === 'string') update.description = body.description.trim();
    if (typeof body.sortOrder === 'number') update.sortOrder = Math.floor(body.sortOrder);
    if (typeof body.isActive === 'boolean') update.isActive = body.isActive;

    const updated = updateAssessmentMaster(id, update);
    if (!updated) {
      fapiError(res, 404, 'MASTER_NOT_FOUND', 'Assessment master entry not found.');
      return;
    }
    fapiJson(res, 200, { ok: true, master: updated });
  });

  router.delete('/assessment/masters/:id', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(res, 403, 'FORBIDDEN_ADMIN', 'Admin or TenantAdmin access required.');
      return;
    }

    const { id } = req.params;
    const deleted = deleteAssessmentMaster(id);
    if (!deleted) {
      fapiError(res, 404, 'MASTER_NOT_FOUND', 'Assessment master entry not found.');
      return;
    }
    fapiJson(res, 200, { ok: true, id });
  });

  /* ======================================================================
   * Self-Assessment Submissions (Customer self-assessment)
   * ==================================================================== */

  router.post('/self-assessments', async (req: Request, res: Response) => {
    const idem = checkIdempotency(req, 'public');
    if (idem?.cached) {
      fapiJson(res, idem.cached.statusCode, idem.cached.body);
      return;
    }

    const body = (req.body ?? {}) as Record<string, unknown>;
    const customerName =
      typeof body.customerName === 'string' ? body.customerName.trim().slice(0, 160) : '';
    const contactPerson =
      typeof body.contactPerson === 'string' ? body.contactPerson.trim().slice(0, 160) : '';
    const contactNumber =
      typeof body.contactNumber === 'string' ? body.contactNumber.trim().slice(0, 40) : '';
    const email =
      typeof body.email === 'string' ? body.email.trim().toLowerCase().slice(0, 160) : '';
    const company =
      typeof body.company === 'string' ? body.company.trim().slice(0, 160) : '';
    const industryId = typeof body.industryId === 'string' ? body.industryId.trim() : '';
    const industryLabel =
      typeof body.industryLabel === 'string' ? body.industryLabel.trim().slice(0, 120) : '';
    const stateId = typeof body.stateId === 'string' ? body.stateId.trim() : '';
    const stateLabel =
      typeof body.stateLabel === 'string' ? body.stateLabel.trim().slice(0, 120) : '';
    const cityId = typeof body.cityId === 'string' ? body.cityId.trim() : '';
    const cityLabel =
      typeof body.cityLabel === 'string' ? body.cityLabel.trim().slice(0, 120) : '';
    const locationsCount =
      typeof body.locationsCount === 'number' && Number.isFinite(body.locationsCount)
        ? Math.max(1, Math.floor(body.locationsCount))
        : 1;
    const locationsMode =
      typeof body.locationsMode === 'string' && body.locationsMode.trim()
        ? body.locationsMode.trim()
        : locationsCount > 1
          ? 'multi'
          : 'single';
    const locationDetails =
      typeof body.locationDetails === 'string' ? body.locationDetails.trim().slice(0, 2000) : '';
    const headcount =
      typeof body.headcount === 'number' && Number.isFinite(body.headcount)
        ? Math.max(0, Math.floor(body.headcount))
        : 0;
    const headcountByLocation =
      typeof body.headcountByLocation === 'string' ? body.headcountByLocation.trim().slice(0, 1000) : '';
    const workType =
      typeof body.workType === 'string' ? body.workType.trim().slice(0, 120) : '';
    const readerTechnologies =
      typeof body.readerTechnologies === 'string' ? body.readerTechnologies.trim().slice(0, 200) : '';
    const databasePlatform =
      typeof body.databasePlatform === 'string' ? body.databasePlatform.trim().slice(0, 120) : '';
    const hasAccessControl = body.hasAccessControl === true;
    const hasVisitorManagement = body.hasVisitorManagement === true;
    const hasCompanyAttendance = body.hasCompanyAttendance === true;
    const hasOwnBus = body.hasOwnBus === true;
    const hasFieldStaff = body.hasFieldStaff === true;
    const hasContractLabour = body.hasContractLabour === true;
    const hasCanteen = body.hasCanteen === true;
    const hasHrms = body.hasHrms === true;
    const hasCctv = body.hasCctv === true;
    const hasEmployeeVerification = body.hasEmployeeVerification === true;
    const deploymentModel =
      typeof body.deploymentModel === 'string' ? body.deploymentModel.trim() : 'onprem';
    const requirements =
      typeof body.requirements === 'string' ? body.requirements.trim().slice(0, 2000) : '';
    const remarks =
      typeof body.remarks === 'string' ? body.remarks.trim().slice(0, 1000) : '';

    if (!customerName || !contactPerson || !contactNumber || !email || !email.includes('@')) {
      fapiError(
        res,
        400,
        'VALIDATION_ERROR',
        'Customer name, contact person, contact number, and valid email ID are required.'
      );
      return;
    }

    const created = submitSelfAssessment({
      customerName,
      contactPerson,
      contactNumber,
      email,
      company,
      industryId,
      industryLabel,
      stateId,
      stateLabel,
      cityId,
      cityLabel,
      locationsCount,
      locationsMode,
      locationDetails,
      headcount,
      headcountByLocation,
      workType,
      readerTechnologies,
      databasePlatform,
      hasAccessControl,
      hasVisitorManagement,
      hasCompanyAttendance,
      hasOwnBus,
      hasFieldStaff,
      hasContractLabour,
      hasCanteen,
      hasHrms,
      hasCctv,
      hasEmployeeVerification,
      deploymentModel,
      requirements,
      remarks,
    });

    const responseBody = {
      ok: true,
      id: created.id,
      referenceId: created.referenceId,
      assessment: created,
    };
    if (idem) {
      saveIdempotentResponse(idem.key, req.method, req.path, 'public', 201, responseBody);
    }
    fapiJson(res, 201, responseBody);
  });

  router.get('/self-assessments', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(
        res,
        403,
        'FORBIDDEN_ADMIN',
        'Admin or TenantAdmin access required to view self-assessments.'
      );
      return;
    }
    const assessments = listSelfAssessments(200);
    fapiJson(res, 200, { ok: true, count: assessments.length, assessments });
  });

  router.get('/self-assessments/:id', async (req: Request, res: Response) => {
    const session = await goAuthenticate(req, res);
    if (!session) {
      fapiError(res, 401, 'AUTH_REQUIRED', 'JWT Bearer authentication required.');
      return;
    }
    if (!isAdminOrTenantAdmin(session.role)) {
      fapiError(
        res,
        403,
        'FORBIDDEN_ADMIN',
        'Admin or TenantAdmin access required to view this self-assessment.'
      );
      return;
    }

    const { id } = req.params;
    const assessment = getSelfAssessmentById(id);
    if (!assessment) {
      fapiError(res, 404, 'ASSESSMENT_NOT_FOUND', 'Self-assessment not found.');
      return;
    }
    fapiJson(res, 200, { ok: true, assessment });
  });

  return router;
}

async function startServer() {
  const app = express();
  app.use(express.json({ limit: '25mb' }));

  const apiRouter = buildApiRouter();
  app.use('/api/v3', apiRouter);
  app.use('/api', apiRouter);

  const httpServer = http.createServer(app);

  if (!isProduction) {
    const { createServer: createViteServer } = await import('vite');
    const vite = await createViteServer({
      server: {
        middlewareMode: true,
        allowedHosts: true,
        ws: { server: httpServer },
      },
      appType: 'spa',
    });
    app.use(vite.middlewares);
  } else {
    const distDir = path.resolve(__dirname, 'dist');
    app.use(express.static(distDir));
    app.get('*', (_req: Request, res: Response) => {
      res.sendFile(path.join(distDir, 'index.html'));
    });
  }

  httpServer.listen(PORT, '0.0.0.0', () => {
    console.log(`SAVIOR Finance-Grade API 3.0 server listening on http://0.0.0.0:${PORT}`);
  });
}

startServer().catch((err) => {
  console.error('Failed to start SAVIOR server:', err);
  process.exit(1);
});

