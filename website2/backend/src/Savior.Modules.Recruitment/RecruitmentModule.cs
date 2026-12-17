using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.Recruitment.Data;
using Savior.Modules.Recruitment.Endpoints;
using Savior.Modules.Recruitment.Services;

namespace Savior.Modules.Recruitment;

public sealed class RecruitmentModule : ISaviorModule
{
    public string Name => "Recruitment";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(801, typeof(RecruitmentModule).Assembly, "Savior.Modules.Recruitment.Scripts.001_job_posts.sql"),
        new(802, typeof(RecruitmentModule).Assembly, "Savior.Modules.Recruitment.Scripts.002_recruitment_applications.sql"),
        new(803, typeof(RecruitmentModule).Assembly, "Savior.Modules.Recruitment.Scripts.003_recruitment_interviews.sql"),
        new(804, typeof(RecruitmentModule).Assembly, "Savior.Modules.Recruitment.Scripts.004_recruitment_offers.sql"),
        new(805, typeof(RecruitmentModule).Assembly, "Savior.Modules.Recruitment.Scripts.005_recruitment_documents.sql"),
        new(806, typeof(RecruitmentModule).Assembly, "Savior.Modules.Recruitment.Scripts.006_recruitment_stage_history.sql"),
        new(807, typeof(RecruitmentModule).Assembly, "Savior.Modules.Recruitment.Scripts.007_recruitment_resignations.sql"),
        new(808, typeof(RecruitmentModule).Assembly, "Savior.Modules.Recruitment.Scripts.008_seed_recruitment_custom_fields.sql"),
        new(890, typeof(RecruitmentModule).Assembly, "Savior.Modules.Recruitment.Scripts.900_touch_triggers.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<JobPostRepository>();
        services.AddScoped<IJobPostStore>(sp => sp.GetRequiredService<JobPostRepository>());
        services.AddScoped<ApplicationRepository>();
        services.AddScoped<IApplicationStore>(sp => sp.GetRequiredService<ApplicationRepository>());
        services.AddScoped<InterviewOfferRepository>();
        services.AddScoped<IInterviewOfferStore>(sp => sp.GetRequiredService<InterviewOfferRepository>());
        services.AddScoped<RecruitmentService>();
        services.AddScoped<InterviewOfferService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        VacancyEndpoints.Map(endpoints);
        RecruitmentEndpoints.Map(endpoints);
    }
}
