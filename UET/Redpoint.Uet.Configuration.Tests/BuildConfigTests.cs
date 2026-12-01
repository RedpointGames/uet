namespace Redpoint.Uet.Configuration.Tests
{
    using Microsoft.Extensions.DependencyInjection;
    using Redpoint.Uet.BuildPipeline.Providers.Prepare;
    using Redpoint.Uet.BuildPipeline.Providers.Test;
    using Redpoint.Uet.BuildPipeline.Providers.Deployment;
    using Redpoint.Uet.Configuration.Plugin;
    using Redpoint.Uet.Configuration.Project;
    using System.Text.Json;
    using Redpoint.Uet.BuildPipeline.Providers.Test.Plugin.Automation;
    using Redpoint.Uet.Automation;
    using Redpoint.ProcessExecution;
    using Redpoint.PathResolution;
    using Redpoint.Reservation;
    using Redpoint.Uet.Workspace;
    using Redpoint.CredentialDiscovery;
    using Redpoint.Uet.Core;
    using Redpoint.PackageManagement;
    using Redpoint.ProgressMonitor;

    public class BuildConfigTests
    {
        private static ServiceCollection CreateServices()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddPathResolution();
            services.AddProcessExecution();
            services.AddUetBuildPipelineProvidersPrepare();
            services.AddUETBuildPipelineProvidersTest();
            services.AddUETBuildPipelineProvidersDeployment();
            services.AddUETAutomation();
            services.AddUetWorkspace();
            services.AddPackageManagement();
            services.AddProgressMonitor();
            services.AddUetCore(skipLoggingRegistration: true);
            services.AddReservation();
            services.AddCredentialDiscovery();
            return services;
        }

        [Fact]
        public void NestedProjectDistributionsWork()
        {
            var services = CreateServices();

            var sp = services.BuildServiceProvider();

            var basePath = Path.Combine("TestCases", "NestedProjectDistributions");
            using (var stream = new FileStream(Path.Combine(basePath, "BuildConfig.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var buildConfig = JsonSerializer.Deserialize(stream, BuildConfigSourceGenerationContext.Create(sp, basePath).BuildConfig);
                var buildConfigProject = Assert.IsType<BuildConfigProject>(buildConfig);

                Assert.Contains(buildConfigProject.Distributions, x => x.Name == "A");
                Assert.Contains(buildConfigProject.Distributions, x => x.Name == "C");
                Assert.Contains(buildConfigProject.Distributions, x => x.Name == "D");
                Assert.Contains(buildConfigProject.Distributions, x => x.Name == "E");
            }
        }

        [Fact]
        public void PluginTests()
        {
            var services = CreateServices();

            var sp = services.BuildServiceProvider();

            var basePath = Path.Combine("TestCases", "PluginTests");
            using (var stream = new FileStream(Path.Combine(basePath, "BuildConfig.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var buildConfig = JsonSerializer.Deserialize(stream, BuildConfigSourceGenerationContext.Create(sp, basePath).BuildConfig);
                var buildConfigPlugin = Assert.IsType<BuildConfigPlugin>(buildConfig);

                Assert.Single(buildConfigPlugin.Distributions);
                Assert.NotNull(buildConfigPlugin.Distributions[0].Tests);
                Assert.Single(buildConfigPlugin.Distributions[0].Tests!);
                Assert.Equal("Automation", buildConfigPlugin.Distributions[0].Tests![0].Type);
                Assert.Equal("AutomationTest", buildConfigPlugin.Distributions[0].Tests![0].Name);
                var automation = Assert.IsType<BuildConfigPluginTestAutomation>(buildConfigPlugin.Distributions[0].Tests![0].DynamicSettings);
                Assert.NotNull(automation);
                Assert.Equal("ABC", automation.TestPrefix);
                Assert.Equal(new[] { BuildConfigHostPlatform.Win64, BuildConfigHostPlatform.Mac }, automation.Platforms);
                Assert.Equal(new[] { "A", "B", }, automation.ConfigFiles);
                Assert.Equal(4, automation.MinWorkerCount);
                Assert.Null(automation.TestRunTimeoutMinutes);
            }
        }

        [Fact]
        public void PluginTestsWithExtraParameter()
        {
            var services = CreateServices();

            var sp = services.BuildServiceProvider();

            var basePath = Path.Combine("TestCases", "PluginTestsWithExtraParameter");
            using (var stream = new FileStream(Path.Combine(basePath, "BuildConfig.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var ex = Assert.Throws<JsonException>(() =>
                {
                    JsonSerializer.Deserialize(stream, BuildConfigSourceGenerationContext.Create(sp, basePath).BuildConfig);
                });
                Assert.Contains("Unexpected property 'Extra'", ex.Message);
            }
        }

        [Fact]
        public void PluginTestsWithNoProvider()
        {
            var services = CreateServices();

            var sp = services.BuildServiceProvider();

            var basePath = Path.Combine("TestCases", "PluginTestsWithNoProvider");
            using (var stream = new FileStream(Path.Combine(basePath, "BuildConfig.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var ex = Assert.Throws<JsonException>(() =>
                {
                    JsonSerializer.Deserialize(stream, BuildConfigSourceGenerationContext.Create(sp, basePath).BuildConfig);
                });
                Assert.Contains("Test of type 'Undefined' is not recognised as a test provider.", ex.Message);
            }
        }

        [Fact]
        public void PluginTestsPredefined()
        {
            var services = CreateServices();

            var sp = services.BuildServiceProvider();

            var basePath = Path.Combine("TestCases", "PluginTestsPredefined");
            using (var stream = new FileStream(Path.Combine(basePath, "BuildConfig.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                JsonSerializer.Deserialize(stream, BuildConfigSourceGenerationContext.Create(sp, basePath).BuildConfig);
            }
        }

        [Fact]
        public void BuildVectors()
        {
            var services = CreateServices();

            var sp = services.BuildServiceProvider();

            var basePath = Path.Combine("TestCases", "BuildVectors");
            using (var stream = new FileStream(Path.Combine(basePath, "BuildConfig.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var buildConfig = JsonSerializer.Deserialize(stream, BuildConfigSourceGenerationContext.Create(sp, basePath).BuildConfig);
                var buildConfigProject = Assert.IsType<BuildConfigProject>(buildConfig);

                Assert.Equal(2, buildConfigProject.Distributions.Count);

                var legacy = buildConfigProject.Distributions.First(x => x.Name == "Legacy");
                var vectors = buildConfigProject.Distributions.First(x => x.Name == "Vectors");

                void ValidateVectors(BuildConfigProjectDistribution distribution)
                {
                    Assert.Equal(2, distribution.Build.Length);
                    foreach (var vector in distribution.Build)
                    {
                        if (vector.Type == BuildConfigBuildVectorType.Editor)
                        {
                            Assert.NotNull(vector.Targets);
                            Assert.Single(vector.Targets, "MinuteOfMayhemEditor");
                            Assert.Null(vector.Platforms);
                            Assert.Null(vector.Configurations);
                        }
                        else if (vector.Type == BuildConfigBuildVectorType.Game)
                        {
                            Assert.NotNull(vector.Targets);
                            Assert.NotNull(vector.Platforms);
                            Assert.NotNull(vector.Configurations);
                            Assert.Single(vector.Targets, "MinuteOfMayhem");
                            Assert.Equal(2, vector.Platforms.Length);
                            Assert.Equal("Win64", vector.Platforms[0].Platform);
                            Assert.Equal("Android", vector.Platforms[1].Platform);
                            Assert.Equal(new[] { "Development" }, vector.Configurations);
                        }
                        else
                        {
                            Assert.Fail("Unexpected vector in Build array.");
                        }
                    }
                }

                ValidateVectors(legacy);
                ValidateVectors(vectors);
            }
        }
    }
}