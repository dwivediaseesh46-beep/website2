import { useState, useEffect, useCallback, useMemo, type Dispatch, type SetStateAction } from 'react';
import { Link } from 'react-router-dom';
import { CentralDataGrid, type GridColumn } from '../components/CentralDataGrid';
import { createFapiHeaders, useSavior } from '../context/SaviorContext';

const tabCls = 'px-4 py-2 rounded-lg font-label text-label-md transition-colors whitespace-nowrap';
const inputCls = 'w-full rounded-lg border border-outline-variant bg-surface-container-lowest px-gutter-md py-2.5 font-body text-body-md text-on-surface placeholder:text-on-surface-variant focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary';
const labelCls = 'font-label text-label-md text-on-surface';
const TAB_BG = 'text-on-surface-variant hover:text-on-surface bg-transparent';
const TAB_ACTIVE = 'text-primary bg-secondary-container/70';

function fnError(data: any, fallback: string): string {
  if (typeof data?.error === 'string') return data.error;
  return data?.error?.error || data?.error?.message || data?.message || fallback;
}

function fmtDate(iso: string): string {
  if (!iso) return '—';
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return iso;
  return d.toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' });
}

const TAB_KEYS = [
  'content', 'paths', 'questions', 'assessments', 'attempts', 'certificates',
  'ilt', 'venues', 'trainers', 'registrations', 'attendance', 'nominations',
  'competencies', 'skillgaps', 'budgets', 'vendors', 'badges', 'leaderboards',
  'org-tenant', 'org-company', 'org-location', 'org-department', 'org-category',
  'org-band', 'org-designation',
] as const;

type TabKey = typeof TAB_KEYS[number];

const TAB_LABELS: Record<TabKey, { label: string; icon: string; desc?: string }> = {
  content: { label: 'Content Library', icon: 'description', desc: 'SCORM, xAPI, AICC, HTML5, video & PDF assets' },
  paths: { label: 'Learning Paths', icon: 'school', desc: 'Curriculum builder with prerequisites & drip scheduling' },
  questions: { label: 'Question Bank', icon: 'quiz', desc: 'MCQ, multi-select, scenario & essay question banks' },
  assessments: { label: 'Assessments', icon: 'assignment', desc: 'Quizzes & exams with proctoring controls' },
  attempts: { label: 'Assessment Attempts', icon: 'accessibility_new', desc: 'Candidate attempts with anti-cheating logs' },
  certificates: { label: 'Certificates', icon: 'verify', desc: 'QR-coded digital certificates with expiry & revocation' },
  ilt: { label: 'ILT Sessions', icon: 'schedule', desc: 'Classroom & virtual instructor-led training' },
  venues: { label: 'Venues', icon: 'meeting_room', desc: 'Training venues, rooms & capacities' },
  trainers: { label: 'Trainers', icon: 'person', desc: 'Internal & external trainer management' },
  registrations: { label: 'ILT Registrations', icon: 'event', desc: 'Session enrollments & attendance tracking' },
  attendance: { label: 'Attendance Logs', icon: 'check_circle', desc: 'QR/biometric check-in & check-out records' },
  nominations: { label: 'Nominations', icon: 'request_quote', desc: 'External training nominations & approvals' },
  competencies: { label: 'Competencies', icon: 'developer_board', desc: 'Skill mapping by role & category' },
  skillgaps: { label: 'Skill Gaps', icon: 'trending_down', desc: 'Role-vs-current skill gap analysis' },
  budgets: { label: 'Training Budget', icon: 'account_balance_wallet', desc: 'Budget allocation & cost tracking' },
  vendors: { label: 'Vendors', icon: 'store', desc: 'External training agencies & contracts' },
  badges: { label: 'Badges', icon: 'badge', desc: 'Achievement badges & gamification' },
  leaderboards: { label: 'Leaderboards', icon: 'leaderboard', desc: 'Points, ranks & learner leaderboards' },
  'org-tenant': { label: 'Tenant Config', icon: 'admin_panel_settings', desc: 'Tenant-level settings & branding' },
  'org-company': { label: 'Companies', icon: 'business', desc: 'Company / subsidiary registry' },
  'org-location': { label: 'Locations', icon: 'location_city', desc: 'Office, plant & site locations' },
  'org-department': { label: 'Departments', icon: 'groups', desc: 'Department / cost-center hierarchy' },
  'org-category': { label: 'Categories', icon: 'category', desc: 'Training & competency categories' },
  'org-band': { label: 'Employee Bands', icon: 'stairs', desc: 'Enterprise grade / band structure' },
  'org-designation': { label: 'Designations', icon: 'work', desc: 'Job titles & management hierarchy' },
};

type EnterpriseItem = Record<string, string | number | boolean | null>;

export function TrainingEnterprisePage() {
  const { authToken, currentUser } = useSavior();
  const isOps = Boolean(
    currentUser &&
      (currentUser.role === 'tenantadmin' || currentUser.role === 'admin' || currentUser.role === 'approver'),
  );

  const [activeTab, setActiveTab] = useState<TabKey>('content');
  const [items, setItems] = useState<EnterpriseItem[]>([]);
  const [loading, setLoading] = useState(false);
  const [banner, setBanner] = useState<{ kind: 'ok' | 'err'; text: string } | null>(null);
  const [detail, setDetail] = useState<EnterpriseItem | null>(null);
  const [editMode, setEditMode] = useState(false);
  const [saving, setSaving] = useState(false);
  const [createDraft, setCreateDraft] = useState<Record<string, string>>({});
  const [createErrors, setCreateErrors] = useState<Record<string, string>>({});

  const loadTab = useCallback(async () => {
    if (!authToken) return;
    setLoading(true);
    setBanner(null);
    try {
      const headers = createFapiHeaders(authToken);
      let url = '/api/v3/training';
      switch (activeTab) {
        case 'content': url = '/api/v3/training/content'; break;
        case 'paths': url = '/api/v3/training/learning-paths'; break;
        case 'questions': url = '/api/v3/training/question-banks'; break;
        case 'assessments': url = '/api/v3/training/assessments'; break;
        case 'attempts': url = '/api/v3/training/assessment-attempts'; break;
        case 'certificates': url = '/api/v3/training/certificates-enhanced'; break;
        case 'ilt': url = '/api/v3/training/ilt-sessions'; break;
        case 'venues': url = '/api/v3/training/venues'; break;
        case 'trainers': url = '/api/v3/training/trainers'; break;
        case 'registrations': url = '/api/v3/training/ilt-registrations'; break;
        case 'attendance': url = '/api/v3/training/attendance-logs'; break;
        case 'nominations': url = '/api/v3/training/nominations'; break;
        case 'competencies': url = '/api/v3/training/competencies'; break;
        case 'skillgaps': url = '/api/v3/training/skill-gaps'; break;
        case 'budgets': url = '/api/v3/training/budgets'; break;
        case 'vendors': url = '/api/v3/training/vendors'; break;
        case 'badges': url = '/api/v3/training/badges'; break;
        case 'leaderboards': url = '/api/v3/training/leaderboards'; break;
        case 'org-tenant': url = '/api/v3/training/org/tenant-config'; break;
        case 'org-company': url = '/api/v3/training/org/companies'; break;
        case 'org-location': url = '/api/v3/training/org/locations'; break;
        case 'org-department': url = '/api/v3/training/org/departments'; break;
        case 'org-category': url = '/api/v3/training/org/categories'; break;
        case 'org-band': url = '/api/v3/training/org/employee-bands'; break;
        case 'org-designation': url = '/api/v3/training/org/designations'; break;
        default: url = '/api/v3/training/catalog';
      }
      const res = await fetch(url, { headers });
      const data: any = await res.json().catch(() => ({}));
      if (res.ok && Array.isArray(data.items)) {
        setItems(data.items as EnterpriseItem[]);
      } else if (res.ok && Array.isArray(data.programs)) {
        setItems(data.programs as EnterpriseItem[]);
      } else if (res.ok && Array.isArray(data.trainings)) {
        setItems(data.trainings as EnterpriseItem[]);
      } else {
        setBanner({ kind: 'err', text: fnError(data, `Failed to load ${TAB_LABELS[activeTab].label}.`) });
      }
    } catch {
      setBanner({ kind: 'err', text: `Network error loading ${TAB_LABELS[activeTab].label}.` });
    } finally {
      setLoading(false);
    }
  }, [activeTab, authToken]);

  useEffect(() => {
    void loadTab();
  }, [loadTab]);

  const columns = useMemo(() => {
    if (items.length === 0) return [] as GridColumn<EnterpriseItem>[];
    const sample = items[0];
    const keys = Object.keys(sample).filter((k) => k !== 'id' && k !== 'tenantId' && k !== 'deletedAt');
    return keys.map((key) => ({
      key,
      title: key.replace(/([A-Z])/g, ' $1').replace(/^./, (s) => s.toUpperCase()),
      accessor: (r: EnterpriseItem) => String(r[key] ?? '—'),
      render: (r: EnterpriseItem) => {
        const v = r[key];
        if (v === null || v === undefined || v === '') return <span className="text-on-surface-variant">—</span>;
        const boolKeys = ['isActive', 'isPublished', 'isShared', 'isDefault', 'isInternal', 'isApproved', 'blacklisted', 'isHeadOffice', 'isVirtual', 'isSystem', 'isMandatory', 'verified', 'isRevoked'];
        if (boolKeys.includes(key)) {
          const checked = v === true || v === 'true';
          return (
            <span className={`inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-xs font-mono ${
              checked ? 'bg-success/10 text-success border border-success/20' : 'bg-error/10 text-error border border-error/20'
            }`}>
              {checked ? 'Yes' : 'No'}
            </span>
          );
        }
        if (key === 'status') {
          return (
            <span className={`px-2 py-1 rounded-md font-mono text-mono-xs uppercase ${
              v === 'completed' || v === 'approved' || v === 'active'
                ? 'bg-success/10 text-success'
                : v === 'in_progress' || v === 'under_review' || v === 'scheduled' || v === 'registered'
                  ? 'bg-info/10 text-info'
                  : v === 'failed' || v === 'rejected' || v === 'cancelled' || v === 'expired' || v === 'dropped'
                    ? 'bg-error/10 text-error'
                    : 'bg-primary/10 text-primary'
            }`}>
              {String(v).replace(/_/g, ' ')}
            </span>
          );
        }
        if (typeof v === 'string' && v.length > 60) {
          return <span title={String(v)} className="line-clamp-1">{String(v).slice(0, 60)}…</span>;
        }
        return <span className="font-mono text-mono-sm text-on-surface whitespace-nowrap truncate max-w-xs">{String(v)}</span>;
      },
    } as GridColumn<EnterpriseItem>));
  }, [items]);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!authToken) return;
    setSaving(true);
    setBanner(null);
    try {
      const headers = createFapiHeaders(authToken, { 'Content-Type': 'application/json' });
      let url = '/api/v3/training';
      const method = detail ? 'PATCH' : 'POST';
      switch (activeTab) {
        case 'content': url = detail ? `/api/v3/training/content/${detail.id}` : '/api/v3/training/content'; break;
        case 'paths': url = detail ? `/api/v3/training/learning-paths/${detail.id}` : '/api/v3/training/learning-paths'; break;
        case 'questions': url = detail ? `/api/v3/training/question-banks/${detail.id}` : '/api/v3/training/question-banks'; break;
        case 'assessments': url = detail ? `/api/v3/training/assessments/${detail.id}` : '/api/v3/training/assessments'; break;
        case 'certificates': url = detail ? `/api/v3/training/certificates-enhanced/${detail.id}` : '/api/v3/training/certificates-enhanced'; break;
        case 'ilt': url = detail ? `/api/v3/training/ilt-sessions/${detail.id}` : '/api/v3/training/ilt-sessions'; break;
        case 'venues': url = detail ? `/api/v3/training/venues/${detail.id}` : '/api/v3/training/venues'; break;
        case 'trainers': url = detail ? `/api/v3/training/trainers/${detail.id}` : '/api/v3/training/trainers'; break;
        case 'registrations': url = detail ? `/api/v3/training/ilt-registrations/${detail.id}` : '/api/v3/training/ilt-registrations'; break;
        case 'nominations': url = detail ? `/api/v3/training/nominations/${detail.id}` : '/api/v3/training/nominations'; break;
        case 'competencies': url = detail ? `/api/v3/training/competencies/${detail.id}` : '/api/v3/training/competencies'; break;
        case 'skillgaps': url = detail ? `/api/v3/training/skill-gaps/${detail.id}` : '/api/v3/training/skill-gaps'; break;
        case 'budgets': url = detail ? `/api/v3/training/budgets/${detail.id}` : '/api/v3/training/budgets'; break;
        case 'vendors': url = detail ? `/api/v3/training/vendors/${detail.id}` : '/api/v3/training/vendors'; break;
        case 'badges': url = detail ? `/api/v3/training/badges/${detail.id}` : '/api/v3/training/badges'; break;
        case 'leaderboards': url = detail ? `/api/v3/training/leaderboards/${detail.id}` : '/api/v3/training/leaderboards'; break;
        case 'org-tenant': url = '/api/v3/training/org/tenant-config'; break;
        case 'org-company': url = detail ? `/api/v3/training/org/companies/${detail.id}` : '/api/v3/training/org/companies'; break;
        case 'org-location': url = detail ? `/api/v3/training/org/locations/${detail.id}` : '/api/v3/training/org/locations'; break;
        case 'org-department': url = detail ? `/api/v3/training/org/departments/${detail.id}` : '/api/v3/training/org/departments'; break;
        case 'org-category': url = detail ? `/api/v3/training/org/categories/${detail.id}` : '/api/v3/training/org/categories'; break;
        case 'org-band': url = detail ? `/api/v3/training/org/employee-bands/${detail.id}` : '/api/v3/training/org/employee-bands'; break;
        case 'org-designation': url = detail ? `/api/v3/training/org/designations/${detail.id}` : '/api/v3/training/org/designations'; break;
        default: url = '/api/v3/training'; break;
      }
      const body: Record<string, unknown> = {};
      for (const [k, v] of Object.entries(createDraft)) body[k] = v;
      const res = await fetch(url, { method, headers, body: JSON.stringify(body) });
      const data: any = await res.json().catch(() => ({}));
      if (!res.ok || data?.ok === false) {
        setBanner({ kind: 'err', text: fnError(data, `Failed to ${detail ? 'update' : 'create'} record (HTTP ${res.status}).`) });
        return;
      }
      setDetail(null);
      setEditMode(false);
      setCreateDraft({});
      setCreateErrors({});
      setBanner({ kind: 'ok', text: `${detail ? 'Updated' : 'Created'} successfully.` });
      void loadTab();
    } catch {
      setBanner({ kind: 'err', text: 'Network error saving record.' });
    } finally {
      setSaving(false);
    }
  };

  const openCreate = () => {
    setDetail(null);
    setEditMode(false);
    setCreateDraft({});
    setCreateErrors({});
  };

  const openEdit = (item: EnterpriseItem) => {
    setDetail(item);
    setEditMode(true);
    const draft: Record<string, string> = {};
    for (const [k, v] of Object.entries(item)) {
      if (v !== null && v !== undefined) draft[k] = String(v);
    }
    setCreateDraft(draft);
    setCreateErrors({});
  };

  const tabGroup = useMemo(() => {
    if (activeTab.startsWith('org-')) return 'Organization';
    if (['badges', 'leaderboards'].includes(activeTab)) return 'Gamification';
    if (['ilt', 'venues', 'trainers', 'registrations', 'attendance'].includes(activeTab)) return 'ILT & Virtual';
    if (['questions', 'assessments', 'attempts', 'certificates'].includes(activeTab)) return 'Assessments';
    if (['nominations'].includes(activeTab)) return 'Approvals';
    if (['competencies', 'skillgaps'].includes(activeTab)) return 'Skills';
    if (['budgets', 'vendors'].includes(activeTab)) return 'Finance';
    return 'Catalog';
  }, [activeTab]);

  return (
    <section className="bg-surface-container-low min-h-screen">
      <div className="max-w-7xl mx-auto px-page-margin py-section">
        <div className="flex flex-wrap items-center justify-between gap-gutter-md mb-gutter-xl">
          <div>
            <span className="font-label text-label-md text-primary uppercase tracking-wider">
              Enterprise LMS · {tabGroup}
            </span>
            <h1 className="font-headline text-display-lg text-on-surface text-balance max-w-4xl">
              {TAB_LABELS[activeTab].label}
            </h1>
            <p className="font-body text-body-md text-on-surface-variant max-w-prose text-pretty">
              {TAB_LABELS[activeTab].desc}
            </p>
          </div>
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={openCreate}
              disabled={!isOps}
              className={`inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-primary text-on-primary font-label text-label-md whitespace-nowrap hover:bg-primary-container transition-colors ${!isOps ? 'opacity-50 pointer-events-none' : ''}`}
            >
              <span className="material-symbols-outlined text-title-md" aria-hidden="true">add</span>
              {detail ? 'Save Changes' : 'Add New'}
            </button>
            <button
              type="button"
              onClick={() => { setDetail(null); setEditMode(false); setCreateDraft({}); setCreateErrors({}); }}
              disabled={!detail}
              className={`inline-flex items-center justify-center w-10 h-10 rounded-lg border border-outline-variant bg-surface text-on-surface hover:bg-surface-container-low transition-colors ${!detail ? 'opacity-50 pointer-events-none' : ''}`}
            >
              <span className="material-symbols-outlined text-title-md" aria-hidden="true">close</span>
            </button>
          </div>
        </div>

        {banner && (
          <div
            role="status"
            className={`p-3 rounded-md border font-body text-body-md mb-gutter-md flex items-center gap-2 ${
              banner.kind === 'ok'
                ? 'bg-secondary-container text-on-secondary-container border-primary'
                : 'bg-error-container text-on-error-container border-error'
            }`}
          >
            <span className="material-symbols-outlined text-title-md shrink-0" aria-hidden="true">
              {banner.kind === 'ok' ? 'check_circle' : 'error'}
            </span>
            {banner.text}
          </div>
        )}

        <div className="flex flex-wrap gap-1 mb-gutter-lg border-b border-outline-variant pb-3">
          {TAB_KEYS.map((tk) => {
            const active = activeTab === tk;
            return (
              <button
                key={tk}
                type="button"
                onClick={() => setActiveTab(tk)}
                className={`${tabCls} ${active ? TAB_ACTIVE : TAB_BG}`}
              >
                <span className="material-symbols-outlined text-[16px] opacity-70 shrink-0" aria-hidden="true">
                  {TAB_LABELS[tk].icon}
                </span>
                <span className="whitespace-nowrap">{TAB_LABELS[tk].label}</span>
              </button>
            );
          })}
        </div>

        {detail && (
          <div className="bg-surface-container-lowest border border-outline-variant rounded-xl p-gutter-lg shadow-sm mb-gutter-xl">
            <h3 className="font-headline text-title-lg text-on-surface mb-gutter-md">
              {editMode ? 'Edit Record' : 'Record Details'}
              <span className="font-mono text-mono-sm text-on-surface-variant ml-2">#{detail.id}</span>
            </h3>
            <form onSubmit={handleSave} className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-gutter-md">
              {Object.entries(detail).map(([k, v]) => {
                if (['id', 'tenantId', 'createdId', 'createdDate', 'updatedId', 'updatedDate', 'createdAt', 'updatedAt', 'deletedAt'].includes(k)) return null;
                const isEdit = editMode && k !== 'id';
                return (
                  <div key={k} className="flex flex-col gap-1 sm:col-span-2">
                    <label className={labelCls}>{k.replace(/([A-Z])/g, ' $1').replace(/^./, (s) => s.toUpperCase())}</label>
                    {isEdit ? (
                      <input
                        type="text"
                        value={createDraft[k] ?? ''}
                        onChange={(ev) => setCreateDraft({ ...createDraft, [k]: ev.target.value })}
                        aria-invalid={createErrors[k] ? true : undefined}
                        className={inputCls}
                      />
                    ) : (
                      <span className={createErrors[k] ? 'text-error' : 'font-mono text-mono-sm text-on-surface whitespace-pre-wrap'}>{v == null ? '—' : String(v)}</span>
                    )}
                    {createErrors[k] && <p role="alert" className="font-body text-body-sm text-error">{createErrors[k]}</p>}
                  </div>
                );
              })}
              <div className="sm:col-span-2 lg:col-span-3 flex flex-col gap-2">
                <button
                  type="submit"
                  disabled={!isOps || saving}
                  className={`inline-flex items-center gap-1.5 px-5 py-2.5 rounded-lg font-label text-label-md whitespace-nowrap transition-colors ${
                    saving || !isOps
                      ? 'bg-surface-container-low text-on-surface-variant opacity-50 pointer-events-none'
                      : 'bg-primary text-on-primary hover:bg-primary-container'
                  }`}
                >
                  <span className="material-symbols-outlined text-title-md" aria-hidden="true">{saving ? 'hourglass_empty' : 'save'}</span>
                  {saving ? 'Saving…' : editMode ? 'Update Record' : 'Close Details'}
                </button>
                {editMode && (
                  <button
                    type="button"
                    onClick={() => { setEditMode(false); setCreateDraft({}); setCreateErrors({}); }}
                    className="inline-flex items-center gap-1.5 px-5 py-2.5 rounded-lg font-label text-label-md border border-outline-variant text-on-surface hover:bg-surface-container-low transition-colors whitespace-nowrap"
                  >
                    <span className="material-symbols-outlined text-title-md" aria-hidden="true">cancel</span>
                    Cancel
                  </button>
                )}
              </div>
            </form>
          </div>
        )}

        {!detail && (
          <div className="bg-surface-container-lowest border border-outline-variant rounded-xl p-gutter-lg shadow-sm mb-gutter-xl">
            <div className="overflow-x-auto">
              <CentralDataGrid<EnterpriseItem>
                title={TAB_LABELS[activeTab].label}
                columns={columns}
                rows={items}
                rowKey={(r) => String(r.id ?? '')}
                onView={(r) => setDetail(r)}
                loading={loading}
                emptyTitle={loading ? 'Loading records…' : 'No records found'}
                emptyText="Add your first record using the button above."
              />
            </div>
            {!loading && items.length > 0 && (
              <p className="mt-gutter-sm font-mono text-mono-xs text-on-surface-variant">
                {items.length} record{items.length === 1 ? '' : 's'} · Tab: {TAB_LABELS[activeTab].label}
              </p>
            )}
          </div>
        )}
      </div>
    </section>
  );
}