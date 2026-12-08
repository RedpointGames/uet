namespace UET.Commands.Internal.InstallPlatformSdk
{
    using Microsoft.Extensions.Logging;
    using Redpoint.CommandLine;
    using Redpoint.IO;
    using Redpoint.PathResolution;
    using Redpoint.ProcessExecution;
    using Redpoint.Reservation;
    using Redpoint.Uet.CommonPaths;
    using Redpoint.Uet.SdkManagement;
    using Redpoint.Uet.SdkManagement.Sdk.Discovery;
    using System;
    using System.CommandLine;
    using System.CommandLine.Invocation;
    using System.Security.Principal;
    using System.Text.Encodings.Web;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;

    internal sealed class VsExtendCommand : ICommandDescriptorProvider<UetGlobalCommandContext>
    {
        public static CommandDescriptor<UetGlobalCommandContext> Descriptor => UetCommandDescriptor.NewBuilder()
            .WithInstance<VsExtendCommandInstance>()
            .WithCommand(
                builder =>
                {
                    return new Command("vs-extend");
                })
            .Build();

        private sealed class VsExtendCommandInstance : ICommandInstance
        {
            private readonly ILogger<VsExtendCommandInstance> _logger;

            public VsExtendCommandInstance(
                ILogger<VsExtendCommandInstance> logger)
            {
                _logger = logger;
            }

            public async Task<int> ExecuteAsync(ICommandInvocationContext context)
            {
                if (!OperatingSystem.IsWindows())
                {
                    _logger.LogError("This command is only supported on Windows.");
                    return 1;
                }

                using (var identity = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(identity);
                    if (!principal.IsInRole(WindowsBuiltInRole.Administrator))
                    {
                        _logger.LogError("You must be Administrator to run this command.");
                        return 1;
                    }
                }

                var instancesPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft", "VisualStudio", "Packages", "_Instances");
                var instancesDirectory = new DirectoryInfo(instancesPath);

                foreach (var directory in instancesDirectory.GetDirectories())
                {
                    var statePath = Path.Combine(directory.FullName, "state.json");
                    if (File.Exists(statePath))
                    {
                        var stateJson = await File.ReadAllTextAsync(statePath, context.GetCancellationToken());
                        var state = JsonNode.Parse(stateJson);

                        if (state != null && state.Root != null)
                        {
                            state.Root["retirementDate"] = (DateTime.Now.Year + 5) + "-01-01T17:00:00+00:00";
                            state.Root["expirationDate"] = (DateTime.Now.Year + 5) + "-01-01T17:00:00+00:00";

                            var properties = state.Root["properties"];
                            if (properties != null)
                            {
                                properties["autoUpdate"] = "0";
                            }

                            var featureProperties = state.Root["featureProperties"];
                            if (featureProperties != null)
                            {
                                featureProperties["alwaysUpdateOnClose"] = "false";
                                featureProperties["allowAlwaysUpdateOnCloseChanges"] = "true";
                            }

                            await File.WriteAllTextAsync(statePath, state.ToJsonString(new JsonSerializerOptions
                            {
                                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                            }));

                            _logger.LogInformation($"Updated retirement and expiration dates in {statePath}");
                        }
                    }
                }

                return 0;
            }
        }
    }
}
