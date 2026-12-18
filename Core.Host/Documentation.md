# API Documentation

Auto-generated. Endpoints: 7 · Events: 4

## Endpoints

| Policy | Kind | Route | Request | Returns |
| --- | --- | --- | --- | --- |
| User | Command | `change-password` | [ChangePasswordCommand](#changepasswordcommand) | `Api.Definitions.Dto.CommandResponse` |
| User | Command | `create-user` | [CreateUserCommand](#createusercommand) | `Api.Definitions.Dto.CommandResponse` |
| User | Command | `send-message` | [SendMessageCommand](#sendmessagecommand) | `Api.Definitions.Dto.CommandResponse` |
| User | Query | `get-users` | [GetAllUsersQuery](#getallusersquery) | `System.Collections.Generic.List<Api.Definitions.Dto.UserDto>` |
| User | Query | `get-messages-for-user` | [GetMessagesForUserQuery](#getmessagesforuserquery) | `Api.Definitions.Dto.MessagesWrapper` |
| User | Query | `get-own-user-id` | [GetMyUserIdQuery](#getmyuseridquery) | `Api.Definitions.Dto.UserIdDto` |
| AllowAnonymous | Query | `login` | [LoginQuery](#loginquery) | `Api.Definitions.Requests.Queries.LoginResponse` |

### ChangePasswordCommand

Command · Route `change-password` · Policy `User`  
Type `Api.Definitions.Requests.Commands.ChangePasswordCommand`  
Returns `Api.Definitions.Dto.CommandResponse`

```csharp
public string OldPassword { get; init; }
public string NewPassword { get; init; }
public System.Guid IdentityId { get; init; }
```

### CreateUserCommand

Command · Route `create-user` · Policy `User`  
Type `Api.Definitions.Requests.Commands.CreateUserCommand`  
Returns `Api.Definitions.Dto.CommandResponse`

```csharp
public string LoginName { get; init; }
public string InitialPassword { get; init; }
public string FirstName { get; init; }
public string LastName { get; init; }
```

### SendMessageCommand

Command · Route `send-message` · Policy `User`  
Type `Api.Definitions.Requests.Commands.SendMessageCommand`  
Returns `Api.Definitions.Dto.CommandResponse`

```csharp
public string Message { get; init; }
public System.Guid TargetUserId { get; init; }
public System.Guid IdentityId { get; init; }
```

### GetAllUsersQuery

Query · Route `get-users` · Policy `User`  
Type `Api.Definitions.Requests.Queries.GetAllUsersQuery`  
Returns `System.Collections.Generic.List<Api.Definitions.Dto.UserDto>`

_No properties._

### GetMessagesForUserQuery

Query · Route `get-messages-for-user` · Policy `User`  
Type `Api.Definitions.Requests.Queries.GetMessagesForUserQuery`  
Returns `Api.Definitions.Dto.MessagesWrapper`

```csharp
public System.Guid UserId { get; init; }
public System.Guid IdentityId { get; init; }
```

### GetMyUserIdQuery

Query · Route `get-own-user-id` · Policy `User`  
Type `Api.Definitions.Requests.Queries.GetMyUserIdQuery`  
Returns `Api.Definitions.Dto.UserIdDto`

```csharp
public System.Guid IdentityId { get; init; }
```

### LoginQuery

Query · Route `login` · Policy `AllowAnonymous`  
Type `Api.Definitions.Requests.Queries.LoginQuery`  
Returns `Api.Definitions.Requests.Queries.LoginResponse`

```csharp
public string Email { get; init; }
public string Password { get; init; }
```

---

## Events

| Event | Deserialization key |
| --- | --- |
| [MessageReceivedEvent](#messagereceivedevent) | `message-received` |
| [UserCreatedEvent](#usercreatedevent) | `user-created` |
| [UserDeletedEvent](#userdeletedevent) | `user-deleted` |
| [UserUpdatedEvent](#userupdatedevent) | `user-updated` |

### MessageReceivedEvent

Key `message-received`  
Type `Api.Definitions.Events.Message.MessageReceivedEvent`

```csharp
public System.Guid Id { get; }
public string ConversationId { get; }
public System.Guid OriginUserId { get; }
public string Text { get; }
public System.DateTime TimeStamp { get; }
```

### UserCreatedEvent

Key `user-created`  
Type `Api.Definitions.Events.User.UserCreatedEvent`

```csharp
public System.Guid Id { get; }
public string LoginName { get; }
public string FirstName { get; }
public string LastName { get; }
```

### UserDeletedEvent

Key `user-deleted`  
Type `Api.Definitions.Events.User.UserDeletedEvent`

```csharp
public System.Guid Id { get; }
```

### UserUpdatedEvent

Key `user-updated`  
Type `Api.Definitions.Events.User.UserUpdatedEvent`

```csharp
public System.Guid Id { get; }
public string LoginName { get; }
public string FirstName { get; }
public string LastName { get; }
```

