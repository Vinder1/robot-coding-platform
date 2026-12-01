using RobotCodingPlatform.CodeGeneration;
using RobotCodingPlatform.Web.Features.Challenge.Create;
using RobotCodingPlatform.Web.Features.Challenge.Rating;
using RobotCodingPlatform.Web.Features.Challenge.Update;

namespace RobotCodingPlatform.Web.Features.Challenge;

public static class ChallengeExtensions
{
    [PickMe]
    public static WebApplicationBuilder AddChallengeServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<IChallengeRepository, ChallengeRepository>();
        builder.Services.AddScoped<IChallengeRatingRepository, ChallengeRatingRepository>();
        builder.Services.AddScoped<ICreateChallengeService, CreateChallengeService>();
        builder.Services.AddScoped<IUpdateChallengeService, UpdateChallengeService>();

        return builder;
    }
}
