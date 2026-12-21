using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.Training.Data;
using Savior.Modules.Training.Endpoints;
using Savior.Modules.Training.Services;

namespace Savior.Modules.Training;

public sealed class TrainingModule : ISaviorModule
{
    public string Name => "Training";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(1101, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.001_training_programs.sql"),
        new(1102, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.002_training_enrollments.sql"),
        new(1103, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.003_training_sessions.sql"),
        new(1104, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.004_training_feedback.sql"),
        new(1105, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.005_training_certificates.sql"),
        new(11051, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.005_5_training_audit_columns.sql"),
        new(1106, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.006_training_content.sql"),
        new(1107, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.007_training_learning_paths.sql"),
        new(1108, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.008_training_assessments.sql"),
        new(1109, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.009_training_assessment_attempts.sql"),
        new(1110, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.010_training_certificates_enhanced.sql"),
        new(1111, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.011_training_ilt_sessions.sql"),
        new(1112, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.012_training_nominations.sql"),
        new(1113, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.013_training_competencies.sql"),
        new(1114, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.014_training_budget_vendors.sql"),
        new(1115, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.015_training_gamification.sql"),
        new(1116, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.016_training_organization.sql"),
        new(1190, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.900_training_functions.sql"),
        new(1191, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.910_training_procedures.sql"),
        new(1192, typeof(TrainingModule).Assembly, "Savior.Modules.Training.Scripts.920_training_triggers.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<TrainingRepository>();
        services.AddScoped<ITrainingStore>(sp => sp.GetRequiredService<TrainingRepository>());
        services.AddScoped<TrainingService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => TrainingEndpoints.Map(endpoints);
}
