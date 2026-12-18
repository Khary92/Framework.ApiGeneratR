using ApiGeneratR.Attributes;

namespace Api.Definitions.Events.User;

[Event("user-created", "User")]
public partial record UserCreatedEvent(
    Guid Id,
    string LoginName,
    string FirstName,
    string LastName);