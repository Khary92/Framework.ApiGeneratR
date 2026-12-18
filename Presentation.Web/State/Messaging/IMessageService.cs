using Presentation.Web.Models;

namespace Presentation.Web.State.Messaging;

public interface IMessageService
{
    /// <summary>Raised whenever a message arrives over the event channel.</summary>
    event Action? OnMessageReceived;

    /// <summary>Loads the conversation with the given contact once, afterwards it is served from the cache.</summary>
    Task<IReadOnlyList<MessageModel>> GetConversationAsync(Guid contactId);

    /// <summary>Marks the contact whose conversation is open, so that its messages are not counted as unread.</summary>
    void SetActiveContact(Guid? contactId);

    int GetUnreadCount(Guid contactId);
}
