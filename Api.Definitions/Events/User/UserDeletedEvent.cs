using ApiGeneratR.Attributes;

namespace Api.Definitions.Events.User;

[Event("user-deleted", "User")]
public partial record UserDeletedEvent(Guid Id);