using ApiGeneratR.Attributes;

namespace Api.Definitions.Events.User;

[Event("user-updated", "User")]
public partial record UserUpdatedEvent(
    Guid Id,
    string LoginName,
    string FirstName,
    string LastName);