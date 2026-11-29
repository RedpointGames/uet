namespace Redpoint.Uet.Configuration
{
    using Redpoint.Uet.Configuration.Project;
    using System.Diagnostics.CodeAnalysis;
    using System.Text.Json.Serialization;

    public class BuildConfigBuildVector
    {
        /// <summary>
        /// The type of targets described by this vector.
        /// </summary>
        [JsonPropertyName("Type"), JsonRequired]
        public BuildConfigBuildVectorType Type { get; set; } = BuildConfigBuildVectorType.Editor;

        /// <summary>
        /// A list of targets to build.
        /// </summary>
        [JsonPropertyName("Targets"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "This property is used for JSON serialization.")]
        public string[]? Targets { get; set; } = null;

        /// <summary>
        /// A list of platforms to build the project for. If this property is omitted and the type is "Editor", then it is inferred from the host platform.
        /// </summary>
        [JsonPropertyName("Platforms")]
        [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "This property is used for JSON serialization.")]
        public BuildConfigTargetPlatform[]? Platforms { get; set; } = null;

        /// <summary>
        /// If not specified, defaults to ["Development", "Shipping"] for non-editor targets, and "Development" for editor targets.
        /// </summary>
        [JsonPropertyName("Configurations"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "This property is used for JSON serialization.")]
        public string[]? Configurations { get; set; } = null;

        /// <summary>
        /// Settings specific to project packaging for this vector. This setting has no effect when building a plugin.
        /// </summary>
        [JsonPropertyName("ProjectPackaging"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public BuildConfigProjectPackaging? ProjectPackaging { get; set; } = null;
    }
}
