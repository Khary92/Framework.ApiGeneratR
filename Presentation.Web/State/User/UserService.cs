using Api.Definitions.Events.User;
using Api.Definitions.Requests.Queries;
using ApiGeneratR.Attributes;
using Presentation.Web.Mapper;
using Presentation.Web.Models;

namespace Presentation.Web.State.User;

[ApiConsumer(typeof(UserCreatedEvent), typeof(UserDeletedEvent), typeof(UserUpdatedEvent))]
public partial class UserService : IUserService
{
    private readonly Lock _lock = new();
    private List<UserModel> _users = [];

    public event Func<Task>? OnCollectionChanged;

    public IReadOnlyList<UserModel> Users
    {
        get
        {
            lock (_lock)
            {
                return _users.OrderBy(u => u.FullName).ToList();
            }
        }
    }

    public UserModel? Find(Guid userId)
    {
        lock (_lock)
        {
            return _users.FirstOrDefault(u => u.UserId == userId);
        }
    }

    public async Task InitializeAsync()
    {
        var users = await Queries.SendAsync(new GetAllUsersQuery());

        lock (_lock)
        {
            _users = users.Select(u => u.ToUserModel()).ToList();
        }

        await NotifyCollectionChanged();
    }

    private Task HandleUserCreatedEventAsync(UserCreatedEvent @event)
    {
        lock (_lock)
        {
            _users.RemoveAll(u => u.UserId == @event.Id);
            _users.Add(@event.ToUserModel());
        }

        return NotifyCollectionChanged();
    }

    private Task HandleUserDeletedEventAsync(UserDeletedEvent @event)
    {
        lock (_lock)
        {
            _users.RemoveAll(u => u.UserId == @event.Id);
        }

        return NotifyCollectionChanged();
    }

    private Task HandleUserUpdatedEventAsync(UserUpdatedEvent @event)
    {
        lock (_lock)
        {
            _users.RemoveAll(u => u.UserId == @event.Id);
            _users.Add(@event.ToUserModel());
        }

        return NotifyCollectionChanged();
    }

    private Task NotifyCollectionChanged()
    {
        return OnCollectionChanged?.Invoke() ?? Task.CompletedTask;
    }
}
