using RobotCodingPlatform.CodeGeneration;
using RobotCodingPlatform.Web.Features.Solution.Create;

namespace RobotCodingPlatform.Web.Features.Solution;

public static class SolutionExtensions
{
    [PickMe]
    public static WebApplicationBuilder AddSolutionServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<ISolutionAttemptRepository, SolutionAttemptRepository>();
        builder.Services.AddScoped<ICreateSolutionAttemptService, CreateSolutionAttemptService>();

        return builder;
    }
}
