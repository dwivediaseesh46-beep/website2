using Savior.Modules.Kpi.Domain;

namespace Savior.Modules.Kpi.Services;

public sealed partial class KpiService
{
    // ---------- Appraisal cycles ----------
    public Task<List<AppraisalCycle>> ListAppraisalCyclesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListAppraisalCyclesAsync(tenantId, includeInactive, cancellationToken);

    public Task<AppraisalCycle?> GetAppraisalCycleAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetAppraisalCycleAsync(id, tenantId, cancellationToken);

    // ---------- Competency frameworks ----------
    public Task<List<CompetencyFramework>> ListCompetencyFrameworksAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListCompetencyFrameworksAsync(tenantId, includeInactive, cancellationToken);

    public Task<CompetencyFramework?> GetCompetencyFrameworkAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetCompetencyFrameworkAsync(id, tenantId, cancellationToken);

    // ---------- Competencies ----------
    public Task<List<Competency>> ListCompetenciesAsync(string tenantId, string? frameworkId = null, CancellationToken cancellationToken = default) =>
        _store.ListCompetenciesAsync(tenantId, frameworkId, cancellationToken);

    public Task<Competency?> GetCompetencyAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetCompetencyAsync(id, tenantId, cancellationToken);

    // ---------- Competency levels ----------
    public Task<List<CompetencyLevel>> ListCompetencyLevelsAsync(string tenantId, string? competencyId = null, CancellationToken cancellationToken = default) =>
        _store.ListCompetencyLevelsAsync(tenantId, competencyId, cancellationToken);

    public Task<CompetencyLevel?> GetCompetencyLevelAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetCompetencyLevelAsync(id, tenantId, cancellationToken);

    // ---------- Rating scales ----------
    public Task<List<RatingScale>> ListRatingScalesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListRatingScalesAsync(tenantId, includeInactive, cancellationToken);

    public Task<RatingScale?> GetRatingScaleAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetRatingScaleAsync(id, tenantId, cancellationToken);

    // ---------- Appraisal templates ----------
    public Task<List<AppraisalTemplate>> ListAppraisalTemplatesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListAppraisalTemplatesAsync(tenantId, includeInactive, cancellationToken);

    public Task<AppraisalTemplate?> GetAppraisalTemplateAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetAppraisalTemplateAsync(id, tenantId, cancellationToken);

    // ---------- Appraisals ----------
    public Task<List<Appraisal>> ListAppraisalsAsync(string tenantId, string? cycleId = null, string? employeeId = null, CancellationToken cancellationToken = default) =>
        _store.ListAppraisalsAsync(tenantId, cycleId, employeeId, cancellationToken);

    public Task<Appraisal?> GetAppraisalAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetAppraisalAsync(id, tenantId, cancellationToken);

    // ---------- Appraisal feedback ----------
    public Task<List<AppraisalFeedback>> ListAppraisalFeedbackAsync(string tenantId, string? appraisalId = null, CancellationToken cancellationToken = default) =>
        _store.ListAppraisalFeedbackAsync(tenantId, appraisalId, cancellationToken);

    public Task<AppraisalFeedback?> GetAppraisalFeedbackAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetAppraisalFeedbackAsync(id, tenantId, cancellationToken);

    // ---------- Appraisal goals ----------
    public Task<List<AppraisalGoal>> ListAppraisalGoalsAsync(string tenantId, string? appraisalId = null, CancellationToken cancellationToken = default) =>
        _store.ListAppraisalGoalsAsync(tenantId, appraisalId, cancellationToken);

    public Task<AppraisalGoal?> GetAppraisalGoalAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetAppraisalGoalAsync(id, tenantId, cancellationToken);

    // ---------- Calibration sessions ----------
    public Task<List<CalibrationSession>> ListCalibrationSessionsAsync(string tenantId, string? cycleId = null, CancellationToken cancellationToken = default) =>
        _store.ListCalibrationSessionsAsync(tenantId, cycleId, cancellationToken);

    public Task<CalibrationSession?> GetCalibrationSessionAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetCalibrationSessionAsync(id, tenantId, cancellationToken);
}
