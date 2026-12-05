namespace Redpoint.Uet.BuildPipeline.Providers.Deployment.Project.PartnerCenter
{
    using System.Text.Json.Serialization;

    internal class PartnerCenterConfigFileGetPackages
    {
        [JsonPropertyName("operationName")]
        public string OperationName { get; } = "GetPackages";

        [JsonPropertyName("aadAuthInfo"), JsonRequired]
        public required PartnerCenterAadAuthInfo AadAuthInfo { get; set; }

        [JsonPropertyName("bigId"), JsonRequired]
        public required string BigId { get; set; }

        [JsonPropertyName("branchFriendlyName"), JsonRequired]
        public required string BranchFriendlyName { get; set; }
    }
}
