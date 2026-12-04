namespace Redpoint.Uet.BuildPipeline.Providers.Deployment
{
    using Redpoint.Uet.BuildPipeline.Providers.Deployment.Plugin.BackblazeB2;
    using Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.Custom;
    using Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.Docker;
    using Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.GooglePlay;
    using Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.ItchIo;
    using Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.Meta;
    using Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.PartnerCenter;
    using Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.Steam;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(BuildConfigPluginDeploymentBackblazeB2))]
    [JsonSerializable(typeof(BuildConfigProjectDeploymentCustom))]
    [JsonSerializable(typeof(BuildConfigProjectDeploymentSteam))]
    [JsonSerializable(typeof(BuildConfigProjectDeploymentMeta))]
    [JsonSerializable(typeof(BuildConfigProjectDeploymentGooglePlay))]
    [JsonSerializable(typeof(BuildConfigProjectDeploymentDocker))]
    [JsonSerializable(typeof(BuildConfigProjectDeploymentItchIo))]
    [JsonSerializable(typeof(BuildConfigProjectDeploymentPartnerCenter))]
    [JsonSerializable(typeof(PartnerCenterConfigFileUploadXvcPackage))]
    [JsonSerializable(typeof(PartnerCenterConfigFilePublishPackages))]
    [JsonSerializable(typeof(PartnerCenterConfigFileRemovePackages))]
    [JsonSerializable(typeof(PartnerCenterConfigFileGetPackages))]
    [JsonSerializable(typeof(PartnerCenterConfigFileGetPackagesResponse[]))]
    internal sealed partial class DeploymentProviderSourceGenerationContext : JsonSerializerContext
    {
        public static DeploymentProviderSourceGenerationContext WithStringEnum { get; } = new DeploymentProviderSourceGenerationContext(new JsonSerializerOptions
        {
            Converters =
            {
                new JsonStringEnumConverter()
            }
        });
    }
}
