using System;
using System.Collections.Immutable;
using System.Linq;
using ApiGeneratR.Mapper;
using Microsoft.CodeAnalysis;

namespace ApiGeneratR.Helpers;

public static class OptionsReader
{
    public static IncrementalValueProvider<GlobalOptions> GetGlobalOptions(
        this IncrementalGeneratorInitializationContext context)
    {
        return context.AnalyzerConfigOptionsProvider
            .Select((options, _) =>
            {
                options.GlobalOptions.TryGetValue("apigeneratr_project_clients", out var clientProjects);

                options.GlobalOptions.TryGetValue("apigeneratr_auth_profiles", out var authProfilesFromConfig);

                options.GlobalOptions.TryGetValue("apigeneratr_project_definitions", out var definitionsProject);

                options.GlobalOptions.TryGetValue("apigeneratr_project_handler", out var handlerProject);

                options.GlobalOptions.TryGetValue("apigeneratr_log_mediator", out var isLogMediator);

                options.GlobalOptions.TryGetValue("apigeneratr_log_websocket", out var isLogWebsocket);

                options.GlobalOptions.TryGetValue("apigeneratr_log_clientapi", out var isLogClientApi);

                options.GlobalOptions.TryGetValue("apigeneratr_com_channels", out var comChannels);

                options.GlobalOptions.TryGetValue("apigeneratr_throws_on_missing_token",
                    out var isThrowingOnMissingToken);

                options.GlobalOptions.TryGetValue("apigeneratr_mediator_exception_handler",
                    out var isHandlingExceptions);

                if (comChannels == null)
                    throw new InvalidOperationException("Missing global config entry for communication channels!");

                var channels = comChannels.Split(',');

                var arrayBuilder = ImmutableArray.CreateBuilder<ChannelData>();
                foreach (var channel in channels)
                {
                    var data = channel.Split(':');
                    arrayBuilder.Add(new ChannelData(data[0], data[1]));
                }

                var authProfiles = authProfilesFromConfig?.Split(',').ToList() ?? [];
                authProfiles.Add("AllowAnonymous");

                return new GlobalOptions(
                    arrayBuilder.ToImmutableArray(),
                    clientProjects == null
                        ? ["Missing global config entry for client projects!"]
                        : clientProjects.Split(','),
                    authProfiles.ToArray(),
                    definitionsProject ?? "Missing global config entry for definitions project!",
                    handlerProject ?? "Missing global config entry for request handler project!",
                    isLogMediator == "true",
                    isLogWebsocket == "true",
                    isLogClientApi == "true",
                    isThrowingOnMissingToken == "true",
                    isHandlingExceptions == "true");
            });
    }
}