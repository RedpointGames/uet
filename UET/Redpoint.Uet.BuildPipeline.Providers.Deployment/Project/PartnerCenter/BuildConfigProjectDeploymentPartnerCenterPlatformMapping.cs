namespace Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.PartnerCenter
{
    using System.Text.Json.Serialization;

    internal class BuildConfigProjectDeploymentPartnerCenterPlatformMapping
    {
        [JsonPropertyName("Platform"), JsonRequired]
        public required string Platform { get; set; }

        [JsonPropertyName("XvcTargetPlatform"), JsonRequired]
        public required string XvcTargetPlatform { get; set; }

        [JsonPropertyName("FileNameContains")]
        public required string[] FileNameContains { get; set; } = [];

        [JsonPropertyName("FileNameNotContains")]
        public string[] FileNameNotContains { get; set; } = [];
    }
}
