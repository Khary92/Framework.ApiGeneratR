using System;
using System.Linq;
using System.Text;
using ApiGeneratR.Code.Builder;
using ApiGeneratR.Helpers;
using ApiGeneratR.Mapper;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace ApiGeneratR.Generators.Server;

[Generator(LanguageNames.CSharp)]
public class WebSocketGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var assemblyName = context.CompilationProvider
            .Select(static (compilation, _) => compilation.AssemblyName);

        var combined = assemblyName.Combine(context.GetGlobalOptions());

        context.RegisterSourceOutput(combined,
            static (spc, combined) =>
            {
                try
                {
                    Execute(spc, combined.Left, combined.Right);
                }
                catch (Exception ex)
                {
                    spc.ReportDiagnostic(Diagnostic.Create(
                        new DiagnosticDescriptor(
                            "GEN001",
                            "WebSocketGenerator Error",
                            "Error generating websocket code: {0}",
                            "Generator",
                            DiagnosticSeverity.Error,
                            true),
                        Location.None,
                        ex.Message));
                }
            });
    }

    private static void Execute(
        SourceProductionContext context,
        string? projectNamespace,
        GlobalOptions options)
    {
        if (projectNamespace != options.DefinitionsProject)
            return;

        ExecuteSocketConnectionServiceGeneration(context, projectNamespace, options);
        ExecuteExtensionsGeneration(context, projectNamespace, options);
        ExecuteEnvelopeGeneration(context, projectNamespace);
        ExecuteInterfaceGeneration(context, projectNamespace, options);
        ExecuteEventInterfaceGeneration(context, projectNamespace);
    }

    private static void ExecuteInterfaceGeneration(
        SourceProductionContext context,
        string projectNamespace,
        GlobalOptions options)
    {
        var scb = new SourceCodeBuilder();

        scb.SetUsings([
            "System",
            "System.Collections.Concurrent",
            "System.Collections.Generic",
            "System.Net.WebSockets",
            "System.Threading",
            "System.Threading.Tasks"
        ]);

        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope("public interface IEventSender");

        foreach (var channel in options.CommunicationChannels)
        {
            scb.AddLine(
                $"Task Handle{channel.Channel}ConnectionAsync(WebSocket webSocket, string identityId, Guid tenantId, CancellationToken ct = default);");

            scb.AddLine(
                $"Task SendTo{channel.Channel}Async(EventEnvelope envelope, CancellationToken ct = default);");
        }

        scb.AddLine(
            "Task SendToIdAsync(EventEnvelope envelope, Guid targetId, CancellationToken ct = default);");

        scb.AddLine(
            "Task SendToTenantMembersAsync(EventEnvelope envelope, Guid tenantId, CancellationToken ct = default);");

        scb.AddLine(
            "Task BroadcastAsync(EventEnvelope envelope, CancellationToken ct = default);");

        scb.AddLine(
            "Task PublishAsync<TEvent>(TEvent @event) where TEvent : class;");

        scb.EndScope();
        scb.AddLine();

        context.AddSource(
            "IEventSender.g.cs",
            SourceText.From(scb.ToString(), Encoding.UTF8));

        scb = new SourceCodeBuilder();

        scb.SetUsings([
            "System.Threading.Tasks"
        ]);

        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope("public interface IIdentityIdMapper");
        scb.AddLine("Task<string> GetUserIdByIdentityId(string identityId);");
        scb.EndScope();

        context.AddSource(
            "IIdentityIdMapper.g.cs",
            SourceText.From(scb.ToString(), Encoding.UTF8));
    }

    private static void ExecuteEnvelopeGeneration(
        SourceProductionContext context,
        string projectNamespace)
    {
        var scb = new SourceCodeBuilder();

        scb.SetUsings(["System"]);
        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope(
            "public class EventEnvelope(string type, string payload, DateTimeOffset timestamp)");

        scb.AddLine("public string Type { get; set; } = type;");
        scb.AddLine("public string Payload { get; set; } = payload;");
        scb.AddLine("public DateTimeOffset Timestamp { get; set; } = timestamp;");

        scb.EndScope();

        context.AddSource(
            "EventEnvelope.g.cs",
            SourceText.From(scb.ToString(), Encoding.UTF8));
    }

    private static void ExecuteEventInterfaceGeneration(
        SourceProductionContext context,
        string projectNamespace)
    {
        var scb = new SourceCodeBuilder();

        scb.SetUsings(["System.Threading.Tasks"]);
        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope("public interface IWebsocketEvent");
        scb.AddLine("Task Send(IEventSender eventSender);");
        scb.EndScope();

        context.AddSource(
            "WebsocketEventInterface.g.cs",
            SourceText.From(scb.ToString(), Encoding.UTF8));
    }

    private static void ExecuteExtensionsGeneration(
        SourceProductionContext context,
        string projectNamespace,
        GlobalOptions options)
    {
        var scb = new SourceCodeBuilder();

        scb.SetUsings([
            "System",
            "ApiGeneratR.Statics",
            "Microsoft.Extensions.DependencyInjection",
            "Microsoft.AspNetCore.Builder",
            "Microsoft.AspNetCore.Http",
            "System.Linq",
            "System.Security.Claims"
        ]);

        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope("public static class SocketServiceExtensions");

        scb.StartScope(
            "public static void AddGeneratedSocketConnectionService(this IServiceCollection services)");

        scb.AddLine("services.AddSingleton<IEventPublisher, EventService>();");
        scb.AddLine("services.AddSingleton<IEventSender, SocketConnectionService>();");

        scb.EndScope();
        scb.AddLine();

        scb.StartScope(
            "public static void MapGeneratedWebSocketEndpoint(this WebApplication app)");

        scb.AddLine(
            "var eventWebSocketHandler = app.Services.GetRequiredService<IEventSender>();");

        foreach (var channel in options.CommunicationChannels)
        {
            if (!options.AuthProfiles.Contains(channel.AuthProfile))
                throw new Exception(
                    "Auth profile not found for channel: " + channel.Channel);

            scb.StartScope(
                $"app.MapGet(\"/ws/events/{channel.Channel.ToLowerInvariant()}\", async context =>");

            scb.StartScope("if (context.WebSockets.IsWebSocketRequest)");

            scb.AddLine(
                "var webSocket = await context.WebSockets.AcceptWebSocketAsync();");

            scb.AddLine(
                "var tenantIdString = context.User.FindFirst(ClaimStatics.TenantId)?.Value;");

            scb.AddLine(
                "var tenantId = Guid.TryParse(tenantIdString, out var parsedTenantId) ? parsedTenantId : Guid.Empty;");

            scb.AddLine(
                $"await eventWebSocketHandler.Handle{channel.Channel}ConnectionAsync(webSocket, context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty, tenantId, context.RequestAborted);");

            scb.EndScope();

            scb.StartScope("else");
            scb.AddLine("context.Response.StatusCode = 400;");
            scb.EndScope();

            scb.EndScope(
                $").RequireAuthorization(\"{channel.AuthProfile}\");");
        }

        scb.EndScope();
        scb.EndScope();

        context.AddSource(
            "SocketConnectionExtensions.g.cs",
            SourceText.From(scb.ToString(), Encoding.UTF8));
    }

    private static void AddChannel(
        SourceCodeBuilder scb,
        string channel,
        GlobalOptions options)
    {
        scb.AddLine(
            $"private readonly ConcurrentDictionary<string, ConcurrentDictionary<WebSocket, byte>> _connections{channel} = new();");

        scb.AddLine();

        scb.StartScope(
            $"public async Task Handle{channel}ConnectionAsync(WebSocket webSocket, string identityId, Guid tenantId, CancellationToken ct = default)");

        if (channel == "TenantChannel")
        {
            scb.StartScope("if (tenantId == Guid.Empty)");

            scb.AddLine(
                "await CloseSocketAsync(webSocket, WebSocketCloseStatus.PolicyViolation, \"Missing tenantId\");");

            scb.AddLine("return;");

            scb.EndScope();
        }

        scb.StartScope("if (webSocket.State != WebSocketState.Open)");
        scb.AddLine("return;");
        scb.EndScope();

        scb.AddLine("string? userId;");

        scb.StartScope("using (var scope = serviceProvider.CreateScope())");

        scb.AddLine(
            "var mapper = scope.ServiceProvider.GetRequiredService<IIdentityIdMapper>();");

        scb.AddLine(
            "userId = await mapper.GetUserIdByIdentityId(identityId);");

        scb.EndScope();

        scb.StartScope("if (string.IsNullOrWhiteSpace(userId))");

        scb.AddLine(
            "await CloseSocketAsync(webSocket, WebSocketCloseStatus.PolicyViolation, \"User is not registered\");");

        scb.AddLine("return;");

        scb.EndScope();

        scb.AddLine(
            "var connectionKey = Guid.TryParse(userId, out var parsedUserId) ? parsedUserId.ToString() : userId;");

        scb.AddLine();

        scb.AddLine(
            $"var channelSockets = _connections{channel}.GetOrAdd(connectionKey, static _ => new ConcurrentDictionary<WebSocket, byte>());");

        scb.StartScope("lock (_connectionSync)");

        scb.AddLine("channelSockets.TryAdd(webSocket, 0);");

        scb.AddLine(
            "_connectionsByUserId.GetOrAdd(connectionKey, static _ => new ConcurrentDictionary<WebSocket, byte>()).TryAdd(webSocket, 0);");

        if (channel == "TenantChannel")
            scb.AddLine(
                "_tenantConnectionsByTenantId.GetOrAdd(tenantId, static _ => new ConcurrentDictionary<WebSocket, byte>()).TryAdd(webSocket, 0);");

        scb.AddLine(
            "_socketLocks.TryAdd(webSocket, new SemaphoreSlim(1, 1));");

        scb.EndScope();

        if (options.IsLogWebsockets)
            scb.AddLine(
                $"logger.LogDebug(\"WebSocket connected. UserId: {{UserId}}, Channel: {channel}\", userId);");

        scb.AddLine("var buffer = new byte[4 * 1024];");

        scb.StartScope("try");

        scb.StartScope(
            "while (!ct.IsCancellationRequested && webSocket.State == WebSocketState.Open)");

        scb.AddLine(
            "var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);");

        scb.StartScope(
            "if (result.MessageType == WebSocketMessageType.Close)");

        scb.AddLine(
            "await webSocket.CloseOutputAsync(result.CloseStatus ?? WebSocketCloseStatus.NormalClosure, result.CloseStatusDescription, CancellationToken.None);");

        scb.AddLine("break;");

        scb.EndScope();
        scb.EndScope();
        scb.EndScope();

        scb.StartScope(
            "catch (OperationCanceledException) when (ct.IsCancellationRequested)");

        scb.AddLine(
            "// The HTTP request or application is shutting down.");

        scb.EndScope();

        scb.StartScope("catch (WebSocketException ex)");

        scb.AddLine(
            $"logger.LogDebug(ex, \"WebSocket disconnected. UserId: {{UserId}}, Channel: {channel}\", userId);");

        scb.EndScope();

        scb.StartScope("catch (Exception ex)");

        scb.AddLine(
            $"logger.LogError(ex, \"Unexpected WebSocket error. UserId: {{UserId}}, Channel: {channel}\", userId);");

        scb.EndScope();

        scb.StartScope("finally");

        scb.StartScope("lock (_connectionSync)");

        scb.AddLine(
            $"RemoveSocketFromMap(_connections{channel}, connectionKey, webSocket);");

        scb.AddLine(
            "RemoveSocketFromMap(_connectionsByUserId, connectionKey, webSocket);");

        if (channel == "TenantChannel")
            scb.AddLine(
                "RemoveSocketFromMap(_tenantConnectionsByTenantId, tenantId, webSocket);");

        scb.AddLine("_socketLocks.TryRemove(webSocket, out _);");

        scb.EndScope();

        scb.AddLine(
            "await CloseSocketAsync(webSocket, WebSocketCloseStatus.NormalClosure, \"Connection closed\");");

        if (options.IsLogWebsockets)
            scb.AddLine(
                $"logger.LogDebug(\"WebSocket removed. UserId: {{UserId}}, Channel: {channel}\", userId);");

        scb.EndScope();
        scb.EndScope();

        scb.AddLine();

        scb.StartScope(
            $"public async Task SendTo{channel}Async(EventEnvelope eventEnvelope, CancellationToken ct = default)");

        scb.AddLine("ArgumentNullException.ThrowIfNull(eventEnvelope);");
        scb.AddLine("ct.ThrowIfCancellationRequested();");

        if (options.IsLogWebsockets)
            scb.AddLine(
                $"logger.LogDebug(\"Broadcasting event {{EventType}} to channel {channel}\", eventEnvelope.Type);");

        scb.AddLine(
            $"var sockets = _connections{channel}.Values.SelectMany(static value => value.Keys).ToArray();");

        scb.AddLine(
            "await SendToSocketsAsync(sockets, eventEnvelope, ct).ConfigureAwait(false);");

        scb.EndScope();
        scb.AddLine();
    }

    private static void ExecuteSocketConnectionServiceGeneration(
        SourceProductionContext context,
        string projectNamespace,
        GlobalOptions options)
    {
        var scb = new SourceCodeBuilder();

        scb.AddLine("#nullable enable");

        scb.SetUsings([
            "System",
            "System.Collections.Concurrent",
            "System.Collections.Generic",
            "System.Linq",
            "System.Net.WebSockets",
            "System.Text",
            "System.Text.Json",
            "System.Threading",
            "System.Threading.Tasks",
            "Microsoft.Extensions.DependencyInjection",
            "Microsoft.Extensions.Logging"
        ]);

        scb.SetNamespace($"{projectNamespace}.Generated");

        scb.StartScope(
            "public class SocketConnectionService(IServiceProvider serviceProvider, ILogger<SocketConnectionService> logger, IEventPublisher eventPublisher) : IEventSender");

        scb.AddLine("private readonly object _connectionSync = new();");

        scb.StartScope("public Task PublishAsync<TEvent>(TEvent @event) where TEvent : class");
        scb.AddLine("ArgumentNullException.ThrowIfNull(@event);");
        scb.AddLine("return eventPublisher.PublishAsync(@event);");
        scb.EndScope();

        scb.AddLine(
            "private readonly ConcurrentDictionary<string, ConcurrentDictionary<WebSocket, byte>> _connectionsByUserId = new();");

        scb.AddLine(
            "private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<WebSocket, byte>> _tenantConnectionsByTenantId = new();");

        scb.AddLine(
            "private readonly ConcurrentDictionary<WebSocket, SemaphoreSlim> _socketLocks = new();");

        scb.AddLine();

        foreach (var channel in options.CommunicationChannels) AddChannel(scb, channel.Channel, options);

        scb.StartScope(
            "private static void RemoveSocketFromMap<TKey>(ConcurrentDictionary<TKey, ConcurrentDictionary<WebSocket, byte>> map, TKey key, WebSocket socket) where TKey : notnull");

        scb.StartScope(
            "if (!map.TryGetValue(key, out var sockets))");

        scb.AddLine("return;");

        scb.EndScope();

        scb.AddLine("sockets.TryRemove(socket, out _);");

        scb.StartScope("if (sockets.IsEmpty)");

        scb.AddLine(
            "((ICollection<KeyValuePair<TKey, ConcurrentDictionary<WebSocket, byte>>>)map).Remove(new KeyValuePair<TKey, ConcurrentDictionary<WebSocket, byte>>(key, sockets));");

        scb.EndScope();
        scb.EndScope();

        scb.AddLine();

        scb.StartScope(
            "private async Task<int> SendToSocketsAsync(IEnumerable<WebSocket> sockets, EventEnvelope envelope, CancellationToken ct)");

        scb.AddLine("ct.ThrowIfCancellationRequested();");

        scb.AddLine(
            "var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope));");

        scb.AddLine("var segment = new ArraySegment<byte>(payload);");

        scb.AddLine(
            "var sendTasks = sockets.Distinct().Select(async socket =>");

        scb.AddLine("{");

        scb.AddLine(
            "    if (!_socketLocks.TryGetValue(socket, out var semaphore)) return false;");

        scb.AddLine("    var lockTaken = false;");

        scb.AddLine("    try");

        scb.AddLine("    {");

        scb.AddLine(
            "        await semaphore.WaitAsync(ct).ConfigureAwait(false);");

        scb.AddLine("        lockTaken = true;");

        scb.AddLine(
            "        if (socket.State != WebSocketState.Open) return false;");

        scb.AddLine(
            "        await socket.SendAsync(segment, WebSocketMessageType.Text, true, ct).ConfigureAwait(false);");

        scb.AddLine("        return true;");

        scb.AddLine("    }");

        scb.AddLine(
            "    catch (OperationCanceledException) when (ct.IsCancellationRequested)");

        scb.AddLine("    {");

        scb.AddLine("        throw;");

        scb.AddLine("    }");

        scb.AddLine("    catch (Exception ex)");

        scb.AddLine("    {");

        scb.AddLine(
            "        logger.LogWarning(ex, \"WebSocket send failed.\");");

        scb.AddLine("        return false;");

        scb.AddLine("    }");

        scb.AddLine("    finally");

        scb.AddLine("    {");

        scb.AddLine(
            "        if (lockTaken) semaphore.Release();");

        scb.AddLine("    }");

        scb.AddLine("});");

        scb.AddLine(
            "var results = await Task.WhenAll(sendTasks).ConfigureAwait(false);");

        scb.AddLine(
            "return results.Count(static sent => sent);");

        scb.EndScope();

        scb.AddLine();

        scb.StartScope(
            "private static async Task CloseSocketAsync(WebSocket socket, WebSocketCloseStatus status, string description)");

        scb.StartScope("try");

        scb.StartScope(
            "if (socket.State == WebSocketState.Open)");

        scb.AddLine(
            "await socket.CloseAsync(status, description, CancellationToken.None).ConfigureAwait(false);");

        scb.EndScope();

        scb.StartScope(
            "else if (socket.State == WebSocketState.CloseReceived)");

        scb.AddLine(
            "await socket.CloseOutputAsync(status, description, CancellationToken.None).ConfigureAwait(false);");

        scb.EndScope();

        scb.StartScope(
            "else if (socket.State == WebSocketState.CloseSent)");

        scb.AddLine(
            "// The peer has not completed the close handshake.");

        scb.EndScope();

        scb.EndScope();

        scb.StartScope("catch (WebSocketException)");

        scb.AddLine(
            "// The transport may already be gone.");

        scb.EndScope();

        scb.StartScope("catch (ObjectDisposedException)");

        scb.AddLine(
            "// The socket was disposed by the hosting pipeline.");

        scb.EndScope();

        scb.StartScope("catch (InvalidOperationException)");

        scb.AddLine(
            "// The socket state changed while closing.");

        scb.EndScope();

        scb.EndScope();

        scb.AddLine();

        // Send to a specific user.

        scb.StartScope(
            "public async Task SendToIdAsync(EventEnvelope envelope, Guid targetId, CancellationToken ct = default)");

        scb.AddLine(
            "ArgumentNullException.ThrowIfNull(envelope);");

        scb.AddLine("ct.ThrowIfCancellationRequested();");

        scb.AddLine(
            "var sockets = _connectionsByUserId.TryGetValue(targetId.ToString(), out var userSockets)");

        scb.AddLine(
            "    ? userSockets.Keys.ToArray()");

        scb.AddLine(
            "    : Array.Empty<WebSocket>();");

        scb.AddLine(
            "await SendToSocketsAsync(sockets, envelope, ct).ConfigureAwait(false);");

        scb.EndScope();

        scb.AddLine();

        // Send to all members of a tenant.

        scb.StartScope(
            "public async Task SendToTenantMembersAsync(EventEnvelope envelope, Guid tenantId, CancellationToken ct = default)");

        scb.AddLine(
            "ArgumentNullException.ThrowIfNull(envelope);");

        scb.AddLine("ct.ThrowIfCancellationRequested();");

        scb.AddLine(
            "var sockets = _tenantConnectionsByTenantId.TryGetValue(tenantId, out var tenantSockets)");

        scb.AddLine(
            "    ? tenantSockets.Keys.ToArray()");

        scb.AddLine(
            "    : Array.Empty<WebSocket>();");

        scb.AddLine(
            "await SendToSocketsAsync(sockets, envelope, ct).ConfigureAwait(false);");

        scb.EndScope();

        scb.AddLine();

        // Broadcast.

        scb.StartScope(
            "public async Task BroadcastAsync(EventEnvelope eventEnvelope, CancellationToken ct = default)");

        scb.AddLine(
            "ArgumentNullException.ThrowIfNull(eventEnvelope);");

        scb.AddLine("ct.ThrowIfCancellationRequested();");

        foreach (var channel in options.CommunicationChannels)
            scb.AddLine(
                $"await SendTo{channel.Channel}Async(eventEnvelope, ct).ConfigureAwait(false);");

        scb.EndScope();
        scb.EndScope();
        context.AddSource(
            "SocketConnectionService.g.cs",
            SourceText.From(scb.ToString(), Encoding.UTF8));
    }
}