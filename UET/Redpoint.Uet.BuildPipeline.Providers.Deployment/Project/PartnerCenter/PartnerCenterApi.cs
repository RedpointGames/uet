namespace Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.PartnerCenter
{
    using global::Docker.Registry.DotNet.Models;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using Redpoint.PathResolution;
    using Redpoint.ProcessExecution;
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Text.Json;

    internal class PartnerCenterApi
    {
        private readonly IPathResolver _pathResolver;
        private readonly IProcessExecutor _processExecutor;
        private readonly ILogger<PartnerCenterApi> _logger;
        private readonly string _tenantId;
        private readonly string _clientId;
        private readonly string _clientSecret;

        private PartnerCenterApi(
            IPathResolver pathResolver,
            IProcessExecutor processExecutor,
            ILogger<PartnerCenterApi> logger,
            string tenantId,
            string clientId,
            string clientSecret)
        {
            _pathResolver = pathResolver;
            _processExecutor = processExecutor;
            _logger = logger;
            _tenantId = tenantId;
            _clientId = clientId;
            _clientSecret = clientSecret;
        }

        public static PartnerCenterApi Create(
            IServiceProvider serviceProvider,
            string tenantId,
            string clientId,
            string clientSecret)
        {
            return new PartnerCenterApi(
                serviceProvider.GetRequiredService<IPathResolver>(),
                serviceProvider.GetRequiredService<IProcessExecutor>(),
                serviceProvider.GetRequiredService<ILogger<PartnerCenterApi>>(),
                tenantId,
                clientId,
                clientSecret);
        }

        public async Task<PartnerCenterConfigFileGetPackagesResponse[]> GetPackages(
            string productId,
            string branchDisplayName,
            CancellationToken cancellationToken)
        {
            var operationConfig = new PartnerCenterConfigFileGetPackages
            {
                AadAuthInfo = new PartnerCenterAadAuthInfo
                {
                    TenantId = _tenantId,
                    ClientId = _clientId,
                },
                BigId = productId,
                BranchFriendlyName = branchDisplayName,
            };
            var operationConfigFilePath = Path.GetTempFileName();
            try
            {
                await File.WriteAllTextAsync(
                    operationConfigFilePath,
                    JsonSerializer.Serialize(operationConfig, DeploymentProviderSourceGenerationContext.Default.PartnerCenterConfigFileGetPackages),
                    cancellationToken);

                _logger.LogInformation($"Listing packages in '{branchDisplayName}' sandbox...");
                var getPackagesJson = new StringBuilder();
                var exitCode = await _processExecutor.ExecuteAsync(
                    new ProcessSpecification
                    {
                        FilePath = await _pathResolver.ResolveBinaryPath("packageuploadercmd"),
                        Arguments =
                        [
                            "GetPackages",
                            "-a",
                            "AppSecret",
                            "-s",
                            _clientSecret,
                            "-c",
                            operationConfigFilePath,
                            "--Data",
                        ]
                    },
                    CaptureSpecification.CreateFromStdoutStringBuilder(getPackagesJson),
                    cancellationToken);
                if (exitCode != 0)
                {
                    _logger.LogError($"Failed to list packages in Partner Center for '{branchDisplayName}' sandbox...");
                    throw new PartnerCenterException();
                }

                _logger.LogInformation(getPackagesJson.ToString());
                return JsonSerializer.Deserialize(getPackagesJson.ToString(), DeploymentProviderSourceGenerationContext.Default.PartnerCenterConfigFileGetPackagesResponseArray)!;
            }
            finally
            {
                File.Delete(operationConfigFilePath);
            }
        }

        public async Task RemovePackages(
            string productId,
            string branchDisplayName,
            string fileName,
            CancellationToken cancellationToken)
        {
            var operationConfig = new PartnerCenterConfigFileRemovePackages
            {
                AadAuthInfo = new PartnerCenterAadAuthInfo
                {
                    TenantId = _tenantId,
                    ClientId = _clientId,
                },
                BigId = productId,
                BranchFriendlyName = branchDisplayName,
                PackageFileName = fileName,
            };
            var operationConfigFilePath = Path.GetTempFileName();
            try
            {
                await File.WriteAllTextAsync(
                    operationConfigFilePath,
                    JsonSerializer.Serialize(operationConfig, DeploymentProviderSourceGenerationContext.Default.PartnerCenterConfigFileRemovePackages),
                    cancellationToken);

                _logger.LogInformation($"Removing existing draft package from '{branchDisplayName}' sandbox with filename '{fileName}'...");
                var exitCode = await _processExecutor.ExecuteAsync(
                    new ProcessSpecification
                    {
                        FilePath = await _pathResolver.ResolveBinaryPath("packageuploadercmd"),
                        Arguments =
                        [
                            "RemovePackages",
                            "-a",
                            "AppSecret",
                            "-s",
                            _clientSecret,
                            "-c",
                            operationConfigFilePath,
                        ]
                    },
                    CaptureSpecification.Passthrough,
                    cancellationToken);
                if (exitCode != 0)
                {
                    _logger.LogError($"Failed to remove existing draft package in Partner Center for '{branchDisplayName}' sandbox with filename '{fileName}'.");
                    throw new PartnerCenterException();
                }
            }
            finally
            {
                File.Delete(operationConfigFilePath);
            }
        }

        private class PackageUploaderCaptureSpecification : ICaptureSpecification
        {
            private ILogger<PartnerCenterApi> _logger;

            public PackageUploaderCaptureSpecification(ILogger<PartnerCenterApi> logger)
            {
                _logger = logger;
            }

            public bool NeedsRetry { get; set; }

            public bool InterceptStandardInput => false;

            public bool InterceptStandardOutput => true;

            public bool InterceptStandardError => false;

            public void OnReceiveStandardError(string data)
            {
                throw new NotImplementedException();
            }

            public void OnReceiveStandardOutput(string data)
            {
                // Handle random 404 errors from the Partner Center API by retrying operations.
                if (data.Contains("404 (Not Found)", StringComparison.OrdinalIgnoreCase))
                {
                    NeedsRetry = true;
                }

                _logger.LogInformation(data);
            }

            public string? OnRequestStandardInputAtStartup()
            {
                throw new NotImplementedException();
            }
        }

        public async Task UploadXvcPackage(
            string productId,
            string branchDisplayName,
            string packageFilePath,
            PartnerCenterGameAssets gameAssets,
            CancellationToken cancellationToken)
        {
            var operationConfig = new PartnerCenterConfigFileUploadXvcPackage
            {
                AadAuthInfo = new PartnerCenterAadAuthInfo
                {
                    TenantId = _tenantId,
                    ClientId = _clientId,
                },
                BigId = productId,
                BranchFriendlyName = branchDisplayName,
                DeltaUpload = true,
                PackageFilePath = packageFilePath,
                GameAssets = gameAssets
            };
            var operationConfigFilePath = Path.GetTempFileName();
            try
            {
                await File.WriteAllTextAsync(
                    operationConfigFilePath,
                    JsonSerializer.Serialize(operationConfig, DeploymentProviderSourceGenerationContext.Default.PartnerCenterConfigFileUploadXvcPackage),
                    cancellationToken);

                _logger.LogInformation($"Uploading package '{Path.GetFileName(packageFilePath)}' to Partner Center branch '{branchDisplayName}'...");
                do
                {
                    var capture = new PackageUploaderCaptureSpecification(_logger);
                    var exitCode = await _processExecutor.ExecuteAsync(
                        new ProcessSpecification
                        {
                            FilePath = await _pathResolver.ResolveBinaryPath("packageuploadercmd"),
                            Arguments =
                            [
                                "UploadXvcPackage",
                                "-a",
                                "AppSecret",
                                "-s",
                                _clientSecret,
                                "-c",
                                operationConfigFilePath,
                            ]
                        },
                        capture,
                        cancellationToken);
                    if (exitCode != 0)
                    {
                        for (var i = 0; i < 30; i++)
                        {
                            try
                            {
                                await RemovePackages(
                                    productId,
                                    branchDisplayName,
                                    Path.GetFileName(packageFilePath),
                                    cancellationToken);
                                break;
                            }
                            catch
                            {
                                await Task.Delay(i * 1000, cancellationToken);
                                continue;
                            }
                        }

                        if (capture.NeedsRetry)
                        {
                            _logger.LogWarning("Retrying due to intermittent 404 error from Partner Center...");
                            continue;
                        }

                        _logger.LogError($"Failed to upload '{Path.GetFileName(packageFilePath)}' package to Partner Center.");
                        throw new PartnerCenterException();
                    }
                    break;
                }
                while (true);
            }
            finally
            {
                File.Delete(operationConfigFilePath);
            }
        }

        public async Task PublishPackages(
            string productId,
            string branchDisplayName,
            string publishToSandbox,
            CancellationToken cancellationToken)
        {
            var operationConfig = new PartnerCenterConfigFilePublishPackages
            {
                AadAuthInfo = new PartnerCenterAadAuthInfo
                {
                    TenantId = _tenantId,
                    ClientId = _clientId,
                },
                BigId = productId,
                BranchFriendlyName = branchDisplayName,
                DestinationSandboxName = publishToSandbox,
            };
            var operationConfigFilePath = Path.GetTempFileName();
            try
            {
                await File.WriteAllTextAsync(
                    operationConfigFilePath,
                    JsonSerializer.Serialize(operationConfig, DeploymentProviderSourceGenerationContext.Default.PartnerCenterConfigFilePublishPackages),
                    cancellationToken);

                _logger.LogInformation($"Publishing packages to '{publishToSandbox}' sandbox...");
                var exitCode = await _processExecutor.ExecuteAsync(
                    new ProcessSpecification
                    {
                        FilePath = await _pathResolver.ResolveBinaryPath("packageuploadercmd"),
                        Arguments =
                        [
                            "PublishPackages",
                            "-a",
                            "AppSecret",
                            "-s",
                            _clientSecret,
                            "-c",
                            operationConfigFilePath,
                        ]
                    },
                    CaptureSpecification.Passthrough,
                    cancellationToken);
                if (exitCode != 0)
                {
                    _logger.LogError($"Failed to publish packages in Partner Center to '{publishToSandbox}' sandbox.");
                    throw new PartnerCenterException();
                }
            }
            finally
            {
                File.Delete(operationConfigFilePath);
            }
        }
    }
}
