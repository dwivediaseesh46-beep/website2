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
  ok: boolean; status: number; data: T | null; error: string | null;
}> {
  const res = await fetch(`${API_BASE}${path}`, {
    ...opts,
    headers: fapiHeaders(token, opts.headers as Record<string, string>),
  });
  let envelope: FapiEnvelope<T> = {
    ok: res.ok, data: null, error: null,
    meta: { apiVersion: '', interactionId: '', service: '', timestamp: '' },
  };
  try { envelope = (await res.json()) as FapiEnvelope<T>; } catch {}
  return { ok: envelope.ok, status: res.status, data: envelope.data,
    error: envelope.error ? envelope.error.error : null };
}

interface Survey {
  id: string; code: string; title: string; description: string;
  surveyType: string; status: string; isAnonymous: boolean;
  allowMultipleResponses: boolean; tenantId: string; createdDate: string;
  updatedDate: string; createdAt: string; updatedAt: string;
}

interface Poll {
  id: string; code: string; title: string; description: string;
  pollType: string; status: string; tenantId: string; createdDate: string;
}

interface Reward {
  id: string; code: string; title: string; category: string;
  costPoints: number; stockQuantity: number; isActive: boolean; tenantId: string;
}

interface Recognition {
  id: string; code: string; title: string; recognitionType: string;
  fromUserName: string; toUserName: string; pointsAwarded: number; createdDate: string;
}

interface Ticket {
  id: string; ticketNumber: string; title: string; category: string;
  priority: string; status: string; requesterName: string; assigneeName: string;
  createdDate: string; updatedAt: string;
}

const SURVEY_TYPES = [
  { value: 'engagement', label: 'Engagement' },
  { value: 'pulse', label: 'Pulse' },
  { value: 'exit', label: 'Exit' },
  { value: 'training', label: 'Training' },
  { value: 'culture', label: 'Culture' },
  { value: 'custom', label: 'Custom' },
];

const SURVEY_STATUSES = ['draft', 'active', 'closed', 'archived'];
const RESPONSE_STATUSES = ['started', 'completed', 'submitted'];
const POLL_TYPES = ['single', 'multiple'];
const POLL_STATUSES = ['draft', 'active', 'closed', 'archived'];
const REWARD_CATEGORIES = ['merchandise', 'gift_card', 'experience', 'charity', 'custom'];
const RECOGNITION_TYPES = ['kudos', 'spot_award', 'service_anniversary', 'peer_nomination', 'manager_appreciation'];
const TICKET_CATEGORIES = ['payroll', 'benefits', 'it', 'hr_policy', 'workplace', 'harassment', 'facilities', 'other'];
const TICKET_PRIORITIES = ['low', 'medium', 'high', 'urgent'];
const TICKET_STATUSES = ['open', 'in_progress', 'pending_customer', 'resolved', 'closed', 'rejected', 'escalated'];

export function EngagementPage() {
  const { authToken, currentUser } = useSavior();
  const isOps =
    currentUser?.role === 'tenantadmin' ||
    currentUser?.role === 'admin' ||
    currentUser?.role === 'approver';

  const [activeTab, setActiveTab] = useState<
    'surveys' | 'polls' | 'rewards' | 'recognitions' | 'points' | 'tickets' | 'sla'
  >('surveys');
  const [loading, setLoading] = useState(true);
  const [banner, setBanner] = useState<{ kind: 'ok' | 'err'; text: string } | null>(null);

  // ---- Surveys state ----
  const [surveys, setSurveys] = useState<Survey[]>([]);
  const [surveyDraft, setSurveyDraft] = useState({
    code: '', title: '', description: '', surveyType: 'engagement',
    isAnonymous: false, allowMultipleResponses: false,
  });
  const [addSurveyOpen, setAddSurveyOpen] = useState(false);
  const [addSurveySaving, setAddSurveySaving] = useState(false);
  const [editSurveyId, setEditSurveyId] = useState<string | null>(null);
  const [editSurvey, setEditSurvey] = useState<Survey | null>(null);

  // ---- Polls state ----
  const [polls, setPolls] = useState<Poll[]>([]);
  const [pollDraft, setPollDraft] = useState({
    code: '', title: '', description: '', pollType: 'single',
    allowAnonymous: false, allowVoteChange: false, maxVotesPerUser: 1,
  });
  const [addPollOpen, setAddPollOpen] = useState(false);
  const [addPollSaving, setAddPollSaving] = useState(false);

  // ---- Rewards state ----
  const [rewards, setRewards] = useState<Reward[]>([]);
  const [rewardDraft, setRewardDraft] = useState({
    code: '', title: '', description: '', category: 'merchandise',
    costPoints: 0, stockQuantity: 0, isActive: true,
  });
  const [addRewardOpen, setAddRewardOpen] = useState(false);
  const [addRewardSaving, setAddRewardSaving] = useState(false);

  // ---- Recognitions state ----
  const [recognitions, setRecognitions] = useState<Recognition[]>([]);
  const [recognitionDraft, setRecognitionDraft] = useState({
    code: '', title: '', message: '', recognitionType: 'kudos',
    toUserId: '', toUserName: '', pointsAwarded: 0,
  });
  const [addRecognitionOpen, setAddRecognitionOpen] = useState(false);
  const [addRecognitionSaving, setAddRecognitionSaving] = useState(false);

  // ---- Points state ----
  const [pointsUserId, setPointsUserId] = useState('');
  const [points, setPoints] = useState<{ totalPoints: number; availablePoints: number; lifetimeEarned: number } | null>(null);
  const [pointsTxDraft, setPointsTxDraft] = useState({
    userId: '', type: 'earn', amount: 0, referenceType: '', referenceId: '', description: '', balanceAfter: 0,
  });
  const [pointsTxList, setPointsTxList] = useState<any[]>([]);
  const [awardPointsOpen, setAwardPointsOpen] = useState(false);

  // ---- Tickets state ----
  const [tickets, setTickets] = useState<Ticket[]>([]);
  const [ticketDraft, setTicketDraft] = useState({
    ticketNumber: '', title: '', description: '', category: 'other',
    priority: 'medium', requesterName: '', requesterEmail: '',
    assigneeName: '', department: '', location: '',
  });
  const [addTicketOpen, setAddTicketOpen] = useState(false);
  const [addTicketSaving, setAddTicketSaving] = useState(false);

  // ---------- Loaders ----------
  const loadSurveys = useCallback(async () => {
    if (!authToken) return;
    const { ok, data, error } = await apiFetch<{ surveys: Survey[]; count: number }>(
      '/engagement/surveys?includeInactive=false', authToken
    );
    if (ok && data?.surveys) setSurveys(data.surveys);
    else setBanner({ kind: 'err', text: error || 'Failed to load surveys.' });
  }, [authToken]);

  const loadPolls = useCallback(async () => {
    if (!authToken) return;
    const { ok, data, error } = await apiFetch<{ polls: Poll[]; count: number }>(
      '/engagement/polls?includeInactive=false', authToken
    );
    if (ok && data?.polls) setPolls(data.polls);
    else setBanner({ kind: 'err', text: error || 'Failed to load polls.' });
  }, [authToken]);

  const loadRewards = useCallback(async () => {
    if (!authToken) return;
    const { ok, data, error } = await apiFetch<{ rewards: Reward[]; count: number }>(
      '/engagement/rewards?includeInactive=false', authToken
    );
    if (ok && data?.rewards) setRewards(data.rewards);
    else setBanner({ kind: 'err', text: error || 'Failed to load rewards.' });
  }, [authToken]);

  const loadRecognitions = useCallback(async () => {
    if (!authToken) return;
    const { ok, data, error } = await apiFetch<{ recognitions: Recognition[]; count: number }>(
      '/engagement/recognitions', authToken
    );
    if (ok && data?.recognitions) setRecognitions(data.recognitions);
    else setBanner({ kind: 'err', text: error || 'Failed to load recognitions.' });
  }, [authToken]);

  const loadPoints = useCallback(async (userId: string) => {
    if (!authToken || !userId) return;
    const { ok, data } = await apiFetch<{ points: any }>(
      `/engagement/users/${encodeURIComponent(userId)}/points`, authToken
    );
    if (ok && data?.points) setPoints(data.points);
    const { ok: ok2, data: data2 } = await apiFetch<{ transactions: any[]; count: number }>(
      `/engagement/users/${encodeURIComponent(userId)}/points/transactions`, authToken
    );
    if (ok2 && data2?.transactions) setPointsTxList(data2.transactions);
  }, [authToken]);

  const loadTickets = useCallback(async () => {
    if (!authToken) return;
    const { ok, data, error } = await apiFetch<{ tickets: Ticket[]; count: number }>(
      '/engagement/tickets', authToken
    );
    if (ok && data?.tickets) setTickets(data.tickets);
    else setBanner({ kind: 'err', text: error || 'Failed to load tickets.' });
  }, [authToken]);

  useEffect(() => {
    if (!isOps) return;
    setLoading(true);
    void (async () => {
      await Promise.all([loadSurveys(), loadPolls(), loadRewards(), loadRecognitions(), loadTickets()]);
      setLoading(false);
    })();
  }, [isOps, authToken, loadSurveys, loadPolls, loadRewards, loadRecognitions, loadTickets]);

  // ---------- Handlers ----------
  const showBanner = (kind: 'ok' | 'err', text: string) => {
    setBanner({ kind, text });
    setTimeout(() => setBanner(null), 4000);
  };

  const handleCreateSurvey = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!authToken) return;
    setAddSurveySaving(true); setBanner(null);
    try {
      const res = await fetch(`${API_BASE}/engagement/surveys`, {
        method: 'POST',
        headers: fapiHeaders(authToken, { 'Content-Type': 'application/json' }),
        body: JSON.stringify({
          code: surveyDraft.code.trim().toLowerCase(),
          title: surveyDraft.title.trim(),
          description: surveyDraft.description.trim(),
          surveyType: surveyDraft.surveyType,
          isAnonymous: surveyDraft.isAnonymous,
          allowMultipleResponses: surveyDraft.allowMultipleResponses,
        }),
      });
      const data: any = await res.json().catch(() => ({}));
      if (res.ok && data?.ok) {
        setAddSurveyOpen(false); setAddSurveySaving(false);
        showBanner('ok', 'Survey created successfully.');
        void loadSurveys();
      } else {
        setBanner({ kind: 'err', text: data?.error?.error || `Failed (HTTP ${res.status}).` });
        setAddSurveySaving(false);
      }
    } catch { setBanner({ kind: 'err', text: 'Network error creating survey.' }); setAddSurveySaving(false); }
  };

  const handleUpdateSurvey = async (id: string) => {
    if (!authToken || !editSurvey) return;
    setBanner(null);
    try {
      const res = await fetch(`${API_BASE}/engagement/surveys/${encodeURIComponent(id)}`, {
        method: 'PATCH',
        headers: fapiHeaders(authToken, { 'Content-Type': 'application/json' }),
        body: JSON.stringify({
          code: editSurvey.code, title: editSurvey.title, description: editSurvey.description,
          surveyType: editSurvey.surveyType, status: editSurvey.status,
          isAnonymous: editSurvey.isAnonymous, allowMultipleResponses: editSurvey.allowMultipleResponses,
        }),
      });
      const data: any = await res.json().catch(() => ({}));
      if (res.ok && data?.ok) {
        setEditSurveyId(null); setEditSurvey(null);
        showBanner('ok', 'Survey updated.');
        void loadSurveys();
      } else {
        setBanner({ kind: 'err', text: data?.error?.error || `Failed (HTTP ${res.status}).` });
      }
    } catch { setBanner({ kind: 'err', text: 'Network error updating survey.' }); }
  };

  const handleDeleteSurvey = async (id: string) => {
    if (!authToken) return;
    if (!window.confirm('Soft-delete this survey?')) return;
    try {
      const res = await fetch(`${API_BASE}/engagement/surveys/${encodeURIComponent(id)}`, {
        method: 'DELETE', headers: fapiHeaders(authToken),
      });
      const data: any = await res.json().catch(() => ({}));
      if (res.ok && data?.ok) { showBanner('ok', 'Survey deleted.'); void loadSurveys(); }
      else setBanner({ kind: 'err', text: data?.error?.error || `Failed (HTTP ${res.status}).` });
    } catch { setBanner({ kind: 'err', text: 'Network error deleting survey.' }); }
  };

  const handleCreatePoll = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!authToken) return;
    setAddPollSaving(true); setBanner(null);
    try {
      const res = await fetch(`${API_BASE}/engagement/polls`, {
        method: 'POST',
        headers: fapiHeaders(authToken, { 'Content-Type': 'application/json' }),
        body: JSON.stringify({
          code: pollDraft.code.trim().toLowerCase(),
          title: pollDraft.title.trim(),
          description: pollDraft.description.trim(),
          pollType: pollDraft.pollType,
          allowAnonymous: pollDraft.allowAnonymous,
          allowVoteChange: pollDraft.allowVoteChange,
          maxVotesPerUser: pollDraft.maxVotesPerUser,
        }),
      });
      const data: any = await res.json().catch(() => ({}));
      if (res.ok && data?.ok) {
        setAddPollOpen(false); setAddPollSaving(false);
        showBanner('ok', 'Poll created successfully.');
        void loadPolls();
      } else {
        setBanner({ kind: 'err', text: data?.error?.error || `Failed (HTTP ${res.status}).` });
        setAddPollSaving(false);
      }
    } catch { setBanner({ kind: 'err', text: 'Network error creating poll.' }); setAddPollSaving(false); }
  };

  const handleCreateReward = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!authToken) return;
    setAddRewardSaving(true); setBanner(null);
    try {
      const res = await fetch(`${API_BASE}/engagement/rewards`, {
        method: 'POST',
        headers: fapiHeaders(authToken, { 'Content-Type': 'application/json' }),
        body: JSON.stringify({
          code: rewardDraft.code.trim().toLowerCase(),
          title: rewardDraft.title.trim(),
          description: rewardDraft.description.trim(),
          category: rewardDraft.category,
          costPoints: rewardDraft.costPoints,
          stockQuantity: rewardDraft.stockQuantity,
          isActive: rewardDraft.isActive,
        }),
      });
      const data: any = await res.json().catch(() => ({}));
      if (res.ok && data?.ok) {
        setAddRewardOpen(false); setAddRewardSaving(false);
        showBanner('ok', 'Reward created successfully.');
        void loadRewards();
      } else {
        setBanner({ kind: 'err', text: data?.error?.error || `Failed (HTTP ${res.status}).` });
        setAddRewardSaving(false);
      }
    } catch { setBanner({ kind: 'err', text: 'Network error creating reward.' }); setAddRewardSaving(false); }
  };

  const handleCreateRecognition = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!authToken) return;
    setAddRecognitionSaving(true); setBanner(null);
    try {
      const res = await fetch(`${API_BASE}/engagement/recognitions`, {
        method: 'POST',
        headers: fapiHeaders(authToken, { 'Content-Type': 'application/json' }),
        body: JSON.stringify({
          code: recognitionDraft.code.trim().toLowerCase(),
          title: recognitionDraft.title.trim(),
          message: recognitionDraft.message.trim(),
          recognitionType: recognitionDraft.recognitionType,
          toUserId: recognitionDraft.toUserId.trim(),
          toUserName: recognitionDraft.toUserName.trim(),
          pointsAwarded: recognitionDraft.pointsAwarded,
        }),
      });
      const data: any = await res.json().catch(() => ({}));
      if (res.ok && data?.ok) {
        setAddRecognitionOpen(false); setAddRecognitionSaving(false);
        showBanner('ok', 'Recognition published.');
        void loadRecognitions();
      } else {
        setBanner({ kind: 'err', text: data?.error?.error || `Failed (HTTP ${res.status}).` });
        setAddRecognitionSaving(false);
      }
    } catch { setBanner({ kind: 'err', text: 'Network error creating recognition.' }); setAddRecognitionSaving(false); }
  };

  const handleAwardPoints = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!authToken) return;
    setBanner(null);
    try {
      const res = await fetch(`${API_BASE}/engagement/users/${encodeURIComponent(pointsTxDraft.userId)}/points`, {
        method: 'POST',
        headers: fapiHeaders(authToken, { 'Content-Type': 'application/json' }),
        body: JSON.stringify({
          type: pointsTxDraft.type, amount: pointsTxDraft.amount,
          referenceType: pointsTxDraft.referenceType, referenceId: pointsTxDraft.referenceId,
          description: pointsTxDraft.description, balanceAfter: pointsTxDraft.balanceAfter,
        }),
      });
      const data: any = await res.json().catch(() => ({}));
      if (res.ok && data?.ok) {
        setAwardPointsOpen(false);
        showBanner('ok', 'Points awarded.');
        void loadPoints(pointsTxDraft.userId);
      } else {
        setBanner({ kind: 'err', text: data?.error?.error || `Failed (HTTP ${res.status}).` });
      }
    } catch { setBanner({ kind: 'err', text: 'Network error awarding points.' }); }
  };

  const handleCreateTicket = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!authToken) return;
    setAddTicketSaving(true); setBanner(null);
    try {
      const res = await fetch(`${API_BASE}/engagement/tickets`, {
        method: 'POST',
        headers: fapiHeaders(authToken, { 'Content-Type': 'application/json' }),
        body: JSON.stringify({
          ticketNumber: ticketDraft.ticketNumber.trim(),
          title: ticketDraft.title.trim(),
          description: ticketDraft.description.trim(),
          category: ticketDraft.category,
          priority: ticketDraft.priority,
          requesterName: ticketDraft.requesterName.trim(),
          requesterEmail: ticketDraft.requesterEmail.trim(),
          assigneeName: ticketDraft.assigneeName.trim(),
          department: ticketDraft.department.trim(),
          location: ticketDraft.location.trim(),
        }),
      });
      const data: any = await res.json().catch(() => ({}));
      if (res.ok && data?.ok) {
        setAddTicketOpen(false); setAddTicketSaving(false);
        showBanner('ok', 'Ticket created successfully.');
        void loadTickets();
      } else {
        setBanner({ kind: 'err', text: data?.error?.error || `Failed (HTTP ${res.status}).` });
        setAddTicketSaving(false);
      }
    } catch { setBanner({ kind: 'err', text: 'Network error creating ticket.' }); setAddTicketSaving(false); }
  };

  const statusBadge = (status: string) => {
    const map: Record<string, string> = {
      draft: 'text-on-surface-variant', active: 'text-success', closed: 'text-warning',
      archived: 'text-on-surface-variant', pending: 'text-warning', resolved: 'text-success',
      open: 'text-primary', in_progress: 'text-info', rejected: 'text-error',
      escalated: 'text-tertiary', published: 'text-primary',
    };
    return map[status] ?? 'text-on-surface-variant';
  };

  if (!isOps) {
    return (
      <div className="max-w-7xl mx-auto px-page-margin py-section">
        <div className="bg-surface-container-lowest border border-outline-variant rounded-lg p-gutter-xl text-center max-w-lg mx-auto">
          <span className="material-symbols-outlined text-on-surface-variant text-headline-md" aria-hidden="true">lock</span>
          <h2 className="font-headline text-title-md text-on-surface mt-gutter-md">Engagement Hub Access</h2>
          <p className="font-body text-body-md text-on-surface-variant mt-2">
            Surveys, polls, rewards & recognition, and grievance ticketing require TenantAdmin, Admin or Approver privileges.
          </p>
        </div>
      </div>
    );
  }

  return (
    <div className="max-w-7xl mx-auto px-page-margin py-section">
      {banner && (
        <div role="status" className={`p-3 rounded-md border font-body text-body-md mb-gutter-md flex items-center gap-2 ${
          banner.kind === 'ok' ? 'bg-secondary-container text-on-secondary-container border-primary' : 'bg-error-container text-on-error-container border-error'
        }`}>
          <span className="material-symbols-outlined text-title-md shrink-0" aria-hidden="true">
            {banner.kind === 'ok' ? 'check_circle' : 'error'}
          </span>
          {banner.text}
        </div>
      )}

      <div className="flex flex-col md:flex-row md:items-end justify-between gap-gutter-md mb-gutter-lg">
        <div className="min-w-0">
          <span className="font-mono text-mono-sm text-tertiary">HRMS · ENGAGEMENT HUB</span>
          <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg text-on-surface">Engagement Hub</h1>
          <p className="font-body text-body-md text-on-surface-variant">
            Surveys, polls, rewards & recognition, and grievance/helpdesk ticketing — enterprise grade.
          </p>
        </div>
        <Link to="/settings" className="inline-flex items-center justify-center gap-2 px-5 py-2.5 rounded-md bg-surface-container-lowest border border-outline-variant text-on-surface font-label text-label-md whitespace-nowrap hover:border-primary hover:text-primary transition-colors">
          Back to Admin Home
        </Link>
      </div>

      {/* Tabs */}
      <div className="flex flex-wrap gap-1 mb-gutter-lg border-b border-outline-variant">
        {[
          { key: 'surveys' as const, label: 'Surveys' },
          { key: 'polls' as const, label: 'Polls' },
          { key: 'rewards' as const, label: 'Rewards & R&R' },
          { key: 'recognitions' as const, label: 'Recognitions' },
          { key: 'points' as const, label: 'Points' },
          { key: 'tickets' as const, label: 'Tickets' },
        ].map((tab) => (
          <button
            key={tab.key}
            type="button"
            onClick={() => setActiveTab(tab.key)}
            className={`px-4 py-2.5 rounded-lg font-label text-label-md transition-colors border-b-2 ${
              activeTab === tab.key ? 'border-primary text-primary bg-primary/10' : 'border-transparent text-on-surface-variant hover:text-on-surface hover:bg-surface-container-low'
            }`}
          >
            {tab.label}
          </button>
        ))}
      </div>

      {/* ==================== SURVEYS ==================== */}
      {activeTab === 'surveys' && (
        <>
          <CentralDataGrid<Survey>
            title="Surveys" subtitle={`${surveys.length} survey${surveys.length === 1 ? '' : 's'} defined`}
            icon="poll" columns={[
              { key: 'code', title: 'Code', accessor: (s) => s.code },
              { key: 'title', title: 'Title', accessor: (s) => s.title },
              { key: 'surveyType', title: 'Type', accessor: (s) => s.surveyType },
              { key: 'status', title: 'Status', accessor: (s) => s.status, align: 'center',
                render: (s) => <span className={`inline-flex items-center justify-center w-8 h-8 rounded-full bg-primary/10 text-primary ${statusBadge(s.status)}`}>
                  <span className="material-symbols-outlined text-title-md" aria-hidden="true">
                    {s.status === 'active' ? 'check_circle' : s.status === 'draft' ? 'draft' : 'archive'}
                  </span>
                </span> },
              { key: 'isAnonymous', title: 'Anonymous', accessor: (s) => s.isAnonymous ? 'yes' : 'no', align: 'center' },
            ]}
            rows={surveys} rowKey={(s) => s.id} loading={loading}
            onAdd={() => { setSurveyDraft({ code: '', title: '', description: '', surveyType: 'engagement', isAnonymous: false, allowMultipleResponses: false }); setAddSurveyOpen(true); }}
            addLabel="Create Survey"
            onEdit={(s) => { setEditSurveyId(s.id); setEditSurvey({ ...s }); } }
            onDelete={(s) => handleDeleteSurvey(s.id)}
            emptyTitle="No surveys defined" emptyText="Create your first survey to begin gathering employee feedback."
            searchPlaceholder="Search code, title, type…"
          />

          {editSurveyId && editSurvey && (
            <GridModal title="Edit Survey" icon="edit" onClose={() => { setEditSurveyId(null); setEditSurvey(null); }} wide>
              <form onSubmit={(e) => { e.preventDefault(); void handleUpdateSurvey(editSurveyId!); }} noValidate>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-gutter-lg">
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Code <span className="text-error">*</span></label>
                    <input type="text" maxLength={60} value={editSurvey.code}
                      onChange={(e) => setEditSurvey({ ...editSurvey, code: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 font-mono text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Title <span className="text-error">*</span></label>
                    <input type="text" maxLength={200} value={editSurvey.title}
                      onChange={(e) => setEditSurvey({ ...editSurvey, title: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="block font-label text-label-sm text-on-surface">Description</label>
                    <input type="text" maxLength={1000} value={editSurvey.description}
                      onChange={(e) => setEditSurvey({ ...editSurvey, description: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Survey Type</label>
                    <select value={editSurvey.surveyType}
                      onChange={(e) => setEditSurvey({ ...editSurvey, surveyType: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none">
                      {SURVEY_TYPES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
                    </select>
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Status</label>
                    <select value={editSurvey.status}
                      onChange={(e) => setEditSurvey({ ...editSurvey, status: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none">
                      {SURVEY_STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
                    </select>
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="flex items-center gap-2 cursor-pointer">
                      <input type="checkbox" checked={editSurvey.isAnonymous}
                        onChange={(e) => setEditSurvey({ ...editSurvey, isAnonymous: e.target.checked })}
                        className="rounded border-outline-variant text-primary focus:ring-primary" />
                      <span className="font-label text-label-md text-on-surface">Anonymous responses</span>
                    </label>
                  </div>
                </div>
                <div className="flex items-center justify-end gap-2 pt-gutter-md">
                  <button type="button" onClick={() => { setEditSurveyId(null); setEditSurvey(null); }}
                    className="px-4 py-2.5 rounded-md border border-outline-variant font-label text-label-md text-on-surface hover:border-primary hover:text-primary transition-colors">
                    Cancel
                  </button>
                  <button type="submit" className="px-5 py-2.5 rounded-md bg-primary text-on-primary font-label text-label-md whitespace-nowrap hover:bg-primary-container transition-colors">
                    Save Changes
                  </button>
                </div>
              </form>
            </GridModal>
          )}

          {addSurveyOpen && (
            <GridModal title="Create Survey" icon="add" onClose={() => setAddSurveyOpen(false)} wide>
              <form onSubmit={handleCreateSurvey} noValidate>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-gutter-lg">
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Code <span className="text-error">*</span></label>
                    <input type="text" maxLength={60} value={surveyDraft.code}
                      onChange={(e) => setSurveyDraft({ ...surveyDraft, code: e.target.value })}
                      placeholder="e.g., engagement_q3_2026"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 font-mono text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Title <span className="text-error">*</span></label>
                    <input type="text" maxLength={200} value={surveyDraft.title}
                      onChange={(e) => setSurveyDraft({ ...surveyDraft, title: e.target.value })}
                      placeholder="e.g., Q3 Employee Engagement Survey"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="block font-label text-label-sm text-on-surface">Description</label>
                    <input type="text" maxLength={1000} value={surveyDraft.description}
                      onChange={(e) => setSurveyDraft({ ...surveyDraft, description: e.target.value })}
                      placeholder="Optional description of this survey"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Survey Type</label>
                    <select value={surveyDraft.surveyType}
                      onChange={(e) => setSurveyDraft({ ...surveyDraft, surveyType: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none">
                      {SURVEY_TYPES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
                    </select>
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="flex items-center gap-2 cursor-pointer">
                      <input type="checkbox" checked={surveyDraft.isAnonymous}
                        onChange={(e) => setSurveyDraft({ ...surveyDraft, isAnonymous: e.target.checked })}
                        className="rounded border-outline-variant text-primary focus:ring-primary" />
                      <span className="font-label text-label-md text-on-surface">Anonymous responses</span>
                    </label>
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="flex items-center gap-2 cursor-pointer">
                      <input type="checkbox" checked={surveyDraft.allowMultipleResponses}
                        onChange={(e) => setSurveyDraft({ ...surveyDraft, allowMultipleResponses: e.target.checked })}
                        className="rounded border-outline-variant text-primary focus:ring-primary" />
                      <span className="font-label text-label-md text-on-surface">Allow multiple responses</span>
                    </label>
                  </div>
                </div>
                <div className="flex items-center justify-end gap-2 pt-gutter-md">
                  <button type="button" onClick={() => setAddSurveyOpen(false)}
                    className="px-4 py-2.5 rounded-md border border-outline-variant font-label text-label-md text-on-surface hover:border-primary hover:text-primary transition-colors">
                    Cancel
                  </button>
                  <button type="submit" disabled={addSurveySaving}
                    className="px-5 py-2.5 rounded-md bg-primary text-on-primary font-label text-label-md whitespace-nowrap hover:bg-primary-container transition-colors disabled:opacity-50">
                    {addSurveySaving ? 'Creating…' : 'Create Survey'}
                  </button>
                </div>
              </form>
            </GridModal>
          )}
        </>
      )}

      {/* ==================== POLLS ==================== */}
      {activeTab === 'polls' && (
        <>
          <CentralDataGrid<Poll>
            title="Polls" subtitle={`${polls.length} poll${polls.length === 1 ? '' : 's'} defined`}
            icon="vote" columns={[
              { key: 'code', title: 'Code', accessor: (p) => p.code },
              { key: 'title', title: 'Title', accessor: (p) => p.title },
              { key: 'pollType', title: 'Type', accessor: (p) => p.pollType },
              { key: 'status', title: 'Status', accessor: (p) => p.status, align: 'center',
                render: (p) => <span className={`inline-flex items-center justify-center w-8 h-8 rounded-full bg-primary/10 text-primary ${statusBadge(p.status)}`}>
                  <span className="material-symbols-outlined text-title-md" aria-hidden="true">
                    {p.status === 'active' ? 'check_circle' : p.status === 'draft' ? 'draft' : 'archive'}
                  </span>
                </span> },
            ]}
            rows={polls} rowKey={(p) => p.id} loading={loading}
            onAdd={() => { setPollDraft({ code: '', title: '', description: '', pollType: 'single', allowAnonymous: false, allowVoteChange: false, maxVotesPerUser: 1 }); setAddPollOpen(true); }}
            addLabel="Create Poll"
            emptyTitle="No polls defined" emptyText="Create your first poll to gather quick employee sentiment."
            searchPlaceholder="Search code, title, type…"
          />

          {addPollOpen && (
            <GridModal title="Create Poll" icon="add" onClose={() => setAddPollOpen(false)} wide>
              <form onSubmit={handleCreatePoll} noValidate>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-gutter-lg">
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Code <span className="text-error">*</span></label>
                    <input type="text" maxLength={60} value={pollDraft.code}
                      onChange={(e) => setPollDraft({ ...pollDraft, code: e.target.value })}
                      placeholder="e.g., cafe_menu_vote"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 font-mono text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Title <span className="text-error">*</span></label>
                    <input type="text" maxLength={200} value={pollDraft.title}
                      onChange={(e) => setPollDraft({ ...pollDraft, title: e.target.value })}
                      placeholder="e.g., Weekly Cafe Menu Vote"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="block font-label text-label-sm text-on-surface">Description</label>
                    <input type="text" maxLength={500} value={pollDraft.description}
                      onChange={(e) => setPollDraft({ ...pollDraft, description: e.target.value })}
                      placeholder="Optional description"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Poll Type</label>
                    <select value={pollDraft.pollType}
                      onChange={(e) => setPollDraft({ ...pollDraft, pollType: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none">
                      {POLL_TYPES.map((t) => <option key={t} value={t}>{t === 'single' ? 'Single Choice' : 'Multiple Choice'}</option>)}
                    </select>
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Status</label>
                    <select value={pollDraft.pollType === 'single' ? 'draft' : 'draft'}
                      onChange={() => {}}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" disabled>
                      <option>draft</option>
                    </select>
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="flex items-center gap-2 cursor-pointer">
                      <input type="checkbox" checked={pollDraft.allowAnonymous}
                        onChange={(e) => setPollDraft({ ...pollDraft, allowAnonymous: e.target.checked })}
                        className="rounded border-outline-variant text-primary focus:ring-primary" />
                      <span className="font-label text-label-md text-on-surface">Allow anonymous voting</span>
                    </label>
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="flex items-center gap-2 cursor-pointer">
                      <input type="checkbox" checked={pollDraft.allowVoteChange}
                        onChange={(e) => setPollDraft({ ...pollDraft, allowVoteChange: e.target.checked })}
                        className="rounded border-outline-variant text-primary focus:ring-primary" />
                      <span className="font-label text-label-md text-on-surface">Allow vote changes</span>
                    </label>
                  </div>
                </div>
                <div className="flex items-center justify-end gap-2 pt-gutter-md">
                  <button type="button" onClick={() => setAddPollOpen(false)}
                    className="px-4 py-2.5 rounded-md border border-outline-variant font-label text-label-md text-on-surface hover:border-primary hover:text-primary transition-colors">
                    Cancel
                  </button>
                  <button type="submit" disabled={addPollSaving}
                    className="px-5 py-2.5 rounded-md bg-primary text-on-primary font-label text-label-md whitespace-nowrap hover:bg-primary-container transition-colors disabled:opacity-50">
                    {addPollSaving ? 'Creating…' : 'Create Poll'}
                  </button>
                </div>
              </form>
            </GridModal>
          )}
        </>
      )}

      {/* ==================== REWARDS ==================== */}
      {activeTab === 'rewards' && (
        <>
          <CentralDataGrid<Reward>
            title="Rewards Catalog" subtitle={`${rewards.length} reward${rewards.length === 1 ? '' : 's'} available`}
            icon="card_giftcard" columns={[
              { key: 'code', title: 'Code', accessor: (r) => r.code },
              { key: 'title', title: 'Title', accessor: (r) => r.title },
              { key: 'category', title: 'Category', accessor: (r) => r.category },
              { key: 'costPoints', title: 'Cost (pts)', accessor: (r) => r.costPoints, align: 'right',
                render: (r) => <span className="font-mono tabular-nums text-on-surface">{r.costPoints}</span> },
              { key: 'stockQuantity', title: 'Stock', accessor: (r) => r.stockQuantity, align: 'center',
                render: (r) => <span className={`font-mono tabular-nums ${r.stockQuantity <= 0 ? 'text-error' : 'text-on-surface'}`}>{r.stockQuantity}</span> },
              { key: 'isActive', title: 'Active', accessor: (r) => r.isActive ? 'yes' : 'no', align: 'center',
                render: (r) => <span className={`inline-flex items-center justify-center w-8 h-8 rounded-full ${r.isActive ? 'bg-success/10 text-success' : 'bg-surface-container-high text-on-surface-variant'}`}>
                  <span className="material-symbols-outlined text-title-md" aria-hidden="true">{r.isActive ? 'check' : 'remove'}</span>
                </span> },
            ]}
            rows={rewards} rowKey={(r) => r.id} loading={loading}
            onAdd={() => { setRewardDraft({ code: '', title: '', description: '', category: 'merchandise', costPoints: 0, stockQuantity: 0, isActive: true }); setAddRewardOpen(true); }}
            addLabel="Add Reward"
            emptyTitle="No rewards defined" emptyText="Add rewards to the catalog for employees to redeem with points."
            searchPlaceholder="Search code, title, category…"
          />

          {addRewardOpen && (
            <GridModal title="Add Reward" icon="add" onClose={() => setAddRewardOpen(false)} wide>
              <form onSubmit={handleCreateReward} noValidate>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-gutter-lg">
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Code <span className="text-error">*</span></label>
                    <input type="text" maxLength={60} value={rewardDraft.code}
                      onChange={(e) => setRewardDraft({ ...rewardDraft, code: e.target.value })}
                      placeholder="e.g., amazon_giftcard_25"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 font-mono text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Title <span className="text-error">*</span></label>
                    <input type="text" maxLength={200} value={rewardDraft.title}
                      onChange={(e) => setRewardDraft({ ...rewardDraft, title: e.target.value })}
                      placeholder="e.g., Amazon Gift Card $25"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="block font-label text-label-sm text-on-surface">Description</label>
                    <input type="text" maxLength={1000} value={rewardDraft.description}
                      onChange={(e) => setRewardDraft({ ...rewardDraft, description: e.target.value })}
                      placeholder="Reward description & redemption terms"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Category</label>
                    <select value={rewardDraft.category}
                      onChange={(e) => setRewardDraft({ ...rewardDraft, category: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none">
                      {REWARD_CATEGORIES.map((c) => <option key={c} value={c}>{c.replace('_', ' ')}</option>)}
                    </select>
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Cost (Points)</label>
                    <input type="number" min="0" value={rewardDraft.costPoints}
                      onChange={(e) => setRewardDraft({ ...rewardDraft, costPoints: Number(e.target.value) || 0 })}
                      placeholder="0"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Stock Quantity</label>
                    <input type="number" min="0" value={rewardDraft.stockQuantity}
                      onChange={(e) => setRewardDraft({ ...rewardDraft, stockQuantity: Number(e.target.value) || 0 })}
                      placeholder="0"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="flex items-center gap-2 cursor-pointer">
                      <input type="checkbox" checked={rewardDraft.isActive}
                        onChange={(e) => setRewardDraft({ ...rewardDraft, isActive: e.target.checked })}
                        className="rounded border-outline-variant text-primary focus:ring-primary" />
                      <span className="font-label text-label-md text-on-surface">Active reward</span>
                    </label>
                  </div>
                </div>
                <div className="flex items-center justify-end gap-2 pt-gutter-md">
                  <button type="button" onClick={() => setAddRewardOpen(false)}
                    className="px-4 py-2.5 rounded-md border border-outline-variant font-label text-label-md text-on-surface hover:border-primary hover:text-primary transition-colors">
                    Cancel
                  </button>
                  <button type="submit" disabled={addRewardSaving}
                    className="px-5 py-2.5 rounded-md bg-primary text-on-primary font-label text-label-md whitespace-nowrap hover:bg-primary-container transition-colors disabled:opacity-50">
                    {addRewardSaving ? 'Creating…' : 'Create Reward'}
                  </button>
                </div>
              </form>
            </GridModal>
          )}
        </>
      )}

      {/* ==================== RECOGNITIONS ==================== */}
      {activeTab === 'recognitions' && (
        <>
          <CentralDataGrid<Recognition>
            title="Recognitions" subtitle={`${recognitions.length} recognition${recognitions.length === 1 ? '' : 's'} published`}
            icon="favorite" columns={[
              { key: 'code', title: 'Code', accessor: (r) => r.code },
              { key: 'title', title: 'Title', accessor: (r) => r.title },
              { key: 'recognitionType', title: 'Type', accessor: (r) => r.recognitionType },
              { key: 'fromUserName', title: 'From', accessor: (r) => r.fromUserName },
              { key: 'toUserName', title: 'To', accessor: (r) => r.toUserName },
              { key: 'pointsAwarded', title: 'Points', accessor: (r) => r.pointsAwarded, align: 'right',
                render: (r) => <span className="font-mono tabular-nums text-on-surface">+{r.pointsAwarded}</span> },
            ]}
            rows={recognitions} rowKey={(r) => r.id} loading={loading}
            onAdd={() => { setRecognitionDraft({ code: '', title: '', message: '', recognitionType: 'kudos', toUserId: '', toUserName: '', pointsAwarded: 0 }); setAddRecognitionOpen(true); }}
            addLabel="Send Recognition"
            emptyTitle="No recognitions published" emptyText="Send kudos and spot awards to recognize great work."
            searchPlaceholder="Search code, title, from/to…"
          />

          {addRecognitionOpen && (
            <GridModal title="Send Recognition / Kudos" icon="favorite" onClose={() => setAddRecognitionOpen(false)} wide>
              <form onSubmit={handleCreateRecognition} noValidate>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-gutter-lg">
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Code <span className="text-error">*</span></label>
                    <input type="text" maxLength={60} value={recognitionDraft.code}
                      onChange={(e) => setRecognitionDraft({ ...recognitionDraft, code: e.target.value })}
                      placeholder="e.g., kudos_001"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 font-mono text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Title <span className="text-error">*</span></label>
                    <input type="text" maxLength={200} value={recognitionDraft.title}
                      onChange={(e) => setRecognitionDraft({ ...recognitionDraft, title: e.target.value })}
                      placeholder="e.g., Great work on the Q3 launch"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="block font-label text-label-sm text-on-surface">Message</label>
                    <textarea maxLength={2000} value={recognitionDraft.message}
                      onChange={(e) => setRecognitionDraft({ ...recognitionDraft, message: e.target.value })}
                      rows={3}
                      placeholder="Personal message of appreciation"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Recognition Type</label>
                    <select value={recognitionDraft.recognitionType}
                      onChange={(e) => setRecognitionDraft({ ...recognitionDraft, recognitionType: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none">
                      {RECOGNITION_TYPES.map((t) => <option key={t} value={t}>{t.replace('_', ' ')}</option>)}
                    </select>
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">To User ID <span className="text-error">*</span></label>
                    <input type="text" value={recognitionDraft.toUserId}
                      onChange={(e) => setRecognitionDraft({ ...recognitionDraft, toUserId: e.target.value })}
                      placeholder="recipient user id"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">To User Name <span className="text-error">*</span></label>
                    <input type="text" value={recognitionDraft.toUserName}
                      onChange={(e) => setRecognitionDraft({ ...recognitionDraft, toUserName: e.target.value })}
                      placeholder="recipient name"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Points Awarded</label>
                    <input type="number" min="0" value={recognitionDraft.pointsAwarded}
                      onChange={(e) => setRecognitionDraft({ ...recognitionDraft, pointsAwarded: Number(e.target.value) || 0 })}
                      placeholder="0"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                </div>
                <div className="flex items-center justify-end gap-2 pt-gutter-md">
                  <button type="button" onClick={() => setAddRecognitionOpen(false)}
                    className="px-4 py-2.5 rounded-md border border-outline-variant font-label text-label-md text-on-surface hover:border-primary hover:text-primary transition-colors">
                    Cancel
                  </button>
                  <button type="submit" disabled={addRecognitionSaving}
                    className="px-5 py-2.5 rounded-md bg-primary text-on-primary font-label text-label-md whitespace-nowrap hover:bg-primary-container transition-colors disabled:opacity-50">
                    {addRecognitionSaving ? 'Sending…' : 'Send Recognition'}
                  </button>
                </div>
              </form>
            </GridModal>
          )}
        </>
      )}

      {/* ==================== POINTS ==================== */}
      {activeTab === 'points' && (
        <div className="space-y-gutter-lg">
          <div className="flex items-center justify-between mb-gutter-lg">
            <div>
              <span className="font-mono text-mono-sm text-tertiary">EMPLOYEE POINTS</span>
              <h2 className="font-headline text-title-lg text-on-surface">Points Balance & Awards</h2>
              <p className="font-body text-body-md text-on-surface-variant">Award points to employees and view their transaction history.</p>
            </div>
          </div>

          <div className="bg-surface-container-lowest border border-outline-variant rounded-xl p-gutter-lg">
            <div className="grid grid-cols-1 md:grid-cols-3 gap-gutter-lg mb-gutter-lg">
              {[['Total Points', points?.totalPoints ?? 0, 'text-primary'], ['Available', points?.availablePoints ?? 0, 'text-success'], ['Lifetime Earned', points?.lifetimeEarned ?? 0, 'text-info']].map(([label, value, color]) => (
                <div key={label} className="p-gutter-md rounded-lg border border-outline-variant bg-surface">
                  <span className="font-mono text-mono-sm text-on-surface-variant">{label}</span>
                  <span className={`font-headline text-headline-lg mt-1 block ${color} tabular-nums`}>{value}</span>
                </div>
              ))}
            </div>

            <div className="flex gap-gutter-md">
              <div className="flex-1 min-w-0">
                <label className="block font-label text-label-sm text-on-surface mb-1">User ID</label>
                <input type="text" value={pointsUserId}
                  onChange={(e) => setPointsUserId(e.target.value)}
                  placeholder="Enter user ID to load balance"
                  className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
              </div>
              <button type="button" onClick={() => void loadPoints(pointsUserId)}
                className="inline-flex items-center justify-center gap-1.5 px-4 py-2.5 rounded-lg bg-primary text-on-primary font-label text-label-md whitespace-nowrap hover:bg-primary-container transition-colors">
                <span className="material-symbols-outlined text-title-md" aria-hidden="true">search</span>
                Load Balance
              </button>
            </div>

            {points && (
              <div className="mt-gutter-lg border-t border-outline-variant pt-gutter-lg">
                <h3 className="font-headline text-title-md text-on-surface mb-gutter-md">Recent Transactions</h3>
                <table className="w-full text-left border-collapse min-w-[600px]">
                  <thead>
                    <tr className="border-b border-outline-variant bg-surface-container-low/60">
                      <th className="px-gutter-lg py-3 font-label text-label-sm uppercase tracking-wide text-on-surface-variant text-left">Type</th>
                      <th className="px-gutter-lg py-3 font-label text-label-sm uppercase tracking-wide text-on-surface-variant text-right">Amount</th>
                      <th className="px-gutter-lg py-3 font-label text-label-sm uppercase tracking-wide text-on-surface-variant text-left">Reference</th>
                      <th className="px-gutter-lg py-3 font-label text-label-sm uppercase tracking-wide text-on-surface-variant text-left">Description</th>
                      <th className="px-gutter-lg py-3 font-label text-label-sm uppercase tracking-wide text-on-surface-variant text-right">Balance After</th>
                    </tr>
                  </thead>
                  <tbody>
                    {pointsTxList.map((tx) => (
                      <tr key={tx.id} className="border-b border-outline-variant/60">
                        <td className="px-gutter-lg py-3 font-body text-body-md text-on-surface">{tx.type}</td>
                        <td className="px-gutter-lg py-3 font-mono tabular-nums text-body-md text-on-surface text-right">{tx.amount > 0 ? '+' : ''}{tx.amount}</td>
                        <td className="px-gutter-lg py-3 font-body text-body-md text-on-surface">{tx.referenceType}</td>
                        <td className="px-gutter-lg py-3 font-body text-body-md text-on-surface">{tx.description}</td>
                        <td className="px-gutter-lg py-3 font-mono tabular-nums text-body-md text-on-surface text-right">{tx.balanceAfter}</td>
                      </tr>
                    ))}
                    {pointsTxList.length === 0 && (
                      <tr><td colSpan={5} className="px-gutter-lg py-gutter-xl text-center text-on-surface-variant">No transactions yet.</td></tr>
                    )}
                  </tbody>
                </table>
              </div>
            )}

            <div className="mt-gutter-xl">
              <button type="button" onClick={() => { setPointsTxDraft({ userId: pointsUserId, type: 'earn', amount: 0, referenceType: '', referenceId: '', description: '', balanceAfter: points?.availablePoints ?? 0 }); setAwardPointsOpen(true); }}
                className="inline-flex items-center justify-center gap-1.5 px-4 py-2.5 rounded-lg bg-secondary text-on-secondary font-label text-label-md whitespace-nowrap hover:bg-secondary-container transition-colors">
                <span className="material-symbols-outlined text-title-md" aria-hidden="true">add</span>
                Award Points
              </button>
            </div>
          </div>

          {awardPointsOpen && (
            <GridModal title="Award Points" icon="add" onClose={() => setAwardPointsOpen(false)} wide>
              <form onSubmit={handleAwardPoints} noValidate>
                <div className="space-y-gutter-lg">
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">User ID <span className="text-error">*</span></label>
                    <input type="text" value={pointsTxDraft.userId}
                      onChange={(e) => setPointsTxDraft({ ...pointsTxDraft, userId: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Type <span className="text-error">*</span></label>
                    <select value={pointsTxDraft.type}
                      onChange={(e) => setPointsTxDraft({ ...pointsTxDraft, type: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none">
                        <option value="earn">Earn</option>
                        <option value="redeem">Redeem</option>
                        <option value="adjust">Adjust</option>
                    </select>
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Amount <span className="text-error">*</span></label>
                    <input type="number" value={pointsTxDraft.amount}
                      onChange={(e) => setPointsTxDraft({ ...pointsTxDraft, amount: Number(e.target.value) || 0 })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Reference Type</label>
                    <input type="text" value={pointsTxDraft.referenceType}
                      onChange={(e) => setPointsTxDraft({ ...pointsTxDraft, referenceType: e.target.value })}
                      placeholder="e.g., recognition"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Reference ID</label>
                    <input type="text" value={pointsTxDraft.referenceId}
                      onChange={(e) => setPointsTxDraft({ ...pointsTxDraft, referenceId: e.target.value })}
                      placeholder="e.g., recognition_id"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="block font-label text-label-sm text-on-surface">Description</label>
                    <input type="text" value={pointsTxDraft.description}
                      onChange={(e) => setPointsTxDraft({ ...pointsTxDraft, description: e.target.value })}
                      placeholder="Reason for awarding points"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Balance After</label>
                    <input type="number" value={pointsTxDraft.balanceAfter}
                      onChange={(e) => setPointsTxDraft({ ...pointsTxDraft, balanceAfter: Number(e.target.value) || 0 })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                </div>
                <div className="flex items-center justify-end gap-2 pt-gutter-md">
                  <button type="button" onClick={() => setAwardPointsOpen(false)}
                    className="px-4 py-2.5 rounded-md border border-outline-variant font-label text-label-md text-on-surface hover:border-primary hover:text-primary transition-colors">
                    Cancel
                  </button>
                  <button type="submit" className="px-5 py-2.5 rounded-md bg-primary text-on-primary font-label text-label-md whitespace-nowrap hover:bg-primary-container transition-colors">
                    Award Points
                  </button>
                </div>
              </form>
            </GridModal>
          )}
        </div>
      )}

      {/* ==================== TICKETS ==================== */}
      {activeTab === 'tickets' && (
        <>
          <CentralDataGrid<Ticket>
            title="Grievance / Helpdesk Tickets" subtitle={`${tickets.length} ticket${tickets.length === 1 ? '' : 's'} tracked`}
            icon="support_agent" columns={[
              { key: 'ticketNumber', title: 'Ticket #', accessor: (t) => t.ticketNumber },
              { key: 'title', title: 'Title', accessor: (t) => t.title },
              { key: 'category', title: 'Category', accessor: (t) => t.category },
              { key: 'priority', title: 'Priority', accessor: (t) => t.priority, align: 'center',
                render: (t) => <span className={`inline-flex items-center justify-center w-8 h-8 rounded-full bg-primary/10 text-primary ${statusBadge(t.priority)}`}>
                  <span className="material-symbols-outlined text-title-md" aria-hidden="true">
                    {t.priority === 'urgent' ? 'error' : t.priority === 'high' ? 'warning' : t.priority === 'medium' ? 'info' : 'check_circle'}
                  </span>
                </span> },
              { key: 'status', title: 'Status', accessor: (t) => t.status, align: 'center',
                render: (t) => <span className={`inline-flex items-center justify-center w-8 h-8 rounded-full bg-primary/10 text-primary ${statusBadge(t.status)}`}>
                  <span className="material-symbols-outlined text-title-md" aria-hidden="true">
                    {t.status === 'open' ? 'pending' : t.status === 'in_progress' ? 'pending' : t.status === 'resolved' ? 'check_circle' : t.status === 'closed' ? 'done' : 'error'}
                  </span>
                </span> },
              { key: 'requesterName', title: 'Requester', accessor: (t) => t.requesterName },
              { key: 'assigneeName', title: 'Assignee', accessor: (t) => t.assigneeName || '—' },
            ]}
            rows={tickets} rowKey={(t) => t.id} loading={loading}
            onAdd={() => { setTicketDraft({ ticketNumber: '', title: '', description: '', category: 'other', priority: 'medium', requesterName: '', requesterEmail: '', assigneeName: '', department: '', location: '' }); setAddTicketOpen(true); }}
            addLabel="Create Ticket"
            emptyTitle="No tickets defined" emptyText="Create your first grievance/helpdesk ticket to begin tracking employee issues."
            searchPlaceholder="Search ticket number, title, category…"
          />

          {addTicketOpen && (
            <GridModal title="Create Grievance / Helpdesk Ticket" icon="support_agent" onClose={() => setAddTicketOpen(false)} wide>
              <form onSubmit={handleCreateTicket} noValidate>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-gutter-lg">
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Ticket Number <span className="text-error">*</span></label>
                    <input type="text" maxLength={50} value={ticketDraft.ticketNumber}
                      onChange={(e) => setTicketDraft({ ...ticketDraft, ticketNumber: e.target.value })}
                      placeholder="e.g., GRV-2026-0001"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 font-mono text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Title <span className="text-error">*</span></label>
                    <input type="text" maxLength={300} value={ticketDraft.title}
                      onChange={(e) => setTicketDraft({ ...ticketDraft, title: e.target.value })}
                      placeholder="e.g., Payroll discrepancy for September"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2 md:col-span-2">
                    <label className="block font-label text-label-sm text-on-surface">Description</label>
                    <textarea maxLength={2000} value={ticketDraft.description}
                      onChange={(e) => setTicketDraft({ ...ticketDraft, description: e.target.value })}
                      rows={3}
                      placeholder="Describe the grievance or helpdesk issue"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Category</label>
                    <select value={ticketDraft.category}
                      onChange={(e) => setTicketDraft({ ...ticketDraft, category: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none">
                      {TICKET_CATEGORIES.map((c) => <option key={c} value={c}>{c.replace('_', ' ')}</option>)}
                    </select>
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Priority</label>
                    <select value={ticketDraft.priority}
                      onChange={(e) => setTicketDraft({ ...ticketDraft, priority: e.target.value })}
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none">
                      {TICKET_PRIORITIES.map((p) => <option key={p} value={p}>{p[0].toUpperCase() + p.slice(1)}</option>)}
                    </select>
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Requester Name <span className="text-error">*</span></label>
                    <input type="text" value={ticketDraft.requesterName}
                      onChange={(e) => setTicketDraft({ ...ticketDraft, requesterName: e.target.value })}
                      placeholder="Requester full name"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Requester Email</label>
                    <input type="email" value={ticketDraft.requesterEmail}
                      onChange={(e) => setTicketDraft({ ...ticketDraft, requesterEmail: e.target.value })}
                      placeholder="requester@company.com"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Assignee Name</label>
                    <input type="text" value={ticketDraft.assigneeName}
                      onChange={(e) => setTicketDraft({ ...ticketDraft, assigneeName: e.target.value })}
                      placeholder="Assignee full name"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Department</label>
                    <input type="text" value={ticketDraft.department}
                      onChange={(e) => setTicketDraft({ ...ticketDraft, department: e.target.value })}
                      placeholder="Department"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                  <div className="space-y-2">
                    <label className="block font-label text-label-sm text-on-surface">Location</label>
                    <input type="text" value={ticketDraft.location}
                      onChange={(e) => setTicketDraft({ ...ticketDraft, location: e.target.value })}
                      placeholder="Office / site location"
                      className="w-full rounded-lg border border-outline-variant bg-surface px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none" />
                  </div>
                </div>
                <div className="flex items-center justify-end gap-2 pt-gutter-md">
                  <button type="button" onClick={() => setAddTicketOpen(false)}
                    className="px-4 py-2.5 rounded-md border border-outline-variant font-label text-label-md text-on-surface hover:border-primary hover:text-primary transition-colors">
                    Cancel
                  </button>
                  <button type="submit" disabled={addTicketSaving}
                    className="px-5 py-2.5 rounded-md bg-primary text-on-primary font-label text-label-md whitespace-nowrap hover:bg-primary-container transition-colors disabled:opacity-50">
                    {addTicketSaving ? 'Creating…' : 'Create Ticket'}
                  </button>
                </div>
              </form>
            </GridModal>
          )}
        </>
      )}
    </div>
  );
}
