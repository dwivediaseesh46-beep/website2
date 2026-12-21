import { useState, useEffect, useCallback } from 'react';
import { useSavior } from '../context/SaviorContext';
import { Link } from 'react-router-dom';
import { CentralDataGrid, GridModal, type GridColumn } from '../components/CentralDataGrid';

const API_BASE = '/api/v3';

function fapiHeaders(token: string | null, extra?: Record<string, string>): HeadersInit {
  const headers: Record<string, string> = {
    'x-fapi-interaction-id':
      typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function'
        ? crypto.randomUUID()
        : `${Date.now()}`,
    ...extra,
  };
  if (token) headers.Authorization = `Bearer ${token}`;
  return headers;
}

interface FapiEnvelope<T = any> {
  ok: boolean;
  data: T | null;
  error: { status: number; code: string; error: string } | null;
  meta: { apiVersion: string; interactionId: string; service: string; timestamp: string };
}

async function apiFetch<T>(path: string, token: string | null, opts: RequestInit = {}): Promise<{
  ok: boolean;
  status: number;
  data: T | null;
  error: string | null;
}> {
  const res = await fetch(`${API_BASE}${path}`, {
    ...opts,
    headers: fapiHeaders(token, opts.headers as Record<string, string>),
  });
  let envelope: FapiEnvelope<T> = {
    ok: res.ok,
    data: null,
    error: null,
    meta: { apiVersion: '', interactionId: '', service: '', timestamp: '' },
  };
  try {
    envelope = (await res.json()) as FapiEnvelope<T>;
  } catch {}
  return {
    ok: envelope.ok,
    status: res.status,
    data: envelope.data,
    error: envelope.error ? envelope.error.error : null,
  };
}

// ---------- Domain interfaces (backend JSON contract) ----------
interface AppraisalCycle {
  id: string;
  code: string;
  name: string;
  description: string;
  cycleType: string;
  startDate: string;
  endDate: string;
  selfAssessmentStart?: string | null;
  selfAssessmentEnd?: string | null;
  managerReviewStart?: string | null;
  managerReviewEnd?: string | null;
  peerReviewStart?: string | null;
  peerReviewEnd?: string | null;
  calibrationStart?: string | null;
  calibrationEnd?: string | null;
  status: string;
  isActive: boolean;
  tenantId: string;
  createdId: string;
  updatedId: string;
  createdDate: string;
  updatedDate: string;
  createdAt: string;
  updatedAt: string;
  deletedAt?: string | null;
}

interface CompetencyFramework {
  id: string;
  code: string;
  name: string;
  description: string;
  version: string;
  isDefault: boolean;
  isActive: boolean;
  tenantId: string;
  createdId: string;
  updatedId: string;
  createdDate: string;
  updatedDate: string;
  createdAt: string;
  updatedAt: string;
  deletedAt?: string | null;
}

interface Competency {
  id: string;
  frameworkId: string;
  parentId?: string | null;
  code: string;
  name: string;
  description: string;
  category: string;
  weight: number;
  level: number;
  sortOrder: number;
  isActive: boolean;
  tenantId: string;
  createdId: string;
  createdDate: string;
}

interface RatingScale {
  id: string;
  code: string;
  name: string;
  description: string;
  minScore: number;
  maxScore: number;
  isDefault: boolean;
  tenantId: string;
  createdId: string;
  createdDate: string;
}

interface Appraisal {
  id: string;
  cycleId: string;
  employeeId: string;
  managerId?: string | null;
  templateId?: string | null;
  status: string;
  selfScore?: number | null;
  managerScore?: number | null;
  peerScore?: number | null;
  finalScore?: number | null;
  overallRating?: string | null;
  strengths: string;
  improvementAreas: string;
  goals: string;
  tenantId: string;
  createdId: string;
  updatedId: string;
  createdDate: string;
  updatedDate: string;
  createdAt: string;
  updatedAt: string;
  deletedAt?: string | null;
}

interface AppraisalFeedback {
  id: string;
  appraisalId: string;
  reviewerId: string;
  reviewerType: string;
  relationship: string;
  competencyId?: string | null;
  rating?: number | null;
  comments: string;
  strengths: string;
  improvementAreas: string;
  status: string;
  submittedAt?: string | null;
  tenantId: string;
  createdId: string;
  createdDate: string;
}

interface AppraisalGoal {
  id: string;
  appraisalId: string;
  title: string;
  description: string;
  goalType: string;
  targetDate?: string | null;
  status: string;
  progress: number;
  tenantId: string;
  createdId: string;
  createdDate: string;
}

const CYCLE_STATUSES = ['draft', 'planned', 'self_assessment', 'manager_review', 'peer_review', 'calibration', 'finalized', 'closed', 'archived'];
const APPRAISAL_STATUSES = ['draft', 'self_assessment', 'manager_review', 'peer_review', 'calibration', 'finalized', 'acknowledged', 'disputed'];

export function AppraisalPage() {
  const { authToken, currentUser, logout } = useSavior();
  const isOps =
    currentUser?.role === 'tenantadmin' ||
    currentUser?.role === 'admin' ||
    currentUser?.role === 'approver';

  const [cycles, setCycles] = useState<AppraisalCycle[]>([]);
  const [frameworks, setFrameworks] = useState<CompetencyFramework[]>([]);
  const [scales, setScales] = useState<RatingScale[]>([]);
  const [appraisals, setAppraisals] = useState<Appraisal[]>([]);
  const [competencies, setCompetencies] = useState<Competency[]>([]);
  const [feedback, setFeedback] = useState<AppraisalFeedback[]>([]);
  const [goals, setGoals] = useState<AppraisalGoal[]>([]);
  const [loading, setLoading] = useState(true);
  const [activeTab, setActiveTab] = useState<'cycles' | 'frameworks' | 'scales' | 'appraisals'>('cycles');
  const [selectedFramework, setSelectedFramework] = useState<CompetencyFramework | null>(null);
  const [selectedAppraisal, setSelectedAppraisal] = useState<Appraisal | null>(null);
  const [banner, setBanner] = useState<{ kind: 'ok' | 'err'; text: string } | null>(null);

  const loadCycles = useCallback(async () => {
    if (!authToken) return;
    try {
      const { ok, data, error } = await apiFetch<{ cycles: AppraisalCycle[]; count: number }>('/kpi/cycles', authToken);
      if (ok && data?.cycles) setCycles(data.cycles);
      else setBanner({ kind: 'err', text: error || 'Failed to load appraisal cycles.' });
    } catch {
      setBanner({ kind: 'err', text: 'Network error loading appraisal cycles.' });
    }
  }, [authToken]);

  const loadFrameworks = useCallback(async () => {
    if (!authToken) return;
    try {
      const { ok, data, error } = await apiFetch<{ frameworks: CompetencyFramework[]; count: number }>('/kpi/frameworks', authToken);
      if (ok && data?.frameworks) setFrameworks(data.frameworks);
      else setBanner({ kind: 'err', text: error || 'Failed to load competency frameworks.' });
    } catch {
      setBanner({ kind: 'err', text: 'Network error loading competency frameworks.' });
    }
  }, [authToken]);

  const loadScales = useCallback(async () => {
    if (!authToken) return;
    try {
      const { ok, data, error } = await apiFetch<{ scales: RatingScale[]; count: number }>('/kpi/rating-scales', authToken);
      if (ok && data?.scales) setScales(data.scales);
      else setBanner({ kind: 'err', text: error || 'Failed to load rating scales.' });
    } catch {
      setBanner({ kind: 'err', text: 'Network error loading rating scales.' });
    }
  }, [authToken]);

  const loadAppraisals = useCallback(async () => {
    if (!authToken) return;
    try {
      const { ok, data, error } = await apiFetch<{ appraisals: Appraisal[]; count: number }>('/kpi/appraisals', authToken);
      if (ok && data?.appraisals) setAppraisals(data.appraisals);
      else setBanner({ kind: 'err', text: error || 'Failed to load appraisals.' });
    } catch {
      setBanner({ kind: 'err', text: 'Network error loading appraisals.' });
    }
  }, [authToken]);

  const loadCompetencies = useCallback(async (frameworkId: string) => {
    if (!authToken || !frameworkId) return;
    try {
      const { ok, data, error } = await apiFetch<{ competencies: Competency[]; count: number }>(
        `/kpi/competencies?frameworkId=${encodeURIComponent(frameworkId)}`, authToken
      );
      if (ok && data?.competencies) setCompetencies(data.competencies);
    } catch {}
  }, [authToken]);

  const loadFeedback = useCallback(async (appraisalId: string) => {
    if (!authToken || !appraisalId) return;
    try {
      const { ok, data, error } = await apiFetch<{ feedbacks: AppraisalFeedback[]; count: number }>(
        `/kpi/appraisal-feedback?appraisalId=${encodeURIComponent(appraisalId)}`, authToken
      );
      if (ok && data?.feedbacks) setFeedback(data.feedbacks);
    } catch {}
  }, [authToken]);

  const loadGoals = useCallback(async (appraisalId: string) => {
    if (!authToken || !appraisalId) return;
    try {
      const { ok, data, error } = await apiFetch<{ goals: AppraisalGoal[]; count: number }>(
        `/kpi/appraisal-goals?appraisalId=${encodeURIComponent(appraisalId)}`, authToken
      );
      if (ok && data?.goals) setGoals(data.goals);
    } catch {}
  }, [authToken]);

  useEffect(() => {
    if (isOps) {
      void (async () => {
        setLoading(true);
        try {
          await Promise.all([loadCycles(), loadFrameworks(), loadScales(), loadAppraisals()]);
        } finally {
          setLoading(false);
        }
      })();
    }
  }, [isOps]);

  if (!isOps) {
    return (
      <div className="max-w-7xl mx-auto px-page-margin py-section">
        <div className="bg-surface-container-lowest border border-outline-variant rounded-lg p-gutter-xl text-center max-w-lg mx-auto">
          <h2 className="text-headline-lg text-on-surface">HR Access Only</h2>
          <p className="text-body-lg text-on-surface-variant mt-2">
            Appraisal Management requires TenantAdmin, Admin or Approver privileges.
          </p>
          <button
            onClick={() => void logout()}
            className="mt-6 inline-flex items-center justify-center gap-2 px-5 py-2.5 rounded-md bg-primary text-on-primary font-label text-label-lg hover:bg-primary-container transition-colors"
          >
            Sign Out
          </button>
        </div>
      </div>
    );
  }

  const cycleName = (id: string) => cycles.find((c) => c.id === id)?.name ?? id;
  const statusBadge = (s: string) => (
    <span className={`px-2 py-1 rounded-md font-mono text-mono-xs ${
      s === 'finalized' || s === 'achieved' ? 'bg-success/10 text-success' :
      s === 'at_risk' ? 'bg-warning/10 text-warning' :
      s === 'off_track' ? 'bg-error/10 text-error' :
      'bg-surface-container-high text-on-surface-variant'
    }`}>
      {s.charAt(0).toUpperCase() + s.slice(1)}
    </span>
  );

  return (
    <div className="max-w-7xl mx-auto px-page-margin py-section">
      <div className="flex flex-col md:flex-row md:items-end justify-between gap-gutter-md mb-gutter-lg">
        <div>
          <span className="font-mono text-mono-sm text-tertiary">HRMS · APPRAISAL &amp; 360-DEGREE FEEDBACK</span>
          <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg text-on-surface">
            Appraisal Center
          </h1>
          <p className="font-body text-body-md text-on-surface-variant">
            Manage appraisal cycles, competency frameworks, rating scales and 360-degree appraisals.
          </p>
        </div>
        <Link
          to="/settings"
          className="inline-flex items-center justify-center gap-2 px-5 py-2.5 rounded-md bg-surface-container-lowest border border-outline-variant text-on-surface font-label text-label-md whitespace-nowrap hover:border-primary hover:text-primary transition-colors"
        >
          <span>Back to Admin Home</span>
        </Link>
      </div>

      {banner && (
        <div
          role="status"
          className={`p-3 rounded-md border font-body text-body-md mb-gutter-md ${
            banner.kind === 'ok'
              ? 'bg-secondary-container text-on-secondary-container border-primary'
              : 'bg-error-container text-on-error-container border-error'
          }`}
        >
          {banner.text}
        </div>
      )}

      {/* Tabs */}
      <div className="flex flex-wrap gap-1 mb-gutter-lg border-b border-outline-variant">
        {[
          { key: 'cycles' as const, label: 'Cycles' },
          { key: 'frameworks' as const, label: 'Competency Frameworks' },
          { key: 'scales' as const, label: 'Rating Scales' },
          { key: 'appraisals' as const, label: 'Appraisals (360°)' },
        ].map((tab) => (
          <button
            key={tab.key}
            type="button"
            onClick={() => setActiveTab(tab.key)}
            className={`px-4 py-2.5 rounded-lg font-label text-label-md transition-colors border-b-2 ${
              activeTab === tab.key
                ? 'border-primary text-primary bg-primary/10'
                : 'border-transparent text-on-surface-variant hover:text-on-surface hover:bg-surface-container-low'
            }`}
          >
            {tab.label}
          </button>
        ))}
      </div>

      {/* Cycles Tab */}
      {activeTab === 'cycles' && (
        <CentralDataGrid<AppraisalCycle>
          title="Appraisal Cycles"
          subtitle={`${cycles.length} cycle${cycles.length === 1 ? '' : 's'}`}
          icon="event"
          columns={[
            { key: 'code', title: 'Code', accessor: (c) => c.code, render: (c) => <span className="font-mono text-mono-sm text-on-surface-variant">{c.code}</span> },
            { key: 'name', title: 'Name', accessor: (c) => c.name },
            { key: 'cycleType', title: 'Type', accessor: (c) => c.cycleType, align: 'center', render: (c) => <span className="px-2 py-1 rounded-md bg-tertiary/10 text-tertiary text-mono-xs uppercase">{c.cycleType}</span> },
            { key: 'status', title: 'Status', accessor: (c) => c.status, align: 'center', render: (c) => statusBadge(c.status) },
            { key: 'startDate', title: 'Start', accessor: (c) => c.startDate, render: (c) => c.startDate || '—' },
            { key: 'endDate', title: 'End', accessor: (c) => c.endDate, render: (c) => c.endDate || '—' },
          ]}
          rows={cycles}
          rowKey={(c) => c.id}
          loading={loading}
          emptyTitle="No appraisal cycles"
          emptyText="Create appraisal cycles to run 360-degree reviews."
          searchPlaceholder="Search code, name…"
        />
      )}

      {/* Frameworks Tab */}
      {activeTab === 'frameworks' && (
        <>
          <CentralDataGrid<CompetencyFramework>
            title="Competency Frameworks"
            subtitle={`${frameworks.length} framework${frameworks.length === 1 ? '' : 's'}`}
            icon="psychology"
            columns={[
              { key: 'code', title: 'Code', accessor: (f) => f.code, render: (f) => <span className="font-mono text-mono-sm text-on-surface-variant">{f.code}</span> },
              { key: 'name', title: 'Name', accessor: (f) => f.name },
              { key: 'version', title: 'Version', accessor: (f) => f.version, align: 'center' },
              { key: 'isDefault', title: 'Default', accessor: (f) => (f.isDefault ? 'yes' : 'no'), align: 'center' },
            ]}
            rows={frameworks}
            rowKey={(f) => f.id}
            loading={loading}
            emptyTitle="No competency frameworks"
            emptyText="Define competency frameworks for 360-degree reviews."
            searchPlaceholder="Search code, name…"
            onView={(f) => {
              setSelectedFramework(f);
              void loadCompetencies(f.id);
            }}
          />
          {selectedFramework && (
            <GridModal
              title={`Competencies · ${selectedFramework.name}`}
              subtitle={selectedFramework.code}
              icon="psychology"
              onClose={() => setSelectedFramework(null)}
              wide
            >
              <CentralDataGrid<Competency>
                title={`Competencies in ${selectedFramework.code}`}
                subtitle={`${competencies.length} competency${competencies.length === 1 ? '' : 's'}`}
                icon="psychology"
                columns={[
                  { key: 'code', title: 'Code', accessor: (c) => c.code, render: (c) => <span className="font-mono text-mono-sm text-on-surface-variant">{c.code}</span> },
                  { key: 'name', title: 'Name', accessor: (c) => c.name },
                  { key: 'category', title: 'Category', accessor: (c) => c.category, align: 'center' },
                  { key: 'level', title: 'Level', accessor: (c) => c.level, align: 'center' },
                  { key: 'weight', title: 'Weight', accessor: (c) => c.weight, align: 'right' },
                ]}
                rows={competencies}
                rowKey={(c) => c.id}
                loading={loading}
                emptyTitle="No competencies"
                emptyText="Add competencies to this framework."
                searchPlaceholder="Search name…"
              />
            </GridModal>
          )}
        </>
      )}

      {/* Rating Scales Tab */}
      {activeTab === 'scales' && (
        <CentralDataGrid<RatingScale>
          title="Rating Scales"
          subtitle={`${scales.length} scale${scales.length === 1 ? '' : 's'}`}
          icon="grade"
          columns={[
            { key: 'code', title: 'Code', accessor: (s) => s.code, render: (s) => <span className="font-mono text-mono-sm text-on-surface-variant">{s.code}</span> },
            { key: 'name', title: 'Name', accessor: (s) => s.name },
            { key: 'minScore', title: 'Min', accessor: (s) => s.minScore, align: 'right' },
            { key: 'maxScore', title: 'Max', accessor: (s) => s.maxScore, align: 'right' },
            { key: 'isDefault', title: 'Default', accessor: (s) => (s.isDefault ? 'yes' : 'no'), align: 'center' },
          ]}
          rows={scales}
          rowKey={(s) => s.id}
          loading={loading}
          emptyTitle="No rating scales"
          emptyText="Define rating scales (1–5 etc.) for appraisals."
          searchPlaceholder="Search code, name…"
        />
      )}

      {/* Appraisals Tab */}
      {activeTab === 'appraisals' && (
        <>
          <CentralDataGrid<Appraisal>
            title="Appraisals (360°)"
            subtitle={`${appraisals.length} appraisal${appraisals.length === 1 ? '' : 's'}`}
            icon="diversity_3"
            columns={[
              { key: 'id', title: 'ID', accessor: (a) => a.id, render: (a) => <span className="font-mono text-mono-sm text-on-surface-variant">{a.id}</span> },
              { key: 'employeeId', title: 'Employee', accessor: (a) => a.employeeId },
              { key: 'cycleId', title: 'Cycle', accessor: (a) => cycleName(a.cycleId), render: (a) => cycleName(a.cycleId) },
              { key: 'selfScore', title: 'Self', accessor: (a) => (a.selfScore ?? '—'), align: 'right' },
              { key: 'managerScore', title: 'Mgr', accessor: (a) => (a.managerScore ?? '—'), align: 'right' },
              { key: 'peerScore', title: 'Peer', accessor: (a) => (a.peerScore ?? '—'), align: 'right' },
              { key: 'finalScore', title: 'Final', accessor: (a) => (a.finalScore ?? '—'), align: 'right' },
              { key: 'status', title: 'Status', accessor: (a) => a.status, align: 'center', render: (a) => statusBadge(a.status) },
            ]}
            rows={appraisals}
            rowKey={(a) => a.id}
            loading={loading}
            emptyTitle="No appraisals"
            emptyText="Create appraisals against a cycle."
            searchPlaceholder="Search employee, cycle…"
            onView={(a) => {
              setSelectedAppraisal(a);
              void loadFeedback(a.id);
              void loadGoals(a.id);
            }}
          />
          {selectedAppraisal && (
            <GridModal
              title={`Appraisal · ${selectedAppraisal.employeeId}`}
              subtitle={`Cycle: ${cycleName(selectedAppraisal.cycleId)}`}
              icon="diversity_3"
              onClose={() => setSelectedAppraisal(null)}
              wide
            >
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-x-gutter-lg gap-y-3 font-body text-body-md mb-gutter-lg">
                {[
                  ['Status', statusBadge(selectedAppraisal.status)],
                  ['Self Score', String(selectedAppraisal.selfScore ?? '—')],
                  ['Manager Score', String(selectedAppraisal.managerScore ?? '—')],
                  ['Peer Score', String(selectedAppraisal.peerScore ?? '—')],
                  ['Final Score', String(selectedAppraisal.finalScore ?? '—')],
                  ['Overall Rating', selectedAppraisal.overallRating ?? '—'],
                ].map(([k, v], i) => (
                  <div key={i} className="flex flex-col gap-0.5 border-b border-outline-variant/50 pb-2">
                    <dt className="font-label text-label-sm text-on-surface-variant uppercase tracking-wide">{k}</dt>
                    <dd className="text-on-surface break-all">{v}</dd>
                  </div>
                ))}
              </div>

              <h3 className="font-headline text-title-md text-on-surface mb-gutter-md">Strengths</h3>
              <p className="font-body text-body-md text-on-surface-variant whitespace-pre-line">{selectedAppraisal.strengths || '—'}</p>

              <h3 className="font-headline text-title-md text-on-surface mt-gutter-md mb-gutter-md">Improvement Areas</h3>
              <p className="font-body text-body-md text-on-surface-variant whitespace-pre-line">{selectedAppraisal.improvementAreas || '—'}</p>

              <h3 className="font-headline text-title-md text-on-surface mt-gutter-md mb-gutter-md">360° Feedback ({feedback.length})</h3>
              {feedback.length === 0 ? (
                <p className="font-body text-body-md text-on-surface-variant">No 360° feedback submitted.</p>
              ) : (
                <CentralDataGrid<AppraisalFeedback>
                  title="Feedback"
                  subtitle={`${feedback.length} entry${feedback.length === 1 ? '' : 's'}`}
                  icon="forum"
                  columns={[
                    { key: 'reviewerId', title: 'Reviewer', accessor: (f) => f.reviewerId },
                    { key: 'reviewerType', title: 'Type', accessor: (f) => f.reviewerType, align: 'center' },
                    { key: 'relationship', title: 'Relationship', accessor: (f) => f.relationship },
                    { key: 'rating', title: 'Rating', accessor: (f) => (f.rating ?? '—'), align: 'right' },
                  ]}
                  rows={feedback}
                  rowKey={(f) => f.id}
                  loading={loading}
                  emptyTitle="No feedback"
                  emptyText="Submit 360° feedback for this appraisal."
                  searchPlaceholder="Search reviewer…"
                />
              )}

              <h3 className="font-headline text-title-md text-on-surface mt-gutter-md mb-gutter-md">Goals ({goals.length})</h3>
              {goals.length === 0 ? (
                <p className="font-body text-body-md text-on-surface-variant">No goals recorded.</p>
              ) : (
                <CentralDataGrid<AppraisalGoal>
                  title="Goals"
                  subtitle={`${goals.length} goal${goals.length === 1 ? '' : 's'}`}
                  icon="flag"
                  columns={[
                    { key: 'title', title: 'Title', accessor: (g) => g.title },
                    { key: 'goalType', title: 'Type', accessor: (g) => g.goalType, align: 'center' },
                    { key: 'progress', title: 'Progress', accessor: (g) => g.progress, align: 'right' },
                    { key: 'status', title: 'Status', accessor: (g) => g.status, align: 'center' },
                  ]}
                  rows={goals}
                  rowKey={(g) => g.id}
                  loading={loading}
                  emptyTitle="No goals"
                  emptyText="No goals for this appraisal."
                  searchPlaceholder="Search title…"
                />
              )}
            </GridModal>
          )}
        </>
      )}
    </div>
  );
}
