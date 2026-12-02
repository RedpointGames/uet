namespace Redpoint.Uet.Configuration.Project
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Text.Json.Serialization;

    public class BuildConfigProjectPackaging
    {
        /// <summary>
        /// If set to false, the build will not pass '-CreateReleaseVersion' when cooking and staging, so no
        /// release data is written under the project's 'Releases' folder. Defaults to true.
        /// </summary>
        [JsonPropertyName("CreateReleaseVersion"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? CreateReleaseVersion { get; set; }

        /// <summary>
        /// If set to false, content is cooked unversioned, which is what BuildCookRun does by default and produces
        /// smaller packages. Defaults to true.
        /// </summary>
        [JsonPropertyName("CookVersioned"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? CookVersioned { get; set; }

        /// <summary>
        /// If set to false, Shipping builds for Android and iOS are no longer forced to pass '-distribution'.
        /// Defaults to true.
        /// </summary>
        [JsonPropertyName("MobileShippingDistribution"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? MobileShippingDistribution { get; set; }

        /// <summary>
        /// If set to false, the Android StoreVersion and VersionDisplayName from the project's configuration are
        /// used as-is instead of being overridden with a timestamp. Defaults to true.
        /// </summary>
        [JsonPropertyName("AndroidAutoStoreVersion"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? AndroidAutoStoreVersion { get; set; }

        /// <summary>
        /// Additional arguments appended verbatim to every BuildCookRun invocation when staging and packaging,
        /// for example "-iostore -compressed -archive -archivedirectory=C:\Builds".
        /// </summary>
        [JsonPropertyName("BuildCookRunArguments"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? BuildCookRunArguments { get; set; }

        /// <summary>
        /// If set to false, the release version is not written into the project's Config/DefaultEngine.ini under
        /// [Redpoint.UnrealEngineTool]. Writing it rewrites the file and drops its comments. Defaults to true.
        /// </summary>
        [JsonPropertyName("WriteReleaseVersionToConfig"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? WriteReleaseVersionToConfig { get; set; }

        /// <summary>
        /// If set to true, assets and maps will be validated during the cook, and the cook will fail if any asset or map fails validation. Defaults to false.
        /// </summary>
        [JsonPropertyName("ValidateAssets"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? ValidateAssets { get; set; }
    }
}
