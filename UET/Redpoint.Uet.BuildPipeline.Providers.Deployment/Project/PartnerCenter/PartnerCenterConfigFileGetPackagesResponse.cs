namespace Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.PartnerCenter
{
    using System.Text.Json.Serialization;

    internal class PartnerCenterConfigFileGetPackagesResponse
    {
        [JsonPropertyName("fileName")]
        public string? FileName { get; set; }

        [JsonPropertyName("fileSize")]
        public long? FileSize { get; set; }

        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("state")]
        public string? State { get; set; }

        [JsonPropertyName("packageType")]
        public string? PackageType { get; set; }

        [JsonPropertyName("xvcTargetPlatform")]
        public string? XvcTargetPlatform { get; set; }
    }
}
