using RobotCodingPlatform.CodeGeneration;

namespace RobotCodingPlatform.Web.Features.Admin;

public static class AdminExtensions
{
    [PickMe]
    public static void AddAdminServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<IAdminUserRepository, AdminUserRepository>();
    }
}

