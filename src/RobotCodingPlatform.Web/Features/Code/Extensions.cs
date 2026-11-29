using RobotCodingPlatform.CodeGeneration;

namespace RobotCodingPlatform.Web.Features.Code;

public static class Extensions
{
    [PickMe]
    public static WebApplicationBuilder AddCodeServices(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddScoped<IRunCodeService, RunCodeService>();
        return builder;
    }
}