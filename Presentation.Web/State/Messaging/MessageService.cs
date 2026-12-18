using Api.Definitions.Events.Message;
using Api.Definitions.Generated;
using Api.Definitions.Requests.Queries;
using ApiGeneratR.Attributes;
using Presentation.Web.Mapper;
using Presentation.Web.Models;
using Presentation.Web.State.Login;

namespace Presentation.Web.State.Messaging;

[ApiConsumer([typeof(MessageReceivedEvent)])]
public partial class MessageService : IMessageService
{
    private readonly Lock _lock = new();
    private readonly ILoginService _loginService;

    // Only conversations that were loaded from the server are cached. Messages for other conversations
    // are part of the history once that conversation is loaded.
    private readonly Dictionary<string, List<MessageModel>> _conversations = new();
    private readonly Dictionary<Guid, string> _conversationIdByContact = new();
    private readonly Dictionary<Guid, int> _unreadByContact = new();
    private Guid? _activeContactId;

    public MessageService(IApiContainer apiContainer, ILoginService loginService) : this(apiContainer)
    {
        _loginService = loginService;
    }

    public event Action? OnMessageReceived;

    public async Task<IReadOnlyList<MessageModel>> GetConversationAsync(Guid contactId)
    {
        lock (_lock)
        {
            if (_conversationIdByContact.TryGetValue(contactId, out var knownId) &&
                _conversations.TryGetValue(knownId, out var cached))
                return cached.ToList();
        }

        var wrapper = await Queries.SendAsync(new GetMessagesForUserQuery(contactId));
        var history = wrapper.Messages
            .Select(m => m.ToMessageModel(_loginService.IsCurrentUser(m.OriginUserId)))
            .OrderBy(m => m.Timestamp)
            .ToList();

        lock (_lock)
        {
            _conversationIdByContact[contactId] = wrapper.ConversationId;
            _conversations[wrapper.ConversationId] = history;
            return history.ToList();
        }
    }

    public void SetActiveContact(Guid? contactId)
    {
        lock (_lock)
        {
            _activeContactId = contactId;
            if (contactId is { } id) _unreadByContact.Remove(id);
        }
    }

    public int GetUnreadCount(Guid contactId)
    {
        lock (_lock)
        {
            return _unreadByContact.GetValueOrDefault(contactId);
        }
    }

    private Task HandleMessageReceivedEventAsync(MessageReceivedEvent @event)
    {
        var isOwnMessage = _loginService.IsCurrentUser(@event.OriginUserId);
        var message = @event.ToMessageModel(isOwnMessage);

        lock (_lock)
        {
            if (_conversations.TryGetValue(@event.ConversationId, out var conversation) &&
                conversation.All(m => m.Id != message.Id))
                conversation.Add(message);

            if (!isOwnMessage && _activeContactId != @event.OriginUserId)
                _unreadByContact[@event.OriginUserId] = _unreadByContact.GetValueOrDefault(@event.OriginUserId) + 1;
        }

        OnMessageReceived?.Invoke();
        return Task.CompletedTask;
    }
}
