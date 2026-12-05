namespace Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.PartnerCenter
{
    using System.Text.Json.Serialization;

    internal class PartnerCenterConfigFileRemovePackages
    {
        [JsonPropertyName("operationName")]
        public string OperationName { get; } = "RemovePackages";

        [JsonPropertyName("aadAuthInfo"), JsonRequired]
        public required PartnerCenterAadAuthInfo AadAuthInfo { get; set; }

        [JsonPropertyName("bigId"), JsonRequired]
        public required string BigId { get; set; }

        [JsonPropertyName("branchFriendlyName"), JsonRequired]
        public required string BranchFriendlyName { get; set; }

        [JsonPropertyName("packageFileName"), JsonRequired]
        public required string PackageFileName { get; set; }
    }
}
