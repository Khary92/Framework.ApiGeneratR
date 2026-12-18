<p align="center">
  <img src="Presentation.Web/wwwroot/icon.svg" alt="ApiGeneratR" width="120"/>
</p>

<h1 align="center">ApiGeneratR</h1>

<p align="center">
  <b>100% Control or 100% Automation, 0% Risk</b><br/>
  Start with fully generated CQRS APIs. Override only what you need. All interface-based, no lock-in.
</p>

<p align="center">
  <a href="https://khary92.github.io/Framework.ApiGeneratR.Docu/">Documentation</a> ·
  <a href="https://khary92.github.io/Framework.ApiGeneratR.Docu/docs/quickstart-guide/overview">Quickstart</a> ·
  <a href="#run-the-demo">Demo</a>
</p>

---

ApiGeneratR is a Roslyn source generator for .NET. You describe your API once, as plain C# records in a shared
definitions project, and the generator writes the rest at compile time: minimal API endpoints with authorization, a
mediator, typed client senders, WebSocket channels for real-time events and the dependency injection wiring.

No reflection, no runtime magic. The generated code is readable C# behind interfaces, so you can replace any part of it.

## In a Nutshell

```csharp
// Shared contract
[Request("create-user", "User", RequestType.Command)]
public record CreateUserCommand(string LoginName, string FirstName, string LastName)
    : RequestResponseTag<CommandResponse>;

[Event("user-created", "User")]
public partial record UserCreatedEvent(Guid UserId, string FirstName, string LastName);

// Server
[RequestHandler(typeof(CreateUserCommand))]
public class CreateUserCommandHandler(IEventSender eventSender) : ICreateUserCommandHandler
{
    public async Task<CommandResponse> HandleAsync(CreateUserCommand command, CancellationToken ct = default)
    {
        // ...
        await new UserCreatedEvent(id, command.FirstName, command.LastName).Send(eventSender);
        return new CommandResponse(true);
    }
}

// Client
[ApiConsumer(typeof(UserCreatedEvent))]
public partial class UserService
{
    public Task<CommandResponse> Create(string login, string first, string last) =>
        Commands.SendAsync(new CreateUserCommand(login, first, last));

    private Task HandleUserCreatedEventAsync(UserCreatedEvent @event) => /* update state */ Task.CompletedTask;
}
```

From this, ApiGeneratR generates the `POST /create-user` endpoint protected by the `User` policy, the
`ICreateUserCommandHandler` interface, the mediator, `Commands.SendAsync(...)` on the client, the broadcast of
`UserCreatedEvent` to everyone in `UserChannel` and the subscription in `UserService`.

## Features

- **Requests:** commands and queries become `POST` endpoints, handler interfaces and typed client methods
- **Events:** real-time events over WebSockets to one user, a tenant or a whole channel, with automatic reconnect
- **Auth:** auth profiles map to ASP.NET Core policies, the caller's identity is injected into requests
- **Compile-time safety:** analyzers check auth profiles and event targets, and a missing event handler does not compile
- **Multi-tenancy:** tenant id from the token, tenant channels and tenant events
- **Configurable:** logging, central exception handling and token checks through `.globalconfig`
- **Documentation:** a Markdown description of the whole API is generated along with the code

## Repository Layout

| Project                      | Role                                                                      |
|:-----------------------------|:--------------------------------------------------------------------------|
| `ApiGeneratR`                | The source generator and analyzers (`netstandard2.0`)                     |
| `Api.Definitions`            | Demo: the shared contract with requests, events and DTOs                  |
| `Core.Application`           | Demo: request handlers                                                    |
| `Core.Domain`                | Demo: domain entities                                                     |
| `Core.Host`                  | Demo: ASP.NET Core host with JWT authentication                           |
| `Infrastructure.Identity`    | Demo: users, passwords and token creation                                 |
| `Infrastructure.Persistence` | Demo: in-memory storage                                                   |
| `Presentation.Web`           | Demo: Blazor Server client with MudBlazor                                 |

## Run the Demo

The demo is a small real-time chat. It needs Docker:

```bash
docker compose up --build
```

Open [http://localhost:5002](http://localhost:5002) and sign in with one of the demo users, for example
`Luke` or `Leia`. The password is `password` for all of them. Open a second browser window with another user to see
messages, unread counters and new users arrive in real time.

All data is kept in memory and resets when the containers restart.

To run it without Docker, start `Core.Host` (port `8080`) and `Presentation.Web` with the .NET 11 SDK.

## Use It in Your Solution

1. Copy the `ApiGeneratR` project into your solution and reference it as an analyzer.
2. Add a `.globalconfig` that names your definitions, handler and client projects.
3. Define requests and events, implement handlers, and register the generated services.

The [documentation](https://khary92.github.io/Framework.ApiGeneratR.Docu/) walks through every step.

## License

[Apache License 2.0](LICENSE)
