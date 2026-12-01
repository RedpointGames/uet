namespace Redpoint.Uet.Configuration
{
    using Redpoint.Uet.Configuration.Project;
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    public class BuildConfigBuildVectorsConverter : JsonConverter<BuildConfigBuildVector[]>
    {
        public override BuildConfigBuildVector[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);

            var vectors = new List<BuildConfigBuildVector>();

            if (reader.TokenType == JsonTokenType.StartArray)
            {
                // This is just a normal array of vector objects.
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    vectors.Add((BuildConfigBuildVector)JsonSerializer.Deserialize(ref reader, options!.GetTypeInfo(typeof(BuildConfigBuildVector)))!);
                }
            }
            else if (reader.TokenType == JsonTokenType.StartObject)
            {
                // This is the legacy object, with "Editor", "Game", "Client" and "Server" properties.
                while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
                {
                    var propName = reader.GetString();
                    reader.Read();

                    switch (propName)
                    {
                        case "Editor":
                            {
                                var target = (BuildConfigProjectLegacyBuildEditor)JsonSerializer.Deserialize(ref reader, options!.GetTypeInfo(typeof(BuildConfigProjectLegacyBuildEditor)))!;
                                vectors.Add(new BuildConfigBuildVector
                                {
                                    Type = BuildConfigBuildVectorType.Editor,
                                    Targets = [target.Target],
                                    Platforms = null, // Default to host platforms.
                                    Configurations = null, // Default to "Development".
                                });
                                break;
                            }
                        case "Game":
                        case "Client":
                        case "Server":
                            {
                                var target = (BuildConfigProjectLegacyBuildTarget)JsonSerializer.Deserialize(ref reader, options!.GetTypeInfo(typeof(BuildConfigProjectLegacyBuildTarget)))!;
                                vectors.Add(new BuildConfigBuildVector
                                {
                                    Type = propName switch
                                    {
                                        "Game" => BuildConfigBuildVectorType.Game,
                                        "Client" => BuildConfigBuildVectorType.Client,
                                        "Server" => BuildConfigBuildVectorType.Server,
                                        _ => throw new NotSupportedException(),
                                    },
                                    Targets = target.Targets,
                                    Platforms = target.Platforms,
                                    Configurations = target.Configurations,
                                });
                                break;
                            }
                    }
                }
            }
            else
            {
                throw new JsonException("Expected StartArray or StartObject token");
            }

            return vectors.ToArray();
        }

        public override void Write(Utf8JsonWriter writer, BuildConfigBuildVector[] value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }
    }
}
