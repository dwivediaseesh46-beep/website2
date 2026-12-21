using Savior.Modules.Training.Domain;

namespace Savior.Modules.Training.Data;

public interface ITrainingStore
{
    // Programs
    Task<List<TrainingProgram>> ListProgramsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<TrainingProgram?> GetProgramAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingProgram> CreateProgramAsync(TrainingProgram program, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingProgram> UpdateProgramAsync(TrainingProgram program, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteProgramAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // Catalog (published view for candidates/employees)
    Task<List<TrainingProgram>> ListCatalogAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);

    // Enrollments
    Task<List<TrainingEnrollment>> ListEnrollmentsAsync(string tenantId, string? trainingId = null, string? userId = null, CancellationToken cancellationToken = default);
    Task<TrainingEnrollment?> GetEnrollmentAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingEnrollment> CreateEnrollmentAsync(TrainingEnrollment enrollment, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingEnrollment> UpdateEnrollmentAsync(TrainingEnrollment enrollment, string actorId, CancellationToken cancellationToken = default);
    Task<bool> EnrollmentExistsAsync(string trainingId, string userId, string tenantId, CancellationToken cancellationToken = default);
    Task<int> CountEnrollmentsAsync(string trainingId, string tenantId, CancellationToken cancellationToken = default);

    // Sessions
    Task<List<TrainingSession>> ListSessionsAsync(string tenantId, string? trainingId = null, CancellationToken cancellationToken = default);
    Task<TrainingSession?> GetSessionAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingSession> CreateSessionAsync(TrainingSession session, string actorId, CancellationToken cancellationToken = default);

    // Feedback
    Task<TrainingFeedback> CreateFeedbackAsync(TrainingFeedback feedback, string actorId, CancellationToken cancellationToken = default);
    Task<List<TrainingFeedback>> ListFeedbackAsync(string tenantId, string? enrollmentId = null, CancellationToken cancellationToken = default);

    // Certificates
    Task<TrainingCertificate?> GetCertificateAsync(string enrollmentId, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingCertificate> IssueCertificateAsync(TrainingCertificate certificate, string actorId, CancellationToken cancellationToken = default);

    // ============ ENTERPRISE LMS FEATURES ============

    // Content Management
    Task<List<TrainingContent>> ListContentAsync(string tenantId, string? programId = null, CancellationToken cancellationToken = default);
    Task<TrainingContent?> GetContentAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingContent> CreateContentAsync(TrainingContent content, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingContent> UpdateContentAsync(TrainingContent content, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteContentAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // Learning Paths
    Task<List<TrainingLearningPath>> ListLearningPathsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<TrainingLearningPath?> GetLearningPathAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingLearningPath> CreateLearningPathAsync(TrainingLearningPath path, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingLearningPath> UpdateLearningPathAsync(TrainingLearningPath path, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteLearningPathAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingLearningPathItem>> ListLearningPathItemsAsync(string tenantId, string learningPathId, CancellationToken cancellationToken = default);
    Task<TrainingLearningPathItem> CreateLearningPathItemAsync(TrainingLearningPathItem item, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingLearningPathItem> UpdateLearningPathItemAsync(TrainingLearningPathItem item, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteLearningPathItemAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingUserLearningPath>> ListUserLearningPathsAsync(string tenantId, string? userId = null, CancellationToken cancellationToken = default);
    Task<TrainingUserLearningPath?> GetUserLearningPathAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingUserLearningPath> CreateUserLearningPathAsync(TrainingUserLearningPath ulp, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingUserLearningPath> UpdateUserLearningPathAsync(TrainingUserLearningPath ulp, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingUserLearningPathItem>> ListUserLearningPathItemsAsync(string tenantId, string userLearningPathId, CancellationToken cancellationToken = default);
    Task<TrainingUserLearningPathItem> CreateUserLearningPathItemAsync(TrainingUserLearningPathItem item, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingUserLearningPathItem> UpdateUserLearningPathItemAsync(TrainingUserLearningPathItem item, string actorId, CancellationToken cancellationToken = default);

    // Question Banks & Assessments
    Task<List<TrainingQuestionBank>> ListQuestionBanksAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingQuestionBank?> GetQuestionBankAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingQuestionBank> CreateQuestionBankAsync(TrainingQuestionBank bank, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingQuestionBank> UpdateQuestionBankAsync(TrainingQuestionBank bank, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteQuestionBankAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingQuestion>> ListQuestionsAsync(string tenantId, string? bankId = null, CancellationToken cancellationToken = default);
    Task<TrainingQuestion?> GetQuestionAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingQuestion> CreateQuestionAsync(TrainingQuestion question, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingQuestion> UpdateQuestionAsync(TrainingQuestion question, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteQuestionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingAssessment>> ListAssessmentsAsync(string tenantId, string? programId = null, string? contentId = null, CancellationToken cancellationToken = default);
    Task<TrainingAssessment?> GetAssessmentAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingAssessment> CreateAssessmentAsync(TrainingAssessment assessment, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingAssessment> UpdateAssessmentAsync(TrainingAssessment assessment, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteAssessmentAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingAssessmentQuestion>> ListAssessmentQuestionsAsync(string tenantId, string assessmentId, CancellationToken cancellationToken = default);
    Task<TrainingAssessmentQuestion> CreateAssessmentQuestionAsync(TrainingAssessmentQuestion aq, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteAssessmentQuestionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // Assessment Attempts & Proctoring
    Task<List<TrainingAssessmentAttempt>> ListAssessmentAttemptsAsync(string tenantId, string? assessmentId = null, string? userId = null, CancellationToken cancellationToken = default);
    Task<TrainingAssessmentAttempt?> GetAssessmentAttemptAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingAssessmentAttempt> CreateAssessmentAttemptAsync(TrainingAssessmentAttempt attempt, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingAssessmentAttempt> UpdateAssessmentAttemptAsync(TrainingAssessmentAttempt attempt, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingProctoringEvent> LogProctoringEventAsync(TrainingProctoringEvent ev, CancellationToken cancellationToken = default);
    Task<List<TrainingProctoringEvent>> ListProctoringEventsAsync(string tenantId, string attemptId, CancellationToken cancellationToken = default);

    // Enhanced Certificates
    Task<TrainingCertificateEnhanced?> GetCertificateEnhancedAsync(string enrollmentId, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingCertificateEnhanced> IssueCertificateEnhancedAsync(TrainingCertificateEnhanced cert, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingCertificateTemplate?> GetCertificateTemplateAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<List<TrainingCertificateTemplate>> ListCertificateTemplatesAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingCertificateTemplate> CreateCertificateTemplateAsync(TrainingCertificateTemplate tmpl, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingCertificateTemplate> UpdateCertificateTemplateAsync(TrainingCertificateTemplate tmpl, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteCertificateTemplateAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);
    Task RevokeCertificateAsync(string id, string tenantId, string actorId, string reason, CancellationToken cancellationToken = default);

    // ILT & Virtual Classroom
    Task<List<TrainingIltSession>> ListIltSessionsAsync(string tenantId, string? programId = null, CancellationToken cancellationToken = default);
    Task<TrainingIltSession?> GetIltSessionAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingIltSession> CreateIltSessionAsync(TrainingIltSession session, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingIltSession> UpdateIltSessionAsync(TrainingIltSession session, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteIltSessionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingVenue>> ListVenuesAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingVenue?> GetVenueAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingVenue> CreateVenueAsync(TrainingVenue venue, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingVenue> UpdateVenueAsync(TrainingVenue venue, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteVenueAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingTrainer>> ListTrainersAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingTrainer?> GetTrainerAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingTrainer> CreateTrainerAsync(TrainingTrainer trainer, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingTrainer> UpdateTrainerAsync(TrainingTrainer trainer, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteTrainerAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingIltRegistration>> ListIltRegistrationsAsync(string tenantId, string? iltSessionId = null, string? userId = null, CancellationToken cancellationToken = default);
    Task<TrainingIltRegistration?> GetIltRegistrationAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingIltRegistration> CreateIltRegistrationAsync(TrainingIltRegistration reg, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingIltRegistration> UpdateIltRegistrationAsync(TrainingIltRegistration reg, string actorId, CancellationToken cancellationToken = default);

    Task<TrainingAttendanceLog> LogAttendanceAsync(TrainingAttendanceLog log, CancellationToken cancellationToken = default);
    Task<List<TrainingAttendanceLog>> ListAttendanceLogsAsync(string tenantId, string? iltSessionId = null, string? userId = null, CancellationToken cancellationToken = default);

    // Nominations & Approval Workflows
    Task<List<TrainingApprovalWorkflow>> ListApprovalWorkflowsAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingApprovalWorkflow?> GetApprovalWorkflowAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingApprovalWorkflow> CreateApprovalWorkflowAsync(TrainingApprovalWorkflow wf, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingApprovalWorkflow> UpdateApprovalWorkflowAsync(TrainingApprovalWorkflow wf, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteApprovalWorkflowAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingNomination>> ListNominationsAsync(string tenantId, string? userId = null, CancellationToken cancellationToken = default);
    Task<TrainingNomination?> GetNominationAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingNomination> CreateNominationAsync(TrainingNomination nom, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingNomination> UpdateNominationAsync(TrainingNomination nom, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteNominationAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingNominationApproval>> ListNominationApprovalsAsync(string tenantId, string nominationId, CancellationToken cancellationToken = default);
    Task<TrainingNominationApproval> CreateNominationApprovalAsync(TrainingNominationApproval appr, string actorId, CancellationToken cancellationToken = default);

    // Competencies & Skills
    Task<List<TrainingCompetency>> ListCompetenciesAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingCompetency?> GetCompetencyAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingCompetency> CreateCompetencyAsync(TrainingCompetency comp, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingCompetency> UpdateCompetencyAsync(TrainingCompetency comp, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteCompetencyAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingRoleCompetency>> ListRoleCompetenciesAsync(string tenantId, string? roleCode = null, CancellationToken cancellationToken = default);
    Task<TrainingRoleCompetency> CreateRoleCompetencyAsync(TrainingRoleCompetency rc, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingRoleCompetency> UpdateRoleCompetencyAsync(TrainingRoleCompetency rc, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteRoleCompetencyAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingUserCompetency>> ListUserCompetenciesAsync(string tenantId, string? userId = null, CancellationToken cancellationToken = default);
    Task<TrainingUserCompetency?> GetUserCompetencyAsync(string userId, string competencyId, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingUserCompetency> CreateUserCompetencyAsync(TrainingUserCompetency uc, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingUserCompetency> UpdateUserCompetencyAsync(TrainingUserCompetency uc, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingSkillGap>> ListSkillGapsAsync(string tenantId, string? userId = null, string? roleCode = null, CancellationToken cancellationToken = default);
    Task<TrainingSkillGap> CreateSkillGapAsync(TrainingSkillGap gap, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingSkillGap> UpdateSkillGapAsync(TrainingSkillGap gap, string actorId, CancellationToken cancellationToken = default);

    // Budget & Vendors
    Task<List<TrainingBudget>> ListBudgetsAsync(string tenantId, string? fiscalYear = null, CancellationToken cancellationToken = default);
    Task<TrainingBudget?> GetBudgetAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingBudget> CreateBudgetAsync(TrainingBudget budget, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingBudget> UpdateBudgetAsync(TrainingBudget budget, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteBudgetAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingCost>> ListCostsAsync(string tenantId, string? budgetId = null, CancellationToken cancellationToken = default);
    Task<TrainingCost> CreateCostAsync(TrainingCost cost, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingCost> UpdateCostAsync(TrainingCost cost, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteCostAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingVendor>> ListVendorsAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingVendor?> GetVendorAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingVendor> CreateVendorAsync(TrainingVendor vendor, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingVendor> UpdateVendorAsync(TrainingVendor vendor, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteVendorAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingVendorContract>> ListVendorContractsAsync(string tenantId, string? vendorId = null, CancellationToken cancellationToken = default);
    Task<TrainingVendorContract> CreateVendorContractAsync(TrainingVendorContract vc, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingVendorContract> UpdateVendorContractAsync(TrainingVendorContract vc, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteVendorContractAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // Gamification
    Task<List<TrainingBadge>> ListBadgesAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingBadge?> GetBadgeAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingBadge> CreateBadgeAsync(TrainingBadge badge, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingBadge> UpdateBadgeAsync(TrainingBadge badge, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteBadgeAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingUserBadge>> ListUserBadgesAsync(string tenantId, string? userId = null, CancellationToken cancellationToken = default);
    Task<TrainingUserBadge> CreateUserBadgeAsync(TrainingUserBadge ub, string actorId, CancellationToken cancellationToken = default);

    Task<TrainingUserPoints?> GetUserPointsAsync(string userId, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingUserPoints> CreateOrUpdateUserPointsAsync(TrainingUserPoints up, string actorId, CancellationToken cancellationToken = default);
    Task<List<TrainingPointTransaction>> ListPointTransactionsAsync(string tenantId, string? userId = null, CancellationToken cancellationToken = default);
    Task<TrainingPointTransaction> CreatePointTransactionAsync(TrainingPointTransaction pt, CancellationToken cancellationToken = default);

    Task<List<TrainingLeaderboard>> ListLeaderboardsAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingLeaderboard?> GetLeaderboardAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingLeaderboard> CreateLeaderboardAsync(TrainingLeaderboard lb, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingLeaderboard> UpdateLeaderboardAsync(TrainingLeaderboard lb, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteLeaderboardAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingLeaderboardEntry>> ListLeaderboardEntriesAsync(string tenantId, string leaderboardId, CancellationToken cancellationToken = default);
    Task<TrainingLeaderboardEntry> CreateOrUpdateLeaderboardEntryAsync(TrainingLeaderboardEntry entry, CancellationToken cancellationToken = default);

    // Organization Hierarchy
    Task<TrainingTenantConfig?> GetTenantConfigAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingTenantConfig> CreateOrUpdateTenantConfigAsync(TrainingTenantConfig config, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingCompany>> ListCompaniesAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingCompany?> GetCompanyAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingCompany> CreateCompanyAsync(TrainingCompany company, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingCompany> UpdateCompanyAsync(TrainingCompany company, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteCompanyAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingLocation>> ListLocationsAsync(string tenantId, string? companyId = null, CancellationToken cancellationToken = default);
    Task<TrainingLocation?> GetLocationAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingLocation> CreateLocationAsync(TrainingLocation loc, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingLocation> UpdateLocationAsync(TrainingLocation loc, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteLocationAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingDepartment>> ListDepartmentsAsync(string tenantId, string? companyId = null, string? locationId = null, CancellationToken cancellationToken = default);
    Task<TrainingDepartment?> GetDepartmentAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingDepartment> CreateDepartmentAsync(TrainingDepartment dept, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingDepartment> UpdateDepartmentAsync(TrainingDepartment dept, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteDepartmentAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingCategory>> ListCategoriesAsync(string tenantId, string? categoryType = null, CancellationToken cancellationToken = default);
    Task<TrainingCategory?> GetCategoryAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingCategory> CreateCategoryAsync(TrainingCategory cat, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingCategory> UpdateCategoryAsync(TrainingCategory cat, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteCategoryAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingEmployeeBand>> ListEmployeeBandsAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingEmployeeBand?> GetEmployeeBandAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingEmployeeBand> CreateEmployeeBandAsync(TrainingEmployeeBand band, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingEmployeeBand> UpdateEmployeeBandAsync(TrainingEmployeeBand band, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteEmployeeBandAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<TrainingDesignation>> ListDesignationsAsync(string tenantId, string? bandId = null, string? departmentId = null, CancellationToken cancellationToken = default);
    Task<TrainingDesignation?> GetDesignationAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<TrainingDesignation> CreateDesignationAsync(TrainingDesignation desig, string actorId, CancellationToken cancellationToken = default);
    Task<TrainingDesignation> UpdateDesignationAsync(TrainingDesignation desig, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteDesignationAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);
}