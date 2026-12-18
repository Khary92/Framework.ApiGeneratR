using ApiGeneratR.Attributes;

namespace Api.Definitions.Events.Message;

[Event("message-received", "Single")]
public partial record MessageReceivedEvent(
    Guid Id,
    string ConversationId,
    Guid OriginUserId,
    string Text,
    DateTime TimeStamp);