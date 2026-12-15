import 'dotenv/config';
import { Pool } from 'pg';
import crypto from 'crypto';

const DATABASE_URL =
  process.env.DATABASE_URL || 'postgresql://admin:admin@localhost:5432/website';

const pool = new Pool({
  connectionString: DATABASE_URL,
});

pool.on('connect', (client: import('pg').PoolClient) => {
  client.query('SET search_path TO admin');
});

async function query(sql: string, params?: unknown[]) {
  const result = await pool.query(sql, params);
  return result;
}

async function initializeSchema() {
  await query(`CREATE TABLE IF NOT EXISTS users (
    id TEXT PRIMARY KEY,
    username TEXT UNIQUE NOT NULL,
    email TEXT UNIQUE NOT NULL,
    full_name TEXT NOT NULL,
    department TEXT NOT NULL,
    role TEXT NOT NULL CHECK (role IN ('tenantadmin', 'admin', 'viewer', 'visitor')),
    profile_type TEXT NOT NULL DEFAULT 'staff' CHECK (profile_type IN ('staff', 'recruitment', 'visitor')),
    password_hash TEXT NOT NULL,
    created_at TEXT NOT NULL
  )`);

  await query(`
    CREATE TABLE IF NOT EXISTS sessions (
      token_hash TEXT PRIMARY KEY,
      user_id TEXT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
      expires_at TEXT NOT NULL,
      created_at TEXT NOT NULL
    );
    CREATE INDEX IF NOT EXISTS idx_sessions_user_id ON sessions(user_id);

    CREATE TABLE IF NOT EXISTS idempotency_keys (
      key TEXT PRIMARY KEY,
      method TEXT NOT NULL,
      path TEXT NOT NULL,
      user_id TEXT NOT NULL,
      status_code INTEGER NOT NULL,
      response_json TEXT NOT NULL,
      created_at TEXT NOT NULL
    );

    CREATE TABLE IF NOT EXISTS employee_media (
      id TEXT PRIMARY KEY,
      user_id TEXT REFERENCES users(id) ON DELETE SET NULL,
      title TEXT NOT NULL,
      uploader_name TEXT NOT NULL,
      department TEXT NOT NULL,
      media_type TEXT NOT NULL CHECK (media_type IN ('photo', 'video', 'other')),
      file_name TEXT NOT NULL,
      mime_type TEXT NOT NULL,
      file_size_bytes INTEGER NOT NULL DEFAULT 0,
      caption TEXT NOT NULL,
      media_data_url TEXT NOT NULL DEFAULT '',
      created_at TEXT NOT NULL
    );
    CREATE INDEX IF NOT EXISTS idx_employee_media_created_at ON employee_media(created_at DESC);

    CREATE TABLE IF NOT EXISTS submissions (
      reference_id TEXT PRIMARY KEY,
      type TEXT NOT NULL,
      payload_json TEXT NOT NULL,
      created_at TEXT NOT NULL
    );
    CREATE INDEX IF NOT EXISTS idx_submissions_created_at ON submissions(created_at DESC);

    CREATE TABLE IF NOT EXISTS app_meta (
      key TEXT PRIMARY KEY,
      value TEXT NOT NULL
    );

    CREATE TABLE IF NOT EXISTS vacancies (
      id TEXT PRIMARY KEY,
      user_id TEXT REFERENCES users(id) ON DELETE SET NULL,
      posted_by TEXT NOT NULL,
      title TEXT NOT NULL,
      department TEXT NOT NULL,
      locations TEXT NOT NULL,
      employment_type TEXT NOT NULL,
      experience TEXT NOT NULL,
      description TEXT NOT NULL,
      status TEXT NOT NULL CHECK (status IN ('open', 'closed')),
      created_at TEXT NOT NULL,
      closed_at TEXT
    );
    CREATE INDEX IF NOT EXISTS idx_vacancies_status_created ON vacancies(status, created_at DESC);

    CREATE TABLE IF NOT EXISTS candidate_applications (
      id TEXT PRIMARY KEY,
      vacancy_id TEXT,
      role_title TEXT NOT NULL,
      full_name TEXT NOT NULL,
      email TEXT NOT NULL,
      phone TEXT NOT NULL,
      preferred_city TEXT NOT NULL,
      summary TEXT NOT NULL,
      resume_file_name TEXT NOT NULL DEFAULT '',
      resume_mime_type TEXT NOT NULL DEFAULT '',
      resume_data_url TEXT NOT NULL DEFAULT '',
      profile_type TEXT NOT NULL DEFAULT 'recruitment',
      status TEXT NOT NULL CHECK (status IN ('pending_hr', 'interview_confirmed', 'completed', 'rejected')),
      candidate_user_id TEXT REFERENCES users(id) ON DELETE SET NULL,
      candidate_username TEXT NOT NULL DEFAULT '',
      confirmed_by TEXT NOT NULL DEFAULT '',
      hr_notes TEXT NOT NULL DEFAULT '',
      created_at TEXT NOT NULL,
      confirmed_at TEXT
    );
    CREATE INDEX IF NOT EXISTS idx_cand_apps_created ON candidate_applications(created_at DESC);

    CREATE TABLE IF NOT EXISTS candidate_documents (
      id TEXT PRIMARY KEY,
      application_id TEXT NOT NULL REFERENCES candidate_applications(id) ON DELETE CASCADE,
      user_id TEXT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
      doc_category TEXT NOT NULL CHECK (doc_category IN ('education_certificate', 'marksheet', 'resume_cv', 'id_proof', 'experience_letter', 'other')),
      title TEXT NOT NULL,
      file_name TEXT NOT NULL,
      mime_type TEXT NOT NULL,
      file_size_bytes INTEGER NOT NULL DEFAULT 0,
      file_data_url TEXT NOT NULL DEFAULT '',
      notes TEXT NOT NULL DEFAULT '',
      uploaded_at TEXT NOT NULL
    );
    CREATE INDEX IF NOT EXISTS idx_cand_docs_app ON candidate_documents(application_id, uploaded_at DESC);

    CREATE TABLE IF NOT EXISTS interview_schedules (
      id TEXT PRIMARY KEY,
      application_id TEXT NOT NULL REFERENCES candidate_applications(id) ON DELETE CASCADE,
      user_id TEXT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
      candidate_name TEXT NOT NULL,
      candidate_email TEXT NOT NULL,
      role_title TEXT NOT NULL,
      interview_date TEXT NOT NULL,
      interview_time TEXT NOT NULL,
      interview_mode TEXT NOT NULL CHECK (interview_mode IN ('In-Person (Okhla HQ)', 'Video Call', 'Regional Hub')),
      panel_notes TEXT NOT NULL DEFAULT '',
      status TEXT NOT NULL CHECK (status IN ('scheduled', 'rescheduled', 'completed', 'cancelled')),
      created_at TEXT NOT NULL,
      updated_at TEXT NOT NULL
    );
    CREATE INDEX IF NOT EXISTS idx_interview_date ON interview_schedules(interview_date ASC, interview_time ASC);

    CREATE TABLE IF NOT EXISTS visitor_passes (
      id TEXT PRIMARY KEY,
      visitor_user_id TEXT REFERENCES users(id) ON DELETE SET NULL,
      visitor_username TEXT NOT NULL DEFAULT '',
      full_name TEXT NOT NULL,
      email TEXT NOT NULL,
      phone TEXT NOT NULL,
      organization TEXT NOT NULL DEFAULT '',
      purpose_of_visit TEXT NOT NULL,
      department_to_visit TEXT NOT NULL,
      preferred_date TEXT NOT NULL,
      requested_time TEXT NOT NULL DEFAULT '10:00',
      visit_hours TEXT NOT NULL DEFAULT '2 Hours',
      photo_data_url TEXT NOT NULL DEFAULT '',
      notes TEXT NOT NULL DEFAULT '',
      status TEXT NOT NULL CHECK (status IN ('pending_approval', 'approved_awaiting_submission', 'confirmed', 'rejected')),
      approved_by TEXT NOT NULL DEFAULT '',
      requested_at TEXT NOT NULL,
      approved_at TEXT,
      confirmed_at TEXT
    );
    CREATE INDEX IF NOT EXISTS idx_visitor_passes_req ON visitor_passes(requested_at DESC);

    CREATE TABLE IF NOT EXISTS email_dispatches (
      id TEXT PRIMARY KEY,
      category TEXT NOT NULL CHECK (category IN ('recruitment_interview', 'visitor_pass')),
      related_id TEXT NOT NULL,
      recipient_email TEXT NOT NULL,
      recipient_name TEXT NOT NULL,
      username_issued TEXT NOT NULL,
      portal_path TEXT NOT NULL,
      subject TEXT NOT NULL,
      body_preview TEXT NOT NULL,
      sent_by TEXT NOT NULL,
      created_at TEXT NOT NULL
    );
    CREATE INDEX IF NOT EXISTS idx_email_dispatches_created ON email_dispatches(created_at DESC);

    CREATE TABLE IF NOT EXISTS assessment_masters (
      id TEXT PRIMARY KEY,
      category TEXT NOT NULL,
      code TEXT NOT NULL,
      label TEXT NOT NULL,
      description TEXT DEFAULT '',
      sort_order INTEGER NOT NULL DEFAULT 0,
      is_active BOOLEAN NOT NULL DEFAULT true,
      created_at TEXT NOT NULL,
      updated_at TEXT NOT NULL
    );
    CREATE INDEX IF NOT EXISTS idx_assessment_masters_category ON assessment_masters(category, is_active);
    CREATE INDEX IF NOT EXISTS idx_assessment_masters_code ON assessment_masters(code);

    CREATE TABLE IF NOT EXISTS self_assessments (
      id TEXT PRIMARY KEY,
      reference_id TEXT UNIQUE NOT NULL,
      customer_name TEXT NOT NULL,
      contact_person TEXT NOT NULL,
      contact_number TEXT NOT NULL,
      email TEXT NOT NULL,
      company TEXT DEFAULT '',
      industry_id TEXT DEFAULT '',
      industry_label TEXT DEFAULT '',
      state_id TEXT DEFAULT '',
      state_label TEXT DEFAULT '',
      city_id TEXT DEFAULT '',
      city_label TEXT DEFAULT '',
      locations_count INTEGER NOT NULL DEFAULT 1,
      locations_mode TEXT DEFAULT 'single',
      location_details TEXT DEFAULT '',
      headcount INTEGER NOT NULL DEFAULT 0,
      headcount_by_location TEXT DEFAULT '',
      work_type TEXT DEFAULT '',
      reader_technologies TEXT DEFAULT '',
      database_platform TEXT DEFAULT '',
      has_access_control BOOLEAN NOT NULL DEFAULT false,
      has_visitor_management BOOLEAN NOT NULL DEFAULT false,
      has_company_attendance BOOLEAN NOT NULL DEFAULT false,
      has_own_bus BOOLEAN NOT NULL DEFAULT false,
      has_field_staff BOOLEAN NOT NULL DEFAULT false,
      has_contract_labour BOOLEAN NOT NULL DEFAULT false,
      has_canteen BOOLEAN NOT NULL DEFAULT false,
      has_hrms BOOLEAN NOT NULL DEFAULT false,
      has_cctv BOOLEAN NOT NULL DEFAULT false,
      has_employee_verification BOOLEAN NOT NULL DEFAULT false,
      deployment_model TEXT DEFAULT 'onprem',
      requirements TEXT DEFAULT '',
      locations_json TEXT DEFAULT '[]',
      recommended_readers INTEGER NOT NULL DEFAULT 0,
      recommended_reader_type TEXT DEFAULT '',
      recommended_software TEXT DEFAULT '',
      recommended_database TEXT DEFAULT '',
      recommended_work_type TEXT DEFAULT '',
      recommendation_notes TEXT DEFAULT '',
      status TEXT NOT NULL DEFAULT 'submitted',
      created_at TEXT NOT NULL
    );
    CREATE INDEX IF NOT EXISTS idx_self_assessments_created ON self_assessments(created_at DESC);
    CREATE INDEX IF NOT EXISTS idx_self_assessments_reference ON self_assessments(reference_id);
    CREATE INDEX IF NOT EXISTS idx_self_assessments_email ON self_assessments(email);
  `);
}

await initializeSchema();

/* Migration: add detailed self-assessment columns (idempotent) */
{
  const existingCols = await query(
    `SELECT column_name FROM information_schema.columns WHERE table_name = 'self_assessments'`
  );
  const colNames = existingCols.rows.map((r: { column_name: string }) => r.column_name);
  const alterStatements: string[] = [];
  if (!colNames.includes('locations_mode')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN locations_mode TEXT DEFAULT 'single'`);
  if (!colNames.includes('location_details')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN location_details TEXT DEFAULT ''`);
  if (!colNames.includes('reader_technologies')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN reader_technologies TEXT DEFAULT ''`);
  if (!colNames.includes('database_platform')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN database_platform TEXT DEFAULT ''`);
  if (!colNames.includes('has_access_control')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN has_access_control BOOLEAN NOT NULL DEFAULT false`);
  if (!colNames.includes('has_visitor_management')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN has_visitor_management BOOLEAN NOT NULL DEFAULT false`);
  if (!colNames.includes('has_company_attendance')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN has_company_attendance BOOLEAN NOT NULL DEFAULT false`);
  if (!colNames.includes('has_own_bus')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN has_own_bus BOOLEAN NOT NULL DEFAULT false`);
  if (!colNames.includes('has_field_staff')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN has_field_staff BOOLEAN NOT NULL DEFAULT false`);
  if (!colNames.includes('has_contract_labour')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN has_contract_labour BOOLEAN NOT NULL DEFAULT false`);
  if (!colNames.includes('has_canteen')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN has_canteen BOOLEAN NOT NULL DEFAULT false`);
  if (!colNames.includes('has_hrms')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN has_hrms BOOLEAN NOT NULL DEFAULT false`);
  if (!colNames.includes('has_cctv')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN has_cctv BOOLEAN NOT NULL DEFAULT false`);
  if (!colNames.includes('has_employee_verification')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN has_employee_verification BOOLEAN NOT NULL DEFAULT false`);
  if (!colNames.includes('locations_json')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN locations_json TEXT DEFAULT '[]'`);
  if (!colNames.includes('deployment_model')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN deployment_model TEXT DEFAULT 'onprem'`);
  if (!colNames.includes('remarks')) alterStatements.push(`ALTER TABLE self_assessments ADD COLUMN remarks TEXT DEFAULT ''`);
  for (const stmt of alterStatements) {
    await query(stmt);
  }
}

{
  const alreadySeeded = await query(
    `SELECT value FROM app_meta WHERE key = 'vacancies_seeded_v1'`
  );
  if (alreadySeeded.rows.length > 0) {
    // skip
  } else {
    const insertStmt = `INSERT INTO vacancies (
       id, user_id, posted_by, title, department, locations,
       employment_type, experience, description, status, created_at, closed_at
     ) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, 'open', $10, NULL)`;

    const baseline = [
      {
        id: '7a9e1010-1b2c-4d3e-8f4a-100000000101',
        postedBy: 'STJ Talent Acquisition',
        title: 'Senior Sales Engineer',
        department: 'SALES ENGINEERING',
        locations: 'Chennai • Bengaluru • Mumbai • Pune',
        employmentType: 'Full-Time',
        experience: '4–8 Years',
        description:
          'B.Tech (ECE/IT/CS) • Lead enterprise biometric & ZTA workforce proposals across automotive and industrial accounts.',
        createdAt: '2026-12-01T09:00:00.000Z',
      },
      {
        id: '7a9e1010-1b2c-4d3e-8f4a-100000000102',
        postedBy: 'STJ Talent Acquisition',
        title: 'Embedded Firmware & Security Engineer',
        department: 'EMBEDDED R&D',
        locations: 'New Delhi (Okhla Phase-2 HQ)',
        employmentType: 'Full-Time',
        experience: '2–6 Years',
        description:
          'Design C/C++ firmware, hardware root of trust key provisioning, mTLS stacks, and edge liveness modules for FT2xx/FT3xx, 88xx/89xx, and 78xx/79xx readers.',
        createdAt: '2026-12-02T09:00:00.000Z',
      },
      {
        id: '7a9e1010-1b2c-4d3e-8f4a-100000000103',
        postedBy: 'STJ Talent Acquisition',
        title: 'Field Implementation & AMC Engineer',
        department: 'FIELD OPERATIONS',
        locations: 'Delhi NCR • Bhopal • Ahmedabad',
        employmentType: 'Full-Time',
        experience: '1–4 Years',
        description:
          'Commission turnstile readers, configure Time Office, Trusight BI, & CLMS databases, and manage direct enterprise AMC SLAs.',
        createdAt: '2026-12-03T09:00:00.000Z',
      },
    ];

    for (const row of baseline) {
      await query(insertStmt, [
        row.id,
        null,
        row.postedBy,
        row.title,
        row.department,
        row.locations,
        row.employmentType,
        row.experience,
        row.description,
        row.createdAt,
      ]);
    }

    await query(`INSERT INTO app_meta (key, value) VALUES ($1, $2) ON CONFLICT (key) DO NOTHING`, [
      'vacancies_seeded_v1',
      '1',
    ]);
  }
}

{
  const alreadySeeded = await query(
    `SELECT value FROM app_meta WHERE key = 'assessment_masters_seeded_v1'`
  );
  if (alreadySeeded.rows.length > 0) {
    // skip
  } else {
    const now = new Date().toISOString();
    const insertStmt = `INSERT INTO assessment_masters (id, category, code, label, description, sort_order, is_active, created_at, updated_at)
     VALUES ($1, $2, $3, $4, $5, $6, true, $7, $8)`;

    const INDIAN_STATES = [
      'Andhra Pradesh', 'Arunachal Pradesh', 'Assam', 'Bihar', 'Chhattisgarh', 'Goa', 'Gujarat',
      'Haryana', 'Himachal Pradesh', 'Jharkhand', 'Karnataka', 'Kerala', 'Madhya Pradesh', 'Maharashtra',
      'Manipur', 'Meghalaya', 'Mizoram', 'Nagaland', 'Odisha', 'Punjab', 'Rajasthan', 'Sikkim',
      'Tamil Nadu', 'Telangana', 'Tripura', 'Uttar Pradesh', 'Uttarakhand', 'West Bengal',
      'Delhi', 'Chandigarh', 'Puducherry', 'Jammu & Kashmir', 'Ladakh'
    ];

    const INDIAN_INDUSTRIES = [
      'Automotive & Manufacturing', 'FMCG & Food Processing', 'Textiles & Apparel',
      'Pharma & Life Sciences', 'Steel & Metals', 'Cement & Infrastructure', 'Chemicals & Process',
      'Mining & Energy', 'Real Estate & Construction', 'Education & Universities',
      'Healthcare & Hospitals', 'Media & Publishing', 'Corporate & IT Services',
      'Banking & Financial Services', 'Retail & E-Commerce', 'Hospitality & Hotels',
      'Logistics & Warehousing', 'Government & PSU', 'Defense & Aerospace', 'Other'
    ];

    const DATABASE_TYPES = [
      'On-Premises SQL Server', 'On-Premises Oracle', 'On-Premises PostgreSQL', 'On-Premises MySQL',
      'Cloud SQL (AWS RDS)', 'Cloud SQL (Azure SQL)', 'Cloud SQL (Google Cloud)', 'SAP HANA',
      'IBM DB2', 'NoSQL / Document DB', 'No Database (File-based)', 'Other'
    ];

    const WORK_TYPES = [
      'Time & Attendance', 'Access Control', 'Contract Labour (CLMS)', 'Canteen Management',
      'Visitor Management', 'Fleet Management', 'Payroll Integration', 'Workforce Management',
      'Trusight BI / Analytics', 'Full ZTA Suite (8 Apps)', 'Other'
    ];

    const READER_TYPES = [
      'FT2xx / FT3xx Face + Smart Card', '88xx / 89xx Fingerprint + Card',
      '78xx / 79xx Smart Card', 'SAVIOR Industrial Reader (MB / MX)', 'Other'
    ];

    const SOFTWARE_OPTIONS = [
      'Time & Attendance + Workforce', 'Payroll & Talent Acquisition',
      'Trusight BI (Zero-Trust)', 'Full ZTA 8-App Suite', 'API 3.0 & SIEM Logging',
      'SAVIOR Copilot for HRMS (Mobile)', 'AMC & Reader Support', 'Other'
    ];

    const models = [
      { category: 'industry', items: INDIAN_INDUSTRIES },
      { category: 'state', items: INDIAN_STATES },
      { category: 'database', items: DATABASE_TYPES },
      { category: 'work_type', items: WORK_TYPES },
      { category: 'reader_type', items: READER_TYPES },
      { category: 'software', items: SOFTWARE_OPTIONS },
    ];

    let sortOrder = 0;
    for (const model of models) {
      for (const [idx, item] of model.items.entries()) {
        const id = crypto.randomUUID();
        await query(insertStmt, [
          id,
          model.category,
          item.toLowerCase().replace(/[^a-z0-9]+/g, '-').slice(0, 60),
          item,
          item,
          sortOrder++,
          now,
          now,
        ]);
      }
    }

    await query(`INSERT INTO app_meta (key, value) VALUES ($1, $2) ON CONFLICT (key) DO NOTHING`, [
      'assessment_masters_seeded_v1',
      '1',
    ]);
  }
}

export type AppRole = 'tenantadmin' | 'admin' | 'viewer' | 'visitor';
export type UserProfileType = 'staff' | 'recruitment' | 'visitor';

export interface DbUser {
  id: string;
  username: string;
  email: string;
  fullName: string;
  department: string;
  role: AppRole;
  profileType: UserProfileType;
  createdAt: string;
}

export interface DbEmployeeMedia {
  id: string;
  userId: string | null;
  title: string;
  uploaderName: string;
  department: string;
  mediaType: 'photo' | 'video' | 'other';
  fileName: string;
  mimeType: string;
  fileSizeBytes: number;
  caption: string;
  mediaUrl: string;
  createdAt: string;
}

export interface DbSubmissionRecord {
  referenceId: string;
  type: string;
  createdAt: string;
  payload: Record<string, unknown>;
}

export interface DbVacancy {
  id: string;
  userId: string | null;
  postedBy: string;
  title: string;
  department: string;
  locations: string;
  employmentType: string;
  experience: string;
  description: string;
  status: 'open' | 'closed';
  createdAt: string;
  closedAt: string | null;
}

export interface DbCandidateApplication {
  id: string;
  vacancyId: string | null;
  roleTitle: string;
  fullName: string;
  email: string;
  phone: string;
  preferredCity: string;
  summary: string;
  resumeFileName: string;
  resumeMimeType: string;
  resumeDataUrl: string;
  profileType: 'recruitment';
  status: 'pending_hr' | 'interview_confirmed' | 'completed' | 'rejected';
  candidateUserId: string | null;
  candidateUsername: string;
  confirmedBy: string;
  hrNotes: string;
  createdAt: string;
  confirmedAt: string | null;
}

export type CandidateDocCategory =
  | 'education_certificate'
  | 'marksheet'
  | 'resume_cv'
  | 'id_proof'
  | 'experience_letter'
  | 'other';

export interface DbCandidateDocument {
  id: string;
  applicationId: string;
  userId: string;
  docCategory: CandidateDocCategory;
  title: string;
  fileName: string;
  mimeType: string;
  fileSizeBytes: number;
  fileDataUrl: string;
  notes: string;
  uploadedAt: string;
}

export interface DbInterviewSchedule {
  id: string;
  applicationId: string;
  userId: string;
  candidateName: string;
  candidateEmail: string;
  roleTitle: string;
  interviewDate: string;
  interviewTime: string;
  interviewMode: 'In-Person (Okhla HQ)' | 'Video Call' | 'Regional Hub';
  panelNotes: string;
  status: 'scheduled' | 'rescheduled' | 'completed' | 'cancelled';
  createdAt: string;
  updatedAt: string;
}

export interface DbVisitorPass {
  id: string;
  visitorUserId: string | null;
  visitorUsername: string;
  fullName: string;
  email: string;
  phone: string;
  organization: string;
  purposeOfVisit: string;
  departmentToVisit: string;
  preferredDate: string;
  requestedTime: string;
  visitHours: string;
  photoDataUrl: string;
  notes: string;
  status: 'pending_approval' | 'approved_awaiting_submission' | 'confirmed' | 'rejected';
  approvedBy: string;
  requestedAt: string;
  approvedAt: string | null;
  confirmedAt: string | null;
}

export interface DbEmailDispatch {
  id: string;
  category: 'recruitment_interview' | 'visitor_pass';
  relatedId: string;
  recipientEmail: string;
  recipientName: string;
  usernameIssued: string;
  portalPath: string;
  subject: string;
  bodyPreview: string;
  sentBy: string;
  createdAt: string;
}

export interface DbAssessmentMaster {
  id: string;
  category: string;
  code: string;
  label: string;
  description: string;
  sortOrder: number;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface DbSelfAssessment {
  id: string;
  referenceId: string;
  customerName: string;
  contactPerson: string;
  contactNumber: string;
  email: string;
  company: string;
  industryId: string;
  industryLabel: string;
  stateId: string;
  stateLabel: string;
  cityId: string;
  cityLabel: string;
  locationsCount: number;
  locationsMode: string;
  locationDetails: string;
  locationsJson: string;
  headcount: number;
  headcountByLocation: string;
  workType: string;
  readerTechnologies: string;
  databasePlatform: string;
  hasAccessControl: boolean;
  hasVisitorManagement: boolean;
  hasCompanyAttendance: boolean;
  hasOwnBus: boolean;
  hasFieldStaff: boolean;
  hasContractLabour: boolean;
  hasCanteen: boolean;
  hasHrms: boolean;
  hasCctv: boolean;
  hasEmployeeVerification: boolean;
  deploymentModel: string;
  requirements: string;
  remarks: string;
  recommendedReaders: number;
  recommendedReaderType: string;
  recommendedSoftware: string;
  recommendedDatabase: string;
  recommendedWorkType: string;
  recommendationNotes: string;
  status: string;
  createdAt: string;
}

export interface CreateAssessmentMasterInput {
  category: string;
  code: string;
  label: string;
  description?: string;
  sortOrder?: number;
  isActive?: boolean;
}

export interface UpdateAssessmentMasterInput {
  category?: string;
  code?: string;
  label?: string;
  description?: string;
  sortOrder?: number;
  isActive?: boolean;
}

export interface SubmitSelfAssessmentInput {
  customerName: string;
  contactPerson: string;
  contactNumber: string;
  email: string;
  company?: string;
  industryId?: string;
  industryLabel?: string;
  stateId?: string;
  stateLabel?: string;
  cityId?: string;
  cityLabel?: string;
  locationsCount?: number;
  locationsMode?: string;
  locationDetails?: string;
  locationsJson?: string;
  headcount?: number;
  headcountByLocation?: string;
  workType?: string;
  readerTechnologies?: string;
  databasePlatform?: string;
  hasAccessControl?: boolean;
  hasVisitorManagement?: boolean;
  hasCompanyAttendance?: boolean;
  hasOwnBus?: boolean;
  hasFieldStaff?: boolean;
  hasContractLabour?: boolean;
  hasCanteen?: boolean;
  hasHrms?: boolean;
  hasCctv?: boolean;
  hasEmployeeVerification?: boolean;
  deploymentModel?: string;
  requirements?: string;
  remarks?: string;
}

const ALLOWED_DATA_URL_PREFIXES = [
  'data:image/jpeg;base64,',
  'data:image/jpg;base64,',
  'data:image/png;base64,',
  'data:image/webp;base64,',
  'data:image/gif;base64,',
  'data:image/bmp;base64,',
  'data:video/mp4;base64,',
  'data:video/webm;base64,',
  'data:video/quicktime;base64,',
  'data:video/ogg;base64,',
  'data:audio/mpeg;base64,',
  'data:audio/mp3;base64,',
  'data:audio/wav;base64,',
  'data:audio/ogg;base64,',
  'data:audio/webm;base64,',
  'data:application/pdf;base64,',
  'data:application/vnd.ms-powerpoint;base64,',
  'data:application/vnd.openxmlformats-officedocument.presentationml.presentation;base64,',
  'data:application/msword;base64,',
  'data:application/vnd.openxmlformats-officedocument.wordprocessingml.document;base64,',
  'data:application/vnd.ms-excel;base64,',
  'data:application/vnd.openxmlformats-officedocument.spreadsheetml.sheet;base64,',
  'data:text/plain;base64,',
  'data:text/csv;base64,',
  'data:application/zip;base64,',
  'data:application/octet-stream;base64,',
];

const IMAGE_DATA_URL_PREFIXES = [
  'data:image/jpeg;base64,',
  'data:image/jpg;base64,',
  'data:image/png;base64,',
  'data:image/webp;base64,',
  'data:image/gif;base64,',
  'data:image/bmp;base64,',
];

export function sanitizeMediaDataUrl(rawUrl: unknown): string {
  if (typeof rawUrl !== 'string') return '';
  const trimmed = rawUrl.trim();
  if (!trimmed) return '';
  const lower = trimmed.toLowerCase();
  if (
    lower.startsWith('javascript:') ||
    lower.startsWith('data:text/html') ||
    lower.startsWith('data:image/svg')
  ) {
    return '';
  }
  const allowed = ALLOWED_DATA_URL_PREFIXES.some((prefix) => lower.startsWith(prefix));
  if (!allowed) return '';
  if (trimmed.length > 24 * 1024 * 1024) return '';
  return trimmed;
}

export function sanitizePhotoDataUrl(rawUrl: unknown): string {
  if (typeof rawUrl !== 'string') return '';
  const trimmed = rawUrl.trim();
  if (!trimmed) return '';
  const lower = trimmed.toLowerCase();
  if (!IMAGE_DATA_URL_PREFIXES.some((prefix) => lower.startsWith(prefix))) return '';
  if (trimmed.length > 10 * 1024 * 1024) return '';
  return trimmed;
}

export function hashPassword(password: string): string {
  const salt = crypto.randomBytes(16).toString('hex');
  const derived = crypto.scryptSync(password, salt, 64).toString('hex');
  return `${salt}:${derived}`;
}

export function verifyPassword(password: string, storedHash: string): boolean {
  const parts = storedHash.split(':');
  if (parts.length !== 2) return false;
  const [salt, expectedHex] = parts;
  if (!salt || !expectedHex) return false;
  const derived = crypto.scryptSync(password, salt, 64);
  const expected = Buffer.from(expectedHex, 'hex');
  if (derived.length !== expected.length) return false;
  return crypto.timingSafeEqual(derived, expected);
}

export function hashSessionToken(token: string): string {
  return crypto.createHash('sha256').update(token).digest('hex');
}

export async function countAdmins(): Promise<number> {
  const row = await query(
    `SELECT COUNT(*) AS cnt FROM users WHERE role IN ('tenantadmin', 'admin')`
  );
  return Number(row.rows[0]?.cnt ?? 0);
}

export async function countTenantAdmins(): Promise<number> {
  const row = await query(
    `SELECT COUNT(*) AS cnt FROM users WHERE role = 'tenantadmin'`
  );
  return Number(row.rows[0]?.cnt ?? 0);
}

export async function countUsers(): Promise<number> {
  const row = await query(`SELECT COUNT(*) AS cnt FROM users`);
  return Number(row.rows[0]?.cnt ?? 0);
}

function mapUserRow(row: {
  id: string;
  username: string;
  email: string;
  full_name: string;
  department: string;
  role: AppRole;
  profile_type: UserProfileType;
  created_at: string;
}): DbUser {
  return {
    id: row.id,
    username: row.username,
    email: row.email,
    fullName: row.full_name,
    department: row.department,
    role: row.role,
    profileType: row.profile_type,
    createdAt: row.created_at,
  };
}

export async function findUserByIdentifier(
  identifier: string
): Promise<(DbUser & { passwordHash: string }) | null> {
  const normalized = identifier.trim().toLowerCase();
  const row = await query(
    `SELECT id, username, email, full_name, department, role, profile_type, password_hash, created_at
     FROM users WHERE lower(email) = $1 OR lower(username) = $2`
  , [normalized, normalized]);

  if (row.rows.length === 0) return null;
  const r = row.rows[0] as {
    id: string;
    username: string;
    email: string;
    full_name: string;
    department: string;
    role: AppRole;
    profile_type: UserProfileType;
    password_hash: string;
    created_at: string;
  };
  return {
    ...mapUserRow(r),
    passwordHash: r.password_hash,
  };
}

export async function findUserByEmail(
  email: string
): Promise<(DbUser & { passwordHash: string }) | null> {
  return findUserByIdentifier(email);
}

export async function findUserById(id: string): Promise<DbUser | null> {
  const row = await query(
    `SELECT id, username, email, full_name, department, role, profile_type, created_at
     FROM users WHERE id = $1`
  , [id]);

  if (row.rows.length === 0) return null;
  return mapUserRow(row.rows[0] as {
    id: string;
    username: string;
    email: string;
    full_name: string;
    department: string;
    role: AppRole;
    profile_type: UserProfileType;
    created_at: string;
  });
}

export async function listAllUsers(limit = 200): Promise<DbUser[]> {
  const rows = await query(
    `SELECT id, username, email, full_name, department, role, profile_type, created_at
     FROM users
     ORDER BY CASE role
       WHEN 'tenantadmin' THEN 0
       WHEN 'admin' THEN 1
       WHEN 'viewer' THEN 2
       ELSE 3
     END, created_at DESC
     LIMIT $1`
  , [limit]);

  return rows.rows.map((r: {
    id: string;
    username: string;
    email: string;
    full_name: string;
    department: string;
    role: AppRole;
    profile_type: UserProfileType;
    created_at: string;
  }) => mapUserRow(r));
}

export async function createUser(input: {
  username?: string;
  email: string;
  fullName: string;
  department: string;
  role: AppRole;
  profileType?: UserProfileType;
  password: string;
}): Promise<DbUser> {
  const id = crypto.randomUUID();
  const email = input.email.trim().toLowerCase();
  const username = (input.username?.trim() || email).toLowerCase();
  const profileType: UserProfileType =
    input.profileType ?? (input.role === 'visitor' ? 'visitor' : 'staff');
  const createdAt = new Date().toISOString();
  const passwordHash = hashPassword(input.password);

  await query(
    `INSERT INTO users (id, username, email, full_name, department, role, profile_type, password_hash, created_at)
     VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)`
  , [
    id,
    username,
    email,
    input.fullName.trim(),
    input.department.trim(),
    input.role,
    profileType,
    passwordHash,
    createdAt,
  ]);

  return {
    id,
    username,
    email,
    fullName: input.fullName.trim(),
    department: input.department.trim(),
    role: input.role,
    profileType,
    createdAt,
  };
}

export async function updateUserRoleAndProfile(
  id: string,
  role: AppRole,
  profileType: UserProfileType
): Promise<DbUser | null> {
  await query(`UPDATE users SET role = $1, profile_type = $2 WHERE id = $3`, [
    role,
    profileType,
    id,
  ]);
  return findUserById(id);
}

export async function resetUserPasswordAndProfile(input: {
  userId: string;
  password: string;
  role?: AppRole;
  profileType?: UserProfileType;
}): Promise<DbUser | null> {
  const existing = await findUserById(input.userId);
  if (!existing) return null;
  const passwordHash = hashPassword(input.password);
  const nextRole = input.role ?? existing.role;
  const nextProfile = input.profileType ?? existing.profileType;
  await query(
    `UPDATE users SET password_hash = $1, role = $2, profile_type = $3 WHERE id = $4`,
    [passwordHash, nextRole, nextProfile, input.userId]
  );
  return findUserById(input.userId);
}

export async function upsertEnvAdminUser(email: string, password: string): Promise<DbUser> {
  const normalized = email.trim().toLowerCase();
  const existing = await findUserByEmail(normalized);
  const passwordHash = hashPassword(password);
  if (existing) {
    await query(
      `UPDATE users SET role = 'tenantadmin', profile_type = 'staff', password_hash = $1 WHERE id = $2`,
      [passwordHash, existing.id]
    );
    return {
      id: existing.id,
      username: existing.username,
      email: existing.email,
      fullName: existing.fullName,
      department: existing.department,
      role: 'tenantadmin',
      profileType: 'staff',
      createdAt: existing.createdAt,
    };
  }
  return createUser({
    username: normalized,
    email: normalized,
    fullName: 'STJ Tenant Admin',
    department: 'Embedded R&D (Okhla HQ)',
    role: 'tenantadmin',
    profileType: 'staff',
    password,
  });
}

export async function registerSessionJti(
  jti: string,
  userId: string,
  expiresAtIso: string
): Promise<void> {
  await query(`DELETE FROM sessions WHERE expires_at <= $1`, [new Date().toISOString()]);
  await query(
    `INSERT INTO sessions (token_hash, user_id, expires_at, created_at)
     VALUES ($1, $2, $3, $4)`
  , [hashSessionToken(jti), userId, expiresAtIso, new Date().toISOString()]);
}

export async function getUserByActiveSessionJti(jti: string): Promise<DbUser | null> {
  if (!jti) return null;
  const tokenHash = hashSessionToken(jti);
  const now = new Date().toISOString();
  const row = await query(
    `SELECT u.id, u.username, u.email, u.full_name, u.department, u.role, u.profile_type, u.created_at
     FROM sessions s
     JOIN users u ON u.id = s.user_id
     WHERE s.token_hash = $1 AND s.expires_at > $2`
  , [tokenHash, now]);

  if (row.rows.length === 0) return null;
  return mapUserRow(row.rows[0] as {
    id: string;
    username: string;
    email: string;
    full_name: string;
    department: string;
    role: AppRole;
    profile_type: UserProfileType;
    created_at: string;
  });
}

export async function deleteSessionByJti(jti: string): Promise<void> {
  if (!jti) return;
  await query(`DELETE FROM sessions WHERE token_hash = $1`, [hashSessionToken(jti)]);
}

export async function getIdempotentResponse(
  key: string,
  method: string,
  reqPath: string,
  userId: string
): Promise<{ statusCode: number; body: Record<string, unknown> } | null> {
  const row = await query(
    `SELECT status_code, response_json
     FROM idempotency_keys
     WHERE key = $1 AND method = $2 AND path = $3 AND user_id = $4`
  , [key, method, reqPath, userId]);

  if (row.rows.length === 0) return null;
  try {
    return {
      statusCode: row.rows[0].status_code,
      body: JSON.parse(row.rows[0].response_json) as Record<string, unknown>,
    };
  } catch {
    return null;
  }
}

export async function saveIdempotentResponse(
  key: string,
  method: string,
  reqPath: string,
  userId: string,
  statusCode: number,
  body: Record<string, unknown>
): Promise<void> {
  await query(
    `INSERT INTO idempotency_keys (key, method, path, user_id, status_code, response_json, created_at)
     VALUES ($1, $2, $3, $4, $5, $6, $7)
     ON CONFLICT (key) DO NOTHING`
  , [key, method, reqPath, userId, statusCode, JSON.stringify(body), new Date().toISOString()]);
}

export async function listEmployeeMedia(limit = 100): Promise<DbEmployeeMedia[]> {
  const rows = await query(
    `SELECT id, user_id, title, uploader_name, department, media_type,
            file_name, mime_type, file_size_bytes, caption, media_data_url, created_at
     FROM employee_media
     ORDER BY created_at DESC
     LIMIT $1`
  , [limit]);

  return rows.rows.map((row: {
    id: string;
    user_id: string | null;
    title: string;
    uploader_name: string;
    department: string;
    media_type: 'photo' | 'video' | 'other';
    file_name: string;
    mime_type: string;
    file_size_bytes: number;
    caption: string;
    media_data_url: string;
    created_at: string;
  }) => ({
    id: row.id,
    userId: row.user_id,
    title: row.title,
    uploaderName: row.uploader_name,
    department: row.department,
    mediaType: row.media_type,
    fileName: row.file_name,
    mimeType: row.mime_type,
    fileSizeBytes: row.file_size_bytes,
    caption: row.caption,
    mediaUrl: row.media_data_url,
    createdAt: row.created_at,
  }));
}

export async function insertEmployeeMedia(record: DbEmployeeMedia): Promise<DbEmployeeMedia> {
  await query(
    `INSERT INTO employee_media (
       id, user_id, title, uploader_name, department, media_type,
       file_name, mime_type, file_size_bytes, caption, media_data_url, created_at
     ) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12)`
  , [
    record.id,
    record.userId,
    record.title,
    record.uploaderName,
    record.department,
    record.mediaType,
    record.fileName,
    record.mimeType,
    record.fileSizeBytes,
    record.caption,
    record.mediaUrl,
    record.createdAt,
  ]);
  return record;
}

export async function findEmployeeMediaById(id: string): Promise<{ id: string; userId: string | null } | null> {
  const row = await query(`SELECT id, user_id FROM employee_media WHERE id = $1`, [id]);
  if (row.rows.length === 0) return null;
  return { id: row.rows[0].id, userId: row.rows[0].user_id };
}

export async function deleteEmployeeMediaById(id: string): Promise<boolean> {
  const result = await query(`DELETE FROM employee_media WHERE id = $1`, [id]);
  return Number(result.rowCount ?? 0) > 0;
}

export async function insertSubmission(record: DbSubmissionRecord): Promise<DbSubmissionRecord> {
  await query(
    `INSERT INTO submissions (reference_id, type, payload_json, created_at)
     VALUES ($1, $2, $3, $4)`
  , [record.referenceId, record.type, JSON.stringify(record.payload), record.createdAt]);
  return record;
}

export async function listSubmissions(limit = 200): Promise<DbSubmissionRecord[]> {
  const rows = await query(
    `SELECT reference_id, type, payload_json, created_at
     FROM submissions
     ORDER BY created_at DESC
     LIMIT $1`
  , [limit]);

  return rows.rows.map((row: {
    reference_id: string;
    type: string;
    payload_json: string;
    created_at: string;
  }) => {
    let parsed: Record<string, unknown> = {};
    try {
      parsed = JSON.parse(row.payload_json) as Record<string, unknown>;
    } catch {
      parsed = {};
    }
    return {
      referenceId: row.reference_id,
      type: row.type,
      createdAt: row.created_at,
      payload: parsed,
    };
  });
}

export async function listVacancies(includeClosed: boolean, limit = 100): Promise<DbVacancy[]> {
  const sql = includeClosed
    ? `SELECT id, user_id, posted_by, title, department, locations, employment_type,
              experience, description, status, created_at, closed_at
       FROM vacancies
       ORDER BY CASE WHEN status = 'open' THEN 0 ELSE 1 END, created_at DESC
       LIMIT $1`
    : `SELECT id, user_id, posted_by, title, department, locations, employment_type,
              experience, description, status, created_at, closed_at
       FROM vacancies
       WHERE status = 'open'
       ORDER BY created_at DESC
       LIMIT $1`;

  const rows = await query(sql, [limit]);

  return rows.rows.map((row: {
    id: string;
    user_id: string | null;
    posted_by: string;
    title: string;
    department: string;
    locations: string;
    employment_type: string;
    experience: string;
    description: string;
    status: 'open' | 'closed';
    created_at: string;
    closed_at: string | null;
  }) => ({
    id: row.id,
    userId: row.user_id,
    postedBy: row.posted_by,
    title: row.title,
    department: row.department,
    locations: row.locations,
    employmentType: row.employment_type,
    experience: row.experience,
    description: row.description,
    status: row.status,
    createdAt: row.created_at,
    closedAt: row.closed_at,
  }));
}

export async function insertVacancy(record: DbVacancy): Promise<DbVacancy> {
  await query(
    `INSERT INTO vacancies (
       id, user_id, posted_by, title, department, locations,
       employment_type, experience, description, status, created_at, closed_at
     ) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12)`
  , [
    record.id,
    record.userId,
    record.postedBy,
    record.title,
    record.department,
    record.locations,
    record.employmentType,
    record.experience,
    record.description,
    record.status,
    record.createdAt,
    record.closedAt,
  ]);
  return record;
}

export async function findVacancyById(id: string): Promise<DbVacancy | null> {
  const row = await query(
    `SELECT id, user_id, posted_by, title, department, locations, employment_type,
            experience, description, status, created_at, closed_at
     FROM vacancies WHERE id = $1`
  , [id]);

  if (row.rows.length === 0) return null;
  return {
    id: row.rows[0].id,
    userId: row.rows[0].user_id,
    postedBy: row.rows[0].posted_by,
    title: row.rows[0].title,
    department: row.rows[0].department,
    locations: row.rows[0].locations,
    employmentType: row.rows[0].employment_type,
    experience: row.rows[0].experience,
    description: row.rows[0].description,
    status: row.rows[0].status,
    createdAt: row.rows[0].created_at,
    closedAt: row.rows[0].closed_at,
  };
}

export async function updateVacancyStatus(
  id: string,
  status: 'open' | 'closed'
): Promise<DbVacancy | null> {
  const closedAt = status === 'closed' ? new Date().toISOString() : null;
  await query(`UPDATE vacancies SET status = $1, closed_at = $2 WHERE id = $3`, [
    status,
    closedAt,
    id,
  ]);
  return findVacancyById(id);
}

export async function deleteVacancyById(id: string): Promise<boolean> {
  const result = await query(`DELETE FROM vacancies WHERE id = $1`, [id]);
  return Number(result.rowCount ?? 0) > 0;
}

function mapCandidateApplicationRow(row: {
  id: string;
  vacancy_id: string | null;
  role_title: string;
  full_name: string;
  email: string;
  phone: string;
  preferred_city: string;
  summary: string;
  resume_file_name: string;
  resume_mime_type: string;
  resume_data_url: string;
  profile_type: 'recruitment';
  status: 'pending_hr' | 'interview_confirmed' | 'completed' | 'rejected';
  candidate_user_id: string | null;
  candidate_username: string;
  confirmed_by: string;
  hr_notes: string;
  created_at: string;
  confirmed_at: string | null;
}): DbCandidateApplication {
  return {
    id: row.id,
    vacancyId: row.vacancy_id,
    roleTitle: row.role_title,
    fullName: row.full_name,
    email: row.email,
    phone: row.phone,
    preferredCity: row.preferred_city,
    summary: row.summary,
    resumeFileName: row.resume_file_name,
    resumeMimeType: row.resume_mime_type,
    resumeDataUrl: row.resume_data_url,
    profileType: row.profile_type,
    status: row.status,
    candidateUserId: row.candidate_user_id,
    candidateUsername: row.candidate_username,
    confirmedBy: row.confirmed_by,
    hrNotes: row.hr_notes,
    createdAt: row.created_at,
    confirmedAt: row.confirmed_at,
  };
}

export async function insertCandidateApplication(
  record: DbCandidateApplication
): Promise<DbCandidateApplication> {
  await query(
    `INSERT INTO candidate_applications (
       id, vacancy_id, role_title, full_name, email, phone, preferred_city,
       summary, resume_file_name, resume_mime_type, resume_data_url, profile_type,
       status, candidate_user_id, candidate_username, confirmed_by, hr_notes,
       created_at, confirmed_at
     ) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19)`
  , [
    record.id,
    record.vacancyId,
    record.roleTitle,
    record.fullName,
    record.email,
    record.phone,
    record.preferredCity,
    record.summary,
    record.resumeFileName,
    record.resumeMimeType,
    record.resumeDataUrl,
    record.profileType,
    record.status,
    record.candidateUserId,
    record.candidateUsername,
    record.confirmedBy,
    record.hrNotes,
    record.createdAt,
    record.confirmedAt,
  ]);
  return record;
}

export async function listCandidateApplications(limit = 150): Promise<DbCandidateApplication[]> {
  const rows = await query(
    `SELECT id, vacancy_id, role_title, full_name, email, phone, preferred_city,
            summary, resume_file_name, resume_mime_type, resume_data_url, profile_type,
            status, candidate_user_id, candidate_username, confirmed_by, hr_notes,
            created_at, confirmed_at
     FROM candidate_applications
     ORDER BY created_at DESC
     LIMIT $1`
  , [limit]);

  return rows.rows.map(mapCandidateApplicationRow);
}

export async function findCandidateApplicationById(id: string): Promise<DbCandidateApplication | null> {
  const row = await query(
    `SELECT id, vacancy_id, role_title, full_name, email, phone, preferred_city,
            summary, resume_file_name, resume_mime_type, resume_data_url, profile_type,
            status, candidate_user_id, candidate_username, confirmed_by, hr_notes,
            created_at, confirmed_at
     FROM candidate_applications WHERE id = $1`
  , [id]);

  if (row.rows.length === 0) return null;
  return mapCandidateApplicationRow(row.rows[0]);
}

export async function listCandidateApplicationsByUserId(userId: string): Promise<DbCandidateApplication[]> {
  const rows = await query(
    `SELECT id, vacancy_id, role_title, full_name, email, phone, preferred_city,
            summary, resume_file_name, resume_mime_type, resume_data_url, profile_type,
            status, candidate_user_id, candidate_username, confirmed_by, hr_notes,
            created_at, confirmed_at
     FROM candidate_applications
     WHERE candidate_user_id = $1
     ORDER BY created_at DESC`
  , [userId]);

  return rows.rows.map(mapCandidateApplicationRow);
}

export async function confirmCandidateApplicationInterview(input: {
  applicationId: string;
  candidateUserId: string;
  candidateUsername: string;
  confirmedBy: string;
  hrNotes: string;
}): Promise<DbCandidateApplication | null> {
  const now = new Date().toISOString();
  await query(
    `UPDATE candidate_applications
     SET status = 'interview_confirmed',
         candidate_user_id = $1,
         candidate_username = $2,
         confirmed_by = $3,
         hr_notes = $4,
         confirmed_at = $5
     WHERE id = $6`
  , [
    input.candidateUserId,
    input.candidateUsername,
    input.confirmedBy,
    input.hrNotes,
    now,
    input.applicationId,
  ]);
  return findCandidateApplicationById(input.applicationId);
}

export async function insertCandidateDocument(
  record: DbCandidateDocument
): Promise<DbCandidateDocument> {
  await query(
    `INSERT INTO candidate_documents (
       id, application_id, user_id, doc_category, title, file_name,
       mime_type, file_size_bytes, file_data_url, notes, uploaded_at
     ) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11)`
  , [
    record.id,
    record.applicationId,
    record.userId,
    record.docCategory,
    record.title,
    record.fileName,
    record.mimeType,
    record.fileSizeBytes,
    record.fileDataUrl,
    record.notes,
    record.uploadedAt,
  ]);
  return record;
}

export async function listCandidateDocumentsByApplication(
  applicationId: string
): Promise<DbCandidateDocument[]> {
  const rows = await query(
    `SELECT id, application_id, user_id, doc_category, title, file_name,
            mime_type, file_size_bytes, file_data_url, notes, uploaded_at
     FROM candidate_documents
     WHERE application_id = $1
     ORDER BY uploaded_at DESC`
  , [applicationId]);

  return rows.rows.map((row: {
    id: string;
    application_id: string;
    user_id: string;
    doc_category: CandidateDocCategory;
    title: string;
    file_name: string;
    mime_type: string;
    file_size_bytes: number;
    file_data_url: string;
    notes: string;
    uploaded_at: string;
  }) => ({
    id: row.id,
    applicationId: row.application_id,
    userId: row.user_id,
    docCategory: row.doc_category,
    title: row.title,
    fileName: row.file_name,
    mimeType: row.mime_type,
    fileSizeBytes: row.file_size_bytes,
    fileDataUrl: row.file_data_url,
    notes: row.notes,
    uploadedAt: row.uploaded_at,
  }));
}

export async function listCandidateDocumentsByUser(userId: string): Promise<DbCandidateDocument[]> {
  const rows = await query(
    `SELECT id, application_id, user_id, doc_category, title, file_name,
            mime_type, file_size_bytes, file_data_url, notes, uploaded_at
     FROM candidate_documents
     WHERE user_id = $1
     ORDER BY uploaded_at DESC`
  , [userId]);

  return rows.rows.map((row: {
    id: string;
    application_id: string;
    user_id: string;
    doc_category: CandidateDocCategory;
    title: string;
    file_name: string;
    mime_type: string;
    file_size_bytes: number;
    file_data_url: string;
    notes: string;
    uploaded_at: string;
  }) => ({
    id: row.id,
    applicationId: row.application_id,
    userId: row.user_id,
    docCategory: row.doc_category,
    title: row.title,
    fileName: row.file_name,
    mimeType: row.mime_type,
    fileSizeBytes: row.file_size_bytes,
    fileDataUrl: row.file_data_url,
    notes: row.notes,
    uploadedAt: row.uploaded_at,
  }));
}

export async function findCandidateDocumentById(id: string): Promise<{ id: string; userId: string } | null> {
  const row = await query(`SELECT id, user_id FROM candidate_documents WHERE id = $1`, [id]);
  if (row.rows.length === 0) return null;
  return { id: row.rows[0].id, userId: row.rows[0].user_id };
}

export async function deleteCandidateDocumentById(id: string): Promise<boolean> {
  const result = await query(`DELETE FROM candidate_documents WHERE id = $1`, [id]);
  return Number(result.rowCount ?? 0) > 0;
}

function mapInterviewRow(row: {
  id: string;
  application_id: string;
  user_id: string;
  candidate_name: string;
  candidate_email: string;
  role_title: string;
  interview_date: string;
  interview_time: string;
  interview_mode: 'In-Person (Okhla HQ)' | 'Video Call' | 'Regional Hub';
  panel_notes: string;
  status: 'scheduled' | 'rescheduled' | 'completed' | 'cancelled';
  created_at: string;
  updated_at: string;
}): DbInterviewSchedule {
  return {
    id: row.id,
    applicationId: row.application_id,
    userId: row.user_id,
    candidateName: row.candidate_name,
    candidateEmail: row.candidate_email,
    roleTitle: row.role_title,
    interviewDate: row.interview_date,
    interviewTime: row.interview_time,
    interviewMode: row.interview_mode,
    panelNotes: row.panel_notes,
    status: row.status,
    createdAt: row.created_at,
    updatedAt: row.updated_at,
  };
}

export async function upsertInterviewSchedule(
  record: DbInterviewSchedule
): Promise<DbInterviewSchedule> {
  const existing = await query(
    `SELECT id FROM interview_schedules WHERE application_id = $1`
  , [record.applicationId]);

  if (existing.rows.length > 0) {
    await query(
      `UPDATE interview_schedules
       SET interview_date = $1, interview_time = $2, interview_mode = $3,
           panel_notes = $4, status = $5, updated_at = $6
       WHERE id = $7`
    , [
      record.interviewDate,
      record.interviewTime,
      record.interviewMode,
      record.panelNotes,
      record.status,
      record.updatedAt,
      existing.rows[0].id,
    ]);
    const updated = await query(
      `SELECT * FROM interview_schedules WHERE id = $1`
    , [existing.rows[0].id]);
    return mapInterviewRow(updated.rows[0]);
  }

  await query(
    `INSERT INTO interview_schedules (
       id, application_id, user_id, candidate_name, candidate_email,
       role_title, interview_date, interview_time, interview_mode,
       panel_notes, status, created_at, updated_at
     ) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13)`
  , [
    record.id,
    record.applicationId,
    record.userId,
    record.candidateName,
    record.candidateEmail,
    record.roleTitle,
    record.interviewDate,
    record.interviewTime,
    record.interviewMode,
    record.panelNotes,
    record.status,
    record.createdAt,
    record.updatedAt,
  ]);
  return record;
}

export async function listInterviewSchedules(limit = 200): Promise<DbInterviewSchedule[]> {
  const rows = await query(
    `SELECT id, application_id, user_id, candidate_name, candidate_email,
            role_title, interview_date, interview_time, interview_mode,
            panel_notes, status, created_at, updated_at
     FROM interview_schedules
     ORDER BY interview_date ASC, interview_time ASC
     LIMIT $1`
  , [limit]);

  return rows.rows.map(mapInterviewRow);
}

export async function listInterviewSchedulesByUserId(userId: string): Promise<DbInterviewSchedule[]> {
  const rows = await query(
    `SELECT id, application_id, user_id, candidate_name, candidate_email,
            role_title, interview_date, interview_time, interview_mode,
            panel_notes, status, created_at, updated_at
     FROM interview_schedules
     WHERE user_id = $1
     ORDER BY interview_date ASC, interview_time ASC`
  , [userId]);

  return rows.rows.map(mapInterviewRow);
}

function mapVisitorPassRow(row: {
  id: string;
  visitor_user_id: string | null;
  visitor_username: string;
  full_name: string;
  email: string;
  phone: string;
  organization: string;
  purpose_of_visit: string;
  department_to_visit: string;
  preferred_date: string;
  requested_time: string;
  visit_hours: string;
  photo_data_url: string;
  notes: string;
  status: 'pending_approval' | 'approved_awaiting_submission' | 'confirmed' | 'rejected';
  approved_by: string;
  requested_at: string;
  approved_at: string | null;
  confirmed_at: string | null;
}): DbVisitorPass {
  return {
    id: row.id,
    visitorUserId: row.visitor_user_id,
    visitorUsername: row.visitor_username,
    fullName: row.full_name,
    email: row.email,
    phone: row.phone,
    organization: row.organization,
    purposeOfVisit: row.purpose_of_visit,
    departmentToVisit: row.department_to_visit,
    preferredDate: row.preferred_date,
    requestedTime: row.requested_time,
    visitHours: row.visit_hours,
    photoDataUrl: row.photo_data_url,
    notes: row.notes,
    status: row.status,
    approvedBy: row.approved_by,
    requestedAt: row.requested_at,
    approvedAt: row.approved_at,
    confirmedAt: row.confirmed_at,
  };
}

export async function insertVisitorPass(record: DbVisitorPass): Promise<DbVisitorPass> {
  await query(
    `INSERT INTO visitor_passes (
       id, visitor_user_id, visitor_username, full_name, email, phone, organization,
       purpose_of_visit, department_to_visit, preferred_date, requested_time, visit_hours,
       photo_data_url, notes, status, approved_by, requested_at, approved_at, confirmed_at
     ) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19)`
  , [
    record.id,
    record.visitorUserId,
    record.visitorUsername,
    record.fullName,
    record.email,
    record.phone,
    record.organization,
    record.purposeOfVisit,
    record.departmentToVisit,
    record.preferredDate,
    record.requestedTime,
    record.visitHours,
    record.photoDataUrl,
    record.notes,
    record.status,
    record.approvedBy,
    record.requestedAt,
    record.approvedAt,
    record.confirmedAt,
  ]);
  return record;
}

export async function listVisitorPasses(limit = 150): Promise<DbVisitorPass[]> {
  const rows = await query(`SELECT * FROM visitor_passes ORDER BY requested_at DESC LIMIT $1`, [limit]);
  return rows.rows.map(mapVisitorPassRow);
}

export async function listVisitorPassesByUserId(userId: string): Promise<DbVisitorPass[]> {
  const rows = await query(`SELECT * FROM visitor_passes WHERE visitor_user_id = $1 ORDER BY requested_at DESC`, [userId]);
  return rows.rows.map(mapVisitorPassRow);
}

export async function findVisitorPassById(id: string): Promise<DbVisitorPass | null> {
  const row = await query(`SELECT * FROM visitor_passes WHERE id = $1`, [id]);
  if (row.rows.length === 0) return null;
  return mapVisitorPassRow(row.rows[0]);
}

export async function approveVisitorPass(input: {
  passId: string;
  visitorUserId: string;
  visitorUsername: string;
  approvedBy: string;
}): Promise<DbVisitorPass | null> {
  const now = new Date().toISOString();
  await query(
    `UPDATE visitor_passes
     SET status = 'approved_awaiting_submission',
         visitor_user_id = $1,
         visitor_username = $2,
         approved_by = $3,
         approved_at = $4
     WHERE id = $5`
  , [
    input.visitorUserId,
    input.visitorUsername,
    input.approvedBy,
    now,
    input.passId,
  ]);
  return findVisitorPassById(input.passId);
}

export async function rejectVisitorPass(passId: string, approvedBy: string): Promise<DbVisitorPass | null> {
  await query(
    `UPDATE visitor_passes SET status = 'rejected', approved_by = $1 WHERE id = $2`,
    [approvedBy, passId]
  );
  return findVisitorPassById(passId);
}

export async function confirmVisitorPassSubmission(input: {
  passId: string;
  fullName: string;
  email: string;
  phone: string;
  organization: string;
  purposeOfVisit: string;
  departmentToVisit: string;
  preferredDate: string;
  requestedTime: string;
  visitHours: string;
  photoDataUrl: string;
  notes: string;
}): Promise<DbVisitorPass | null> {
  const now = new Date().toISOString();
  await query(
    `UPDATE visitor_passes
     SET full_name = $1,
         email = $2,
         phone = $3,
         organization = $4,
         purpose_of_visit = $5,
         department_to_visit = $6,
         preferred_date = $7,
         requested_time = $8,
         visit_hours = $9,
         photo_data_url = $10,
         notes = $11,
         status = 'confirmed',
         confirmed_at = $12
     WHERE id = $13`
  , [
    input.fullName,
    input.email,
    input.phone,
    input.organization,
    input.purposeOfVisit,
    input.departmentToVisit,
    input.preferredDate,
    input.requestedTime,
    input.visitHours,
    input.photoDataUrl,
    input.notes,
    now,
    input.passId,
  ]);
  return findVisitorPassById(input.passId);
}

export async function insertEmailDispatch(record: DbEmailDispatch): Promise<DbEmailDispatch> {
  await query(
    `INSERT INTO email_dispatches (
       id, category, related_id, recipient_email, recipient_name,
       username_issued, portal_path, subject, body_preview, sent_by, created_at
     ) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11)`
  , [
    record.id,
    record.category,
    record.relatedId,
    record.recipientEmail,
    record.recipientName,
    record.usernameIssued,
    record.portalPath,
    record.subject,
    record.bodyPreview,
    record.sentBy,
    record.createdAt,
  ]);
  return record;
}

export async function listEmailDispatches(limit = 100): Promise<DbEmailDispatch[]> {
  const rows = await query(
    `SELECT id, category, related_id, recipient_email, recipient_name,
            username_issued, portal_path, subject, body_preview, sent_by, created_at
     FROM email_dispatches
     ORDER BY created_at DESC
     LIMIT $1`
  , [limit]);

  return rows.rows.map((row: {
    id: string;
    category: 'recruitment_interview' | 'visitor_pass';
    related_id: string;
    recipient_email: string;
    recipient_name: string;
    username_issued: string;
    portal_path: string;
    subject: string;
    body_preview: string;
    sent_by: string;
    created_at: string;
  }) => ({
    id: row.id,
    category: row.category,
    relatedId: row.related_id,
    recipientEmail: row.recipient_email,
    recipientName: row.recipient_name,
    usernameIssued: row.username_issued,
    portalPath: row.portal_path,
    subject: row.subject,
    bodyPreview: row.body_preview,
    sentBy: row.sent_by,
    createdAt: row.created_at,
  }));
}

function mapAssessmentMasterRow(row: {
  id: string;
  category: string;
  code: string;
  label: string;
  description: string;
  sort_order: number;
  is_active: boolean;
  created_at: string;
  updated_at: string;
}): DbAssessmentMaster {
  return {
    id: row.id,
    category: row.category,
    code: row.code,
    label: row.label,
    description: row.description,
    sortOrder: row.sort_order,
    isActive: row.is_active,
    createdAt: row.created_at,
    updatedAt: row.updated_at,
  };
}

export async function listAssessmentMasters(category?: string, activeOnly = true): Promise<DbAssessmentMaster[]> {
  const sql = activeOnly
    ? category
      ? `SELECT id, category, code, label, description, sort_order, is_active, created_at, updated_at
          FROM assessment_masters
          WHERE category = $1 AND is_active = true
          ORDER BY sort_order ASC, label ASC`
      : `SELECT id, category, code, label, description, sort_order, is_active, created_at, updated_at
          FROM assessment_masters
          WHERE is_active = true
          ORDER BY category ASC, sort_order ASC, label ASC`
    : category
      ? `SELECT id, category, code, label, description, sort_order, is_active, created_at, updated_at
          FROM assessment_masters
          WHERE category = $1
          ORDER BY sort_order ASC, label ASC`
      : `SELECT id, category, code, label, description, sort_order, is_active, created_at, updated_at
          FROM assessment_masters
          ORDER BY category ASC, sort_order ASC, label ASC`;

  const rows = category
    ? await query(sql, [category])
    : await query(sql);

  return rows.rows.map(mapAssessmentMasterRow);
}

export async function getAssessmentMasterById(id: string): Promise<DbAssessmentMaster | null> {
  const row = await query(
    `SELECT id, category, code, label, description, sort_order, is_active, created_at, updated_at
     FROM assessment_masters WHERE id = $1`
  , [id]);

  if (row.rows.length === 0) return null;
  return mapAssessmentMasterRow(row.rows[0]);
}

export async function createAssessmentMaster(input: CreateAssessmentMasterInput): Promise<DbAssessmentMaster> {
  const id = crypto.randomUUID();
  const now = new Date().toISOString();
  const isActive = input.isActive ?? true;
  const sortOrder = input.sortOrder ?? 0;

  await query(
    `INSERT INTO assessment_masters (
       id, category, code, label, description, sort_order, is_active, created_at, updated_at
     ) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)`
  , [
    id,
    input.category,
    input.code,
    input.label,
    input.description ?? '',
    sortOrder,
    isActive,
    now,
    now,
  ]);
  return {
    id,
    category: input.category,
    code: input.code,
    label: input.label,
    description: input.description ?? '',
    sortOrder,
    isActive,
    createdAt: now,
    updatedAt: now,
  };
}

export async function updateAssessmentMaster(
  id: string,
  input: UpdateAssessmentMasterInput
): Promise<DbAssessmentMaster | null> {
  const existing = await getAssessmentMasterById(id);
  if (!existing) return null;

  const now = new Date().toISOString();
  const fields: string[] = [];
  const values: unknown[] = [];

  if (input.category !== undefined) {
    fields.push(`category = $${values.length + 1}`);
    values.push(input.category);
  }
  if (input.code !== undefined) {
    fields.push(`code = $${values.length + 1}`);
    values.push(input.code);
  }
  if (input.label !== undefined) {
    fields.push(`label = $${values.length + 1}`);
    values.push(input.label);
  }
  if (input.description !== undefined) {
    fields.push(`description = $${values.length + 1}`);
    values.push(input.description);
  }
  if (input.sortOrder !== undefined) {
    fields.push(`sort_order = $${values.length + 1}`);
    values.push(input.sortOrder);
  }
  if (input.isActive !== undefined) {
    fields.push(`is_active = $${values.length + 1}`);
    values.push(input.isActive);
  }

  fields.push(`updated_at = $${values.length + 1}`);
  values.push(now);
  values.push(id);

  await query(
    `UPDATE assessment_masters SET ${fields.join(', ')} WHERE id = $${values.length}`
  , values);

  return getAssessmentMasterById(id);
}

export async function deleteAssessmentMaster(id: string): Promise<boolean> {
  const result = await query(`DELETE FROM assessment_masters WHERE id = $1`, [id]);
  return Number(result.rowCount ?? 0) > 0;
}

function mapSelfAssessmentRow(row: {
  id: string;
  reference_id: string;
  customer_name: string;
  contact_person: string;
  contact_number: string;
  email: string;
  company: string;
  industry_id: string;
  industry_label: string;
  state_id: string;
  state_label: string;
  city_id: string;
  city_label: string;
  locations_count: number;
  locations_mode: string;
  location_details: string;
  headcount: number;
  headcount_by_location: string;
  work_type: string;
  reader_technologies: string;
  database_platform: string;
  has_access_control: boolean;
  has_visitor_management: boolean;
  has_company_attendance: boolean;
  has_own_bus: boolean;
  has_field_staff: boolean;
  has_contract_labour: boolean;
  has_canteen: boolean;
  has_hrms: boolean;
  has_cctv: boolean;
  has_employee_verification: boolean;
  deployment_model: string;
  requirements: string;
  locations_json: string;
  recommended_readers: number;
  recommended_reader_type: string;
  recommended_software: string;
  recommended_database: string;
  recommended_work_type: string;
  recommendation_notes: string;
  remarks: string;
  status: string;
  created_at: string;
}): DbSelfAssessment {
  return {
    id: row.id,
    referenceId: row.reference_id,
    customerName: row.customer_name,
    contactPerson: row.contact_person,
    contactNumber: row.contact_number,
    email: row.email,
    company: row.company,
    industryId: row.industry_id,
    industryLabel: row.industry_label,
    stateId: row.state_id,
    stateLabel: row.state_label,
    cityId: row.city_id,
    cityLabel: row.city_label,
    locationsCount: row.locations_count,
    locationsMode: row.locations_mode,
    locationDetails: row.location_details,
    locationsJson: row.locations_json,
    headcount: row.headcount,
    headcountByLocation: row.headcount_by_location,
    workType: row.work_type,
    readerTechnologies: row.reader_technologies,
    databasePlatform: row.database_platform,
    hasAccessControl: row.has_access_control,
    hasVisitorManagement: row.has_visitor_management,
    hasCompanyAttendance: row.has_company_attendance,
    hasOwnBus: row.has_own_bus,
    hasFieldStaff: row.has_field_staff,
    hasContractLabour: row.has_contract_labour,
    hasCanteen: row.has_canteen,
    hasHrms: row.has_hrms,
    hasCctv: row.has_cctv,
    hasEmployeeVerification: row.has_employee_verification,
    deploymentModel: row.deployment_model,
    requirements: row.requirements,
    remarks: row.remarks,
    recommendedReaders: row.recommended_readers,
    recommendedReaderType: row.recommended_reader_type,
    recommendedSoftware: row.recommended_software,
    recommendedDatabase: row.recommended_database,
    recommendedWorkType: row.recommended_work_type,
    recommendationNotes: row.recommendation_notes,
    status: row.status,
    createdAt: row.created_at,
  };
}

export async function submitSelfAssessment(input: SubmitSelfAssessmentInput): Promise<DbSelfAssessment> {
  const id = crypto.randomUUID();
  const referenceId = `SAV-ASSESS-${crypto.randomBytes(4).toString('hex').toUpperCase()}`;
  const now = new Date().toISOString();

  const locationsCount = Math.max(1, Number(input.locationsCount) || 1);
  const headcount = Math.max(0, Number(input.headcount) || 0);

  const locationsMode = input.locationsMode || (locationsCount > 1 ? 'multi' : 'single');
  const locationDetails = input.locationDetails ?? '';
  const locationsJson = input.locationsJson ?? '[]';
  const headcountByLocation = input.headcountByLocation ?? '';
  const readerTechnologies = input.readerTechnologies ?? '';
  const databasePlatform = input.databasePlatform ?? '';
  const deploymentModel = input.deploymentModel ?? 'onprem';
  const remarks = input.remarks ?? '';

  const {
    recommendedReaders,
    recommendedReaderType,
    recommendedSoftware,
    recommendedDatabase,
    recommendedWorkType,
    recommendationNotes,
  } = computeRecommendation({
    locationsCount,
    locationsMode,
    headcount,
    workType: input.workType ?? '',
    readerTechnologies,
    databasePlatform,
    industry: input.industryLabel ?? '',
    requirements: input.requirements ?? '',
    hasAccessControl: input.hasAccessControl ?? false,
    hasVisitorManagement: input.hasVisitorManagement ?? false,
    hasCompanyAttendance: input.hasCompanyAttendance ?? false,
    hasOwnBus: input.hasOwnBus ?? false,
    hasFieldStaff: input.hasFieldStaff ?? false,
    hasContractLabour: input.hasContractLabour ?? false,
    hasCanteen: input.hasCanteen ?? false,
    hasHrms: input.hasHrms ?? false,
    hasCctv: input.hasCctv ?? false,
    hasEmployeeVerification: input.hasEmployeeVerification ?? false,
    deploymentModel,
    remarks,
  });

  await query(
    `INSERT INTO self_assessments (
       id, reference_id, customer_name, contact_person, contact_number, email,
       company, industry_id, industry_label, state_id, state_label, city_id,
       city_label, locations_count, locations_mode, location_details, headcount,
       headcount_by_location, work_type, reader_technologies, database_platform,
        has_access_control, has_visitor_management, has_company_attendance,
        has_own_bus, has_field_staff, has_contract_labour, has_canteen,
        has_hrms, has_cctv, has_employee_verification, deployment_model,
        requirements, remarks,
       recommended_readers, recommended_reader_type, recommended_software,
       recommended_database, recommended_work_type, recommendation_notes,
       status, created_at
     ) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19, $20, $21, $22, $23, $24, $25, $26, $27, $28, $29, $30, $31, $32, $33, $34, $35, $36, $37, $38, $39, $40)`
  , [
    id,
    referenceId,
    input.customerName,
    input.contactPerson,
    input.contactNumber,
    input.email,
    input.company ?? '',
    input.industryId ?? '',
    input.industryLabel ?? '',
    input.stateId ?? '',
    input.stateLabel ?? '',
    input.cityId ?? '',
    input.cityLabel ?? '',
    locationsCount,
    locationsMode,
    locationDetails,
    locationsJson,
    headcount,
    headcountByLocation,
    input.workType ?? '',
    readerTechnologies,
    databasePlatform,
    input.hasAccessControl ?? false,
    input.hasVisitorManagement ?? false,
    input.hasCompanyAttendance ?? false,
    input.hasOwnBus ?? false,
    input.hasFieldStaff ?? false,
    input.hasContractLabour ?? false,
    input.hasCanteen ?? false,
    input.hasHrms ?? false,
    input.hasCctv ?? false,
    input.hasEmployeeVerification ?? false,
    deploymentModel,
    input.requirements ?? '',
    remarks,
    recommendedReaders,
    recommendedReaderType,
    recommendedSoftware,
    recommendedDatabase,
    recommendedWorkType,
    recommendationNotes,
    'submitted',
    now,
  ]);

  return {
    id,
    referenceId,
    customerName: input.customerName,
    contactPerson: input.contactPerson,
    contactNumber: input.contactNumber,
    email: input.email,
    company: input.company ?? '',
    industryId: input.industryId ?? '',
    industryLabel: input.industryLabel ?? '',
    stateId: input.stateId ?? '',
    stateLabel: input.stateLabel ?? '',
    cityId: input.cityId ?? '',
    cityLabel: input.cityLabel ?? '',
    locationsCount,
    locationsMode,
    locationDetails,
    locationsJson,
    headcount,
    headcountByLocation,
    workType: input.workType ?? '',
    readerTechnologies,
    databasePlatform,
    hasAccessControl: input.hasAccessControl ?? false,
    hasVisitorManagement: input.hasVisitorManagement ?? false,
    hasCompanyAttendance: input.hasCompanyAttendance ?? false,
    hasOwnBus: input.hasOwnBus ?? false,
    hasFieldStaff: input.hasFieldStaff ?? false,
    hasContractLabour: input.hasContractLabour ?? false,
    hasCanteen: input.hasCanteen ?? false,
    hasHrms: input.hasHrms ?? false,
    hasCctv: input.hasCctv ?? false,
    hasEmployeeVerification: input.hasEmployeeVerification ?? false,
    deploymentModel,
    requirements: input.requirements ?? '',
    remarks,
    recommendedReaders,
    recommendedReaderType,
    recommendedSoftware,
    recommendedDatabase,
    recommendedWorkType,
    recommendationNotes,
    status: 'submitted',
    createdAt: now,
  };
}

export async function listSelfAssessments(limit = 200): Promise<DbSelfAssessment[]> {
  const rows = await query(
    `SELECT id, reference_id, customer_name, contact_person, contact_number, email,
            company, industry_id, industry_label, state_id, state_label, city_id,
            city_label, locations_count, locations_mode, location_details, locations_json, headcount,
            headcount_by_location, work_type, reader_technologies, database_platform,
            has_access_control, has_visitor_management, has_company_attendance,
            has_own_bus, has_field_staff, has_contract_labour, has_canteen,
            has_hrms, has_cctv, has_employee_verification, deployment_model,
            requirements, remarks,
            recommended_readers, recommended_reader_type, recommended_software,
            recommended_database, recommended_work_type, recommendation_notes,
            status, created_at
     FROM self_assessments
     ORDER BY created_at DESC
     LIMIT $1`
  , [limit]);

  return rows.rows.map(mapSelfAssessmentRow);
}

export async function getSelfAssessmentById(id: string): Promise<DbSelfAssessment | null> {
  const row = await query(
    `SELECT id, reference_id, customer_name, contact_person, contact_number, email,
            company, industry_id, industry_label, state_id, state_label, city_id,
            city_label, locations_count, locations_mode, location_details, locations_json, headcount,
            headcount_by_location, work_type, reader_technologies, database_platform,
            has_access_control, has_visitor_management, has_company_attendance,
            has_own_bus, has_field_staff, has_contract_labour, has_canteen,
            has_hrms, has_cctv, has_employee_verification, deployment_model,
            requirements, remarks,
            recommended_readers, recommended_reader_type, recommended_software,
            recommended_database, recommended_work_type, recommendation_notes,
            status, created_at
     FROM self_assessments WHERE id = $1`
  , [id]);

  if (row.rows.length === 0) return null;
  return mapSelfAssessmentRow(row.rows[0]);
}

function computeRecommendation(input: {
  locationsCount: number;
  locationsMode: string;
  headcount: number;
  workType: string;
  readerTechnologies: string;
  databasePlatform: string;
  industry: string;
  requirements: string;
  hasAccessControl: boolean;
  hasVisitorManagement: boolean;
  hasCompanyAttendance: boolean;
  hasOwnBus: boolean;
  hasFieldStaff: boolean;
  hasContractLabour: boolean;
  hasCanteen: boolean;
  hasHrms: boolean;
  hasCctv: boolean;
  hasEmployeeVerification: boolean;
  deploymentModel: string;
  remarks: string;
}): {
  recommendedReaders: number;
  recommendedReaderType: string;
  recommendedSoftware: string;
  recommendedDatabase: string;
  recommendedWorkType: string;
  recommendationNotes: string;
} {
  const {
    locationsCount,
    locationsMode,
    headcount,
    workType,
    readerTechnologies,
    databasePlatform,
    industry,
    requirements,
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
    remarks,
  } = input;
  const q = `${workType} ${readerTechnologies} ${databasePlatform} ${industry} ${requirements} ${remarks}`.toLowerCase();

  const readersPerLocation = Math.max(1, Math.ceil(headcount / 60));
  const recommendedReaders = locationsCount * readersPerLocation;

  let recommendedReaderType = 'FT2xx / FT3xx Face + Smart Card';
  const techs = readerTechnologies.toLowerCase();
  if (techs.includes('industrial') || techs.includes('ip65') || techs.includes('rugged') || q.includes('mine') || q.includes('cement') || q.includes('steel')) {
    recommendedReaderType = 'SAVIOR Industrial Reader (MB / MX)';
  } else if (techs.includes('fingerprint') || q.includes('88xx') || q.includes('89xx')) {
    recommendedReaderType = '88xx / 89xx Fingerprint + Card';
  } else if (techs.includes('smart card') || techs.includes('mifare') || q.includes('78xx') || q.includes('79xx') || q.includes('turnstile')) {
    recommendedReaderType = '78xx / 79xx Smart Card';
  } else if (techs.includes('face') || techs.includes('ft2xx') || techs.includes('ft3xx')) {
    recommendedReaderType = 'FT2xx / FT3xx Face + Smart Card';
  } else if (techs.includes('all')) {
    recommendedReaderType = 'Multi-Technology (Face + Fingerprint + Smart Card)';
  }

  const softwareParts: string[] = [];
  if (hasCompanyAttendance || q.includes('attendance') || q.includes('time office')) softwareParts.push('Time & Attendance');
  if (hasAccessControl || q.includes('access control') || q.includes('gate')) softwareParts.push('Access Control');
  if (hasVisitorManagement || q.includes('visitor')) softwareParts.push('Visitor Management');
  if (hasContractLabour || q.includes('clms') || q.includes('contract labour')) softwareParts.push('Contract Labour (CLMS)');
  if (hasCanteen || q.includes('canteen')) softwareParts.push('Canteen Management');
  if (hasHrms || q.includes('hrms') || q.includes('payroll') || q.includes('talent') || q.includes('hire')) softwareParts.push('HRMS & Payroll');
  if (hasCctv || q.includes('cctv') || q.includes('surveillance')) softwareParts.push('CCTV Monitoring');
  if (hasEmployeeVerification || q.includes('verification') || q.includes('employee verification')) softwareParts.push('Employee Verification');
  if (hasOwnBus || hasFieldStaff || q.includes('fleet') || q.includes('bus')) softwareParts.push('Fleet Management');
  if (q.includes('mobile') || q.includes('hrms') || q.includes('gps') || q.includes('payslip')) softwareParts.push('SAVIOR Copilot for HRMS (Mobile)');
  let recommendedSoftware = softwareParts.length > 0 ? softwareParts.join(' + ') : 'Time & Attendance + Workforce';
  if (softwareParts.length >= 4 || q.includes('full suite') || q.includes('8-app')) {
    recommendedSoftware = 'Full ZTA 8-App Suite';
  }

  let recommendedDatabase = databasePlatform || 'Cloud SQL (Azure SQL)';
  if (!databasePlatform) {
    if (q.includes('oracle') || q.includes('mssql') || q.includes('sql server')) {
      recommendedDatabase = databasePlatform || 'On-Premises SQL Server';
    } else if (q.includes('on-prem') || q.includes('air-gap') || q.includes('private dc')) {
      recommendedDatabase = 'On-Premises SQL Server';
    } else if (q.includes('sap') || q.includes('hana')) {
      recommendedDatabase = 'SAP HANA';
    } else if (q.includes('no database') || q.includes('none')) {
      recommendedDatabase = 'No Database (File-based)';
    } else {
      recommendedDatabase = 'Cloud SQL (Azure SQL)';
    }
  }

  const recommendedDeployment = deploymentModel || 'onprem';

  const modules = [
    hasCompanyAttendance ? 'Company Attendance' : null,
    hasAccessControl ? 'Access Control' : null,
    hasVisitorManagement ? 'Visitor Management' : null,
    hasCanteen ? 'Canteen Management' : null,
    hasHrms ? 'HRMS & Payroll' : null,
    hasCctv ? 'CCTV Monitoring' : null,
    hasEmployeeVerification ? 'Employee Verification' : null,
    hasOwnBus ? 'Company Bus / Fleet' : null,
    hasFieldStaff ? 'Field Staff Tracking' : null,
    hasContractLabour ? 'Contract Labour' : null,
  ].filter(Boolean).join(', ') || 'Time & Attendance';

  const notes = `Recommended ${recommendedReaders} reader(s) across ${locationsCount} location(s) (${locationsMode}) for ${headcount} headcount. Reader tech: ${recommendedReaderType}. Modules: ${modules}. Database: ${recommendedDatabase}. Deployment: ${recommendedDeployment}. Industry: ${industry || 'Not specified'}. ${remarks ? `Remarks: ${remarks}` : ''}`;

  return {
    recommendedReaders,
    recommendedReaderType,
    recommendedSoftware,
    recommendedDatabase,
    recommendedWorkType: modules,
    recommendationNotes: notes,
  };
}
