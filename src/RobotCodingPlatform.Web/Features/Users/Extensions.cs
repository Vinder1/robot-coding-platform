using RobotCodingPlatform.CodeGeneration;

namespace RobotCodingPlatform.Web.Features.Users;

public static class UserExtensions
{
    [PickMe]
    public static WebApplicationBuilder AddUserServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        return builder;
    }
}