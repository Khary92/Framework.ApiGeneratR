namespace Presentation.Web.State.Login;

public interface ILoginService
{
    bool IsUserLoggedIn { get; }
    Guid CurrentUserId { get; }
    bool IsCurrentUser(Guid userId);
    Task Login(string token);
    Task Logout();
}
