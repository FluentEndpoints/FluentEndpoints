namespace Sample.HttpService.Endpoints.Users;

static partial class GetUserLogging
{
    [LoggerMessage(
       Level = LogLevel.Warning,
       Message = "User with ID `{Id}` was not found")]
    public static partial void UserNotFound(this ILogger<GetUser> logger, int Id);
}
