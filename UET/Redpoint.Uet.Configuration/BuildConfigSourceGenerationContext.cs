namespace Redpoint.Uet.Configuration
{
    using Redpoint.Uet.Configuration.Dynamic;
    using Redpoint.Uet.Configuration.Engine;
    using Redpoint.Uet.Configuration.Plugin;
    using Redpoint.Uet.Configuration.Project;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(BuildConfig))]
    [JsonSerializable(typeof(BuildConfigEngine))]
    [JsonSerializable(typeof(BuildConfigPlugin))]
    [JsonSerializable(typeof(BuildConfigProject))]
    [JsonSerializable(typeof(BuildConfigEngineIncludeFragment))]
    [JsonSerializable(typeof(BuildConfigPluginIncludeFragment))]
    [JsonSerializable(typeof(BuildConfigProjectIncludeFragment))]
    [JsonSerializable(typeof(BuildConfigProjectLegacyBuildEditor))]
    [JsonSerializable(typeof(BuildConfigProjectLegacyBuildTarget))]
    public partial class BuildConfigSourceGenerationContext : JsonSerializerContext
    {
        public static BuildConfigSourceGenerationContext Create(
            IServiceProvider serviceProvider,
            string basePathForIncludes)
        {
            return new BuildConfigSourceGenerationContext(new JsonSerializerOptions
            {
                Converters =
                {
                    new BuildConfigConverter(basePathForIncludes),
                    new JsonStringEnumConverter(),
                    new BuildConfigPrepareConverter<BuildConfigPluginDistribution>(serviceProvider),
                    new BuildConfigPrepareConverter<BuildConfigProjectDistribution>(serviceProvider),
                    new BuildConfigTestConverter<BuildConfigPluginDistribution>(serviceProvider),
                    new BuildConfigTestConverter<BuildConfigProjectDistribution>(serviceProvider),
                    new BuildConfigDeploymentConverter<BuildConfigPluginDistribution>(serviceProvider),
                    new BuildConfigDeploymentConverter<BuildConfigProjectDistribution>(serviceProvider),
                    new BuildConfigTestPredefinedConverter<BuildConfigPluginDistribution>(serviceProvider),
                    new BuildConfigTargetPlatformConverter(),
                    new BuildConfigBuildVectorsConverter(),

                    new NullFilteringArrayConverter<BuildConfigDynamic<BuildConfigPluginDistribution, IPrepareProvider>>(),
                    new NullFilteringArrayConverter<BuildConfigDynamic<BuildConfigProjectDistribution, IPrepareProvider>>(),
                    new NullFilteringArrayConverter<BuildConfigDynamic<BuildConfigPluginDistribution, ITestProvider>>(),
                    new NullFilteringArrayConverter<BuildConfigDynamic<BuildConfigProjectDistribution, ITestProvider>>(),
                    new NullFilteringArrayConverter<BuildConfigDynamic<BuildConfigPluginDistribution, IDeploymentProvider>>(),
                    new NullFilteringArrayConverter<BuildConfigDynamic<BuildConfigProjectDistribution, IDeploymentProvider>>(),
                    new NullFilteringArrayConverter<BuildConfigPredefinedDynamic<BuildConfigPluginDistribution, ITestProvider, BuildConfigPluginPredefinedTestDependencies>>(),
                }
            });
        }
    }
}
