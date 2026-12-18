using Presentation.Web.Models;

namespace Presentation.Web.State.User;

public interface IUserService
{
    IReadOnlyList<UserModel> Users { get; }
    event Func<Task>? OnCollectionChanged;
    Task InitializeAsync();
    UserModel? Find(Guid userId);
}
