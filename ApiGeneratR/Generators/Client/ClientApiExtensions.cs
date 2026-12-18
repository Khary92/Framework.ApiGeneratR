using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using ApiGeneratR.Code.Builder;
using ApiGeneratR.Mapper;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace ApiGeneratR.Generators.Client;

public static class ClientApiExtensions
{
    public static void CreateApiContainer(this SourceProductionContext ctx, string projectNamespace)
    {
        var scb = new SourceCodeBuilder();
        scb.SetUsings([
            "System.Threading.Tasks",
            "System.Collections.Generic",
            "System.Threading"
        ]);
        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope("public interface IApiContainer");
        scb.AddLine("void SetToken(string token);");
        scb.AddLine("string RefreshToken { get; set; }");
        scb.AddLine("IEventSubscriber EventSubscriber { get; }");
        scb.AddLine("IEventPublisher EventPublisher { get; }");
        scb.AddLine("IEventReceiver EventReceiver { get; }");
        scb.AddLine("ICommandSender Commands { get; }");
        scb.AddLine("IQuerySender Queries { get; }");
        scb.EndScope();
        scb.AddLine();
        scb.StartScope(
            "public class ConsumerApi(IEventReceiver eventReceiver, ICommandSender commands, IQuerySender queries, IEventPublisher eventPublisher, IEventSubscriber eventSubscriber) : IApiContainer");
        scb.AddLine("public string RefreshToken { get; set; } = string.Empty;");
        scb.AddLine();
        scb.StartScope("public void SetToken(string token)");
        scb.AddLine("commands.InjectToken(token);");
        scb.AddLine("queries.InjectToken(token);");
        scb.AddLine("eventReceiver.SetToken(token);");
        scb.EndScope();
        scb.AddLine();
        scb.AddLine("public IEventReceiver EventReceiver => eventReceiver;");
        scb.AddLine("public ICommandSender Commands => commands;");
        scb.AddLine("public IQuerySender Queries => queries;");
        scb.AddLine("public IEventPublisher EventPublisher => eventPublisher;");
        scb.AddLine("public IEventSubscriber EventSubscriber => eventSubscriber;");
        scb.EndScope();

        AddSource(ctx, "ApiContainer.g.cs", scb.ToString());
    }

    public static void CreateClientApiExtensions(this SourceProductionContext ctx,
        ImmutableArray<RequestData> requests,
        string projectNamespace)
    {
        var scb = new SourceCodeBuilder();
        scb.SetUsings([
            "System.Threading.Tasks",
            "System.Collections.Generic",
            "System.Threading",
            "Microsoft.Extensions.DependencyInjection"
        ]);
        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope("public static class ApiFacadeExtensions");
        scb.StartScope(
            "public static void AddGeneratedClientApiServices(this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Scoped)");

        scb.AddLine("services.Add(new ServiceDescriptor(typeof(IApiContainer), typeof(ConsumerApi), lifetime));");
        scb.AddLine(
            "services.Add(new ServiceDescriptor(typeof(IEventReceiver), typeof(WebSocketService), lifetime));");
        scb.AddLine(
            "services.Add(new ServiceDescriptor(typeof(ICommandSender), typeof(GeneratedCommandSender), lifetime));");
        scb.AddLine(
            "services.Add(new ServiceDescriptor(typeof(IQuerySender), typeof(GeneratedQuerySender), lifetime));");
        scb.AddLine("services.Add(new ServiceDescriptor(typeof(EventService), typeof(EventService), lifetime));");
        scb.AddLine(
            "services.Add(new ServiceDescriptor(typeof(IEventSubscriber), sp => sp.GetRequiredService<EventService>(), lifetime));");
        scb.AddLine(
            "services.Add(new ServiceDescriptor(typeof(IEventPublisher), sp => sp.GetRequiredService<EventService>(), lifetime));");

        foreach (var request in requests)
        {
            if (request == null) continue;

            scb.AddLine(
                $"services.Add(new ServiceDescriptor(typeof(I{request.RequestShortName}Sender), typeof(Generated{request.RequestShortName}Sender), lifetime));");
        }

        scb.EndScope();
        scb.EndScope();

        AddSource(ctx, "ApiContainerExtensions.g.cs", scb.ToString());
    }


    public static void GenerateWebsocketReceiver(this SourceProductionContext ctx,
        ImmutableArray<EventData> events, string projectNamespace, GlobalOptions options)
    {
        var scb = new SourceCodeBuilder();
        scb.SetUsings([
            "System",
            "System.IO",
            "System.Net.WebSockets",
            "System.Text",
            "System.Text.Json",
            "System.Threading",
            "System.Threading.Tasks",
            "Microsoft.Extensions.Logging"
        ]);

        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.AddLine("public record WebSocketReconnectEvent;");
        scb.AddLine();
        scb.StartScope(
            "public class WebSocketService(global::Microsoft.Extensions.Logging.ILogger<WebSocketService> logger, IEventPublisher eventPublisher) : IEventReceiver ");

        scb.AddLine("private string _token = string.Empty;");
        scb.AddLine("private CancellationTokenSource _cancellationTokenSource = null!;");
        scb.AddLine("private ClientWebSocket _ws = null!;");
        scb.AddLine("private Task _runTask = null!;");
        scb.AddLine("private bool _isReconnect;");
        scb.AddLine();
        scb.StartScope("public void SetToken(string token)");
        scb.AddLine("_token = token;");
        scb.EndScope();
        scb.AddLine();

        scb.StartScope("public async Task ConnectAsync(Uri uri, CancellationToken cancellationToken)");
        scb.AddLine(
            "if (string.IsNullOrEmpty(_token)) throw new InvalidOperationException(\"Token is null or empty.\");");
        scb.AddLine();
        scb.StartScope("if (_runTask != null && !_runTask.IsCompleted)");
        scb.AddLine("logger.LogWarning(\"WebSocket receiver is already running\");");
        scb.AddLine("return;");
        scb.EndScope();
        scb.AddLine();
        scb.AddLine("_cancellationTokenSource?.Dispose();");
        scb.AddLine("_cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);");
        scb.AddLine(
            "var connected = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);");
        scb.AddLine("_runTask = RunAsync(uri, _cancellationTokenSource.Token, connected);");
        scb.AddLine("await connected.Task;");
        scb.EndScope();
        scb.AddLine();

        scb.StartScope("public async Task DisposeAsync()");
        scb.AddLine("var cancellationTokenSource = _cancellationTokenSource;");
        scb.AddLine("cancellationTokenSource?.Cancel();");
        scb.AddLine();
        scb.StartScope("if (_runTask != null)");
        scb.AddLine("await _runTask;");
        scb.EndScope();
        scb.AddLine();
        scb.AddLine("cancellationTokenSource?.Dispose();");
        scb.AddLine("_cancellationTokenSource = null!;");
        scb.AddLine("_runTask = null!;");
        scb.EndScope();
        scb.AddLine();

        scb.StartScope(
            "private async Task RunAsync(Uri uri, CancellationToken cancellationToken, TaskCompletionSource<bool> connected)");
        scb.StartScope("try");
        scb.StartScope("while (!cancellationToken.IsCancellationRequested)");
        scb.StartScope("try");
        scb.AddLine("var webSocket = new ClientWebSocket();");
        scb.AddLine("_ws = webSocket;");
        scb.AddLine("webSocket.Options.CollectHttpResponseDetails = true;");
        scb.AddLine("webSocket.Options.SetRequestHeader(\"Authorization\", $\"Bearer {_token}\");");
        scb.AddLine("await webSocket.ConnectAsync(uri, cancellationToken);");
        scb.AddLine("connected.TrySetResult(true);");
        scb.StartScope("if (_isReconnect)");
        scb.AddLine("await eventPublisher.PublishAsync(new WebSocketReconnectEvent());");
        scb.EndScope();
        scb.AddLine("_isReconnect = true;");
        scb.AddLine("await ReceiveLoop(webSocket, cancellationToken);");
        scb.EndScope();
        scb.StartScope(
            "catch (WebSocketException ex) when (_ws?.HttpStatusCode is global::System.Net.HttpStatusCode.Unauthorized or global::System.Net.HttpStatusCode.Forbidden)");
        scb.AddLine("// The server refuses this token; retrying with the same token can never succeed.");
        scb.AddLine(
            "logger.LogError(ex, \"WebSocket connection refused with {StatusCode}. Not reconnecting.\", (int)_ws!.HttpStatusCode);");
        scb.AddLine(
            "connected.TrySetException(new UnauthorizedAccessException($\"WebSocket connection refused with {(int)_ws.HttpStatusCode}.\", ex));");
        scb.AddLine("return;");
        scb.EndScope();
        scb.StartScope("catch (Exception ex) when (ex is WebSocketException || ex is IOException)");
        scb.AddLine("logger.LogWarning(ex, \"WebSocket connection lost. Reconnecting...\");");
        scb.EndScope();
        scb.StartScope("finally");
        scb.AddLine("_ws?.Dispose();");
        scb.AddLine("_ws = null;");
        scb.EndScope();
        scb.AddLine();
        scb.AddLine("await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);");
        scb.EndScope();
        scb.EndScope();
        scb.StartScope("catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)");
        scb.AddLine("connected.TrySetCanceled(cancellationToken);");
        scb.EndScope();
        scb.StartScope("catch (Exception ex)");
        scb.AddLine("connected.TrySetException(ex);");
        scb.AddLine("logger.LogError(ex, \"WebSocket receiver stopped unexpectedly.\");");
        scb.EndScope();
        scb.EndScope();
        scb.AddLine();

        scb.StartScope(
            "private async Task ReceiveLoop(ClientWebSocket webSocket, CancellationToken cancellationToken)");
        scb.AddLine("var buffer = new byte[1024 * 4];");
        scb.StartScope("while (webSocket.State == WebSocketState.Open)");
        scb.AddLine("using var ms = new MemoryStream();");
        scb.AddLine("WebSocketReceiveResult result;");
        scb.StartScope("do");
        scb.AddLine("result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);");
        scb.AddLine("ms.Write(buffer, 0, result.Count);");
        scb.EndScope(" while (!result.EndOfMessage);");
        scb.AddLine();
        scb.AddLine("if (result.MessageType == WebSocketMessageType.Close) break;");
        scb.AddLine("if (result.MessageType != WebSocketMessageType.Text) continue;");
        scb.AddLine("ms.Seek(0, SeekOrigin.Begin);");
        scb.AddLine("using var reader = new StreamReader(ms, Encoding.UTF8);");
        scb.AddLine("var message = await reader.ReadToEndAsync();");
        scb.AddLine();
        scb.AddLine("var eventEnvelope = JsonSerializer.Deserialize<EventEnvelope>(message);");

        if (options.IsLogApiClient)
        {
            scb.StartScope("if (eventEnvelope == null)");
            scb.AddLine("logger.LogDebug(\"Received an event but deserialization failed\");");
            scb.AddLine("continue;");
            scb.EndScope();
            scb.AddLine();
            scb.AddLine("await PublishEvent(eventEnvelope);");
        }
        else
        {
            scb.AddLine("if (eventEnvelope != null) await PublishEvent(eventEnvelope);");
        }

        scb.EndScope();
        scb.EndScope();
        scb.AddLine();

        scb.StartScope("private async Task PublishEvent(EventEnvelope envelope)");
        scb.StartScope("switch (envelope.Type)");

        foreach (var eventType in events)
        {
            if (eventType == null) continue;

            scb.AddLine($"case \"{eventType.EventType}\":");
            if (options.IsLogApiClient)
                scb.AddIndentedLine($"logger.LogDebug(\"Received an event of type {eventType.EventType}\");");

            scb.AddIndentedLine(
                $"await eventPublisher.PublishAsync(JsonSerializer.Deserialize<{eventType.FullTypeName}>(envelope.Payload)!);");
            scb.AddLine("break;");
        }

        scb.EndScope();
        scb.EndScope();
        scb.EndScope();

        AddSource(ctx, "WebSocketService.g.cs", scb.ToString());
    }

    public static void CreateTokenInjectorBaseClass(this SourceProductionContext context, string projectNamespace)
    {
        var scb = new SourceCodeBuilder();

        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope("public abstract class TokenInjection");
        scb.AddLine("private string _token = string.Empty;");
        scb.AddLine("protected string Token => _token;");
        scb.AddLine();
        scb.StartScope("public void SetToken(string token)");
        scb.AddLine("_token = token;");
        scb.EndScope();
        scb.EndScope();

        AddSource(context, "TokenInjection.g.cs", scb.ToString());
    }

    public static void CreateAtomicRequestSenderWithInterfaces(this SourceProductionContext context,
        ImmutableArray<RequestData> requests, string projectNamespace, GlobalOptions options)
    {
        foreach (var request in requests)
        {
            var scb = new SourceCodeBuilder();
            scb.SetUsings([
                "System.Net.Http.Headers",
                "System.Net.Http.Json"
            ]);

            if (options.IsLogApiClient) scb.AddUsing("Microsoft.Extensions.Logging");

            scb.SetNamespace($"{projectNamespace}.Generated");

            scb.StartScope($"public interface I{request.RequestShortName}Sender");
            scb.AddLine(
                $"Task<{request.ReturnValueFullName}> SendAsync({request.RequestFullName} {request.CqsType.ToLower()}, CancellationToken ct = default);");
            scb.EndScope();
            scb.AddLine();

            scb.StartScope(
                $"public class Generated{request.RequestShortName}Sender(IApiClient http{(options.IsLogApiClient ? $", ILogger<Generated{request.RequestShortName}Sender> logger" : string.Empty)}) : TokenInjection, I{request.RequestShortName}Sender");

            scb.StartScope(
                $"public async Task<{request.ReturnValueFullName}> SendAsync({request.RequestFullName} command, CancellationToken ct = default)");

            if (options.IsLogApiClient)
            {
                scb.AddLine("logger.LogDebug(\"Sending request \" + command.ToString());");
                scb.AddLine();
            }

            if (request.AuthPolicy == "AllowAnonymous")
            {
                scb.AddLine($"var response = await http.Client.PostAsJsonAsync(\"{request.Route}\", command);");
                scb.AddLine();
                scb.AddLine("response.EnsureSuccessStatusCode();");
                scb.AddLine();
                AddReadResponse(scb, request);
                scb.EndScope();
            }
            else
            {
                if (options.IsThrowingOnMissingToken)
                {
                    scb.AddLine("if (string.IsNullOrEmpty(Token))");
                    scb.AddIndentedLine(
                        "throw new InvalidOperationException(\"Token is null or empty. Make sure you are logged in.\");");
                    scb.AddLine();
                }

                scb.StartScope(
                    $"var httpRequest = new HttpRequestMessage(System.Net.Http.HttpMethod.Post, \"{request.Route}\");");
                scb.AddLine("httpRequest.Content = JsonContent.Create(command);");
                scb.EndScope();
                scb.AddLine();
                scb.AddLine("httpRequest.Headers.Authorization = new AuthenticationHeaderValue(\"Bearer\", Token);");
                scb.AddLine();
                scb.AddLine("var response = await http.Client.SendAsync(httpRequest, ct);");
                scb.AddLine();
                scb.AddLine("response.EnsureSuccessStatusCode();");
                AddReadResponse(scb, request);
                scb.EndScope();
            }

            scb.EndScope();

            AddSource(context, $"Generated{request.RequestShortName}Sender.g.cs", scb.ToString());
        }
    }

    public static void CreateCommandSenderFacade(this SourceProductionContext context,
        ImmutableArray<RequestData> requests, string projectNamespace)
    {
        context.InternalCreateRequestSenderFacades(requests, projectNamespace, "Command");
    }

    private static void AddReadResponse(SourceCodeBuilder scb, RequestData request)
    {
        scb.AddLine("var json = await response.Content.ReadAsByteArrayAsync(ct);");
        scb.AddLine(
            $"return global::System.Text.Json.JsonSerializer.Deserialize<{request.ReturnValueFullName}>(json, global::System.Text.Json.JsonSerializerOptions.Web)!;");
    }

    public static void CreateQuerySenderFacade(this SourceProductionContext context,
        ImmutableArray<RequestData> requests, string projectNamespace)
    {
        context.InternalCreateRequestSenderFacades(requests, projectNamespace, "Query");
    }

    private static void InternalCreateRequestSenderFacades(this SourceProductionContext context,
        ImmutableArray<RequestData> requests, string projectNamespace, string type)
    {
        var scb = new SourceCodeBuilder();
        scb.SetUsings([
            "System.Net.Http.Headers",
            "System.Net.Http.Json"
        ]);
        scb.SetNamespace($"{projectNamespace}.Generated");

        var typedRequests = requests.Where(r => r.CqsType == type).ToImmutableList();

        var interfaceSignature = $"public interface I{type}Sender : ";

        foreach (var request in typedRequests)
        {
            if (request == typedRequests.Last())
            {
                interfaceSignature += $" I{request.RequestShortName}Sender";
                continue;
            }

            interfaceSignature += $" I{request.RequestShortName}Sender, ";
        }

        scb.StartScope(interfaceSignature);
        scb.AddLine("void InjectToken(string token);");
        scb.EndScope();
        scb.AddLine();

        var classSignature = $"public class Generated{type}Sender(";

        foreach (var request in typedRequests)
        {
            if (request == typedRequests.Last())
            {
                classSignature +=
                    $" I{request.RequestShortName}Sender {request.RequestShortName.ToLower()}sender) : I{type}Sender";
                continue;
            }

            classSignature += $" I{request.RequestShortName}Sender {request.RequestShortName.ToLower()}sender,";
        }

        scb.StartScope(classSignature);

        var tokenInjections = new List<string>();
        foreach (var request in requests.Where(r => r.CqsType == type))
        {
            scb.AddLine(
                $"public async Task<{request.ReturnValueFullName}> SendAsync({request.RequestFullName} query, CancellationToken ct = default) => await {request.RequestShortName.ToLower()}sender.SendAsync(query, ct);");
            tokenInjections.Add($"({request.RequestShortName.ToLower()}sender as TokenInjection)?.SetToken(token);");
        }

        scb.AddLine();
        scb.StartScope("public void InjectToken(string token)");
        foreach (var tokenInjection in tokenInjections) scb.AddLine(tokenInjection);
        scb.EndScope();
        scb.AddLine();

        scb.EndScope();

        AddSource(context, $"{type}Sender.g.cs", scb.ToString());
    }

    public static void CreateWebsocketInterface(this SourceProductionContext context, string projectNamespace)
    {
        var scb = new SourceCodeBuilder();

        scb.SetUsings(["System.Net.Http"]);
        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope("public interface IEventReceiver");
        scb.AddLine("void SetToken(string _token);");
        scb.AddLine("Task ConnectAsync(Uri webSocketUri, CancellationToken ctsToken);");
        scb.AddLine("Task DisposeAsync();");
        scb.EndScope();

        AddSource(context, "IEventReceiver.g.cs", scb.ToString());
    }

    public static void CreateApiClientWithInterface(this SourceProductionContext context, string projectNamespace)
    {
        var scb = new SourceCodeBuilder();
        scb.SetUsings(["System.Net.Http"]);
        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope("public interface IApiClient");
        scb.AddLine("HttpClient Client { get; }");
        scb.EndScope();
        scb.AddLine();
        scb.StartScope("public class ApiHttpClient(HttpClient client) : IApiClient");
        scb.AddLine("public HttpClient Client => client;");
        scb.EndScope();

        AddSource(context, "ApiClient.g.cs", scb.ToString());
    }

    public static void CreateEventBusWithInterfaces(this SourceProductionContext context, string? projectNamespace,
        GlobalOptions options)
    {
        if (projectNamespace != options.DefinitionsProject) return;

        var scb = new SourceCodeBuilder();

        scb.SetNamespace($"{projectNamespace}.Generated");
        scb.StartScope("public interface IEventPublisher");
        scb.AddLine("Task PublishAsync<TEvent>(TEvent @event) where TEvent : class;");
        scb.EndScope();
        scb.AddLine();
        scb.StartScope("public interface IEventSubscriber");
        scb.AddLine("Task Subscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : class;");
        scb.AddLine("void Unsubscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : class;");
        scb.EndScope();
        scb.AddLine();
        scb.StartScope("public class EventService : IEventSubscriber, IEventPublisher");
        scb.AddLine("private readonly Dictionary<Type, List<Delegate>> _handlers = new();");
        scb.AddLine("private readonly Lock _lock = new();");
        scb.StartScope("public async Task PublishAsync<TEvent>(TEvent @event) where TEvent : class");
        scb.AddLine("List<Delegate> handlersCopy;");
        scb.AddLine();
        scb.StartScope("lock (_lock)");
        scb.AddLine("if (!_handlers.TryGetValue(typeof(TEvent), out var handlers)) return;");
        scb.AddLine("handlersCopy = new List<Delegate>(handlers);");
        scb.EndScope();
        scb.AddLine();
        scb.AddLine("var tasks = handlersCopy.Cast<Func<TEvent, Task>>().Select(h => h(@event));");
        scb.AddLine("await Task.WhenAll(tasks);");
        scb.EndScope();
        scb.AddLine();
        scb.StartScope("public Task Subscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : class");
        scb.StartScope("lock (_lock)");
        scb.StartScope("if (!_handlers.TryGetValue(typeof(TEvent), out var handlers))");
        scb.AddLine("handlers = [];");
        scb.AddLine("_handlers[typeof(TEvent)] = handlers;");
        scb.EndScope();
        scb.AddLine();
        scb.AddLine("handlers.Add(handler);");
        scb.EndScope();
        scb.AddLine("return Task.CompletedTask;");
        scb.EndScope();
        scb.AddLine();
        scb.StartScope("public void Unsubscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : class");
        scb.StartScope("lock (_lock)");
        scb.StartScope("if (!_handlers.TryGetValue(typeof(TEvent), out var handlers)) return;");
        scb.AddLine();
        scb.AddLine("handlers.Remove(handler);");
        scb.AddLine();
        scb.AddLine("if (handlers.Count == 0) _handlers.Remove(typeof(TEvent));");
        scb.EndScope();
        scb.EndScope();
        scb.EndScope();
        scb.EndScope();

        AddSource(context, "EventBus.g.cs", scb.ToString());
    }

    private static void AddSource(SourceProductionContext context, string fileName, string sourceCode)
    {
        context.AddSource(fileName, SourceText.From(sourceCode, Encoding.UTF8));
    }
}