using Api.Definitions.Requests.Queries;
using ApiGeneratR.Attributes;
using Presentation.Web.Events;

namespace Presentation.Web.State.Login;

[ApiConsumer]
public partial class LoginService : ILoginService
{
    public bool IsUserLoggedIn { get; private set; }
    public Guid CurrentUserId { get; private set; } = Guid.Empty;

    public bool IsCurrentUser(Guid userId) => userId == CurrentUserId;

    public async Task Login(string token)
    {
        SetToken(token);
        await EventReceiver.ConnectAsync(SocketUris.WebSocketUri, CancellationToken.None);

        var userIdDto = await Queries.SendAsync(new GetMyUserIdQuery());
        CurrentUserId = userIdDto.UserId;
        IsUserLoggedIn = true;

        await EventPublisher.PublishAsync(new UserLoggedInEvent());
    }

    public async Task Logout()
    {
        IsUserLoggedIn = false;
        CurrentUserId = Guid.Empty;

        SetToken(string.Empty);
        await EventReceiver.DisposeAsync();
        await EventPublisher.PublishAsync(new UserLoggedOutEvent());
    }
}
