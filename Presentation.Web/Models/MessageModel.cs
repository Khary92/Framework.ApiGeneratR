namespace Presentation.Web.Models;

public record MessageModel(
    Guid Id,
    string ConversationId,
    Guid OriginUserId,
    string Text,
    DateTime Timestamp,
    bool IsOwnMessage);
