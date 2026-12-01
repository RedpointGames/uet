namespace Redpoint.Uet.BuildPipeline.BuildGraph.Build
{
    using Redpoint.Uet.BuildGraph;
    using Redpoint.Uet.BuildPipeline.BuildGraph.Compile;
    using Redpoint.Uet.Configuration;
    using Redpoint.Uet.Configuration.Dynamic;
    using Redpoint.Uet.Configuration.Project;
    using System.Xml;

    internal class DefaultProjectBuildProvider : IProjectBuildProvider
    {
        private readonly IBuildGraphCompileGraphNodesGenerator _buildGraphCompileGraphNodesGenerator;

        public DefaultProjectBuildProvider(
            IBuildGraphCompileGraphNodesGenerator buildGraphCompileGraphNodesGenerator)
        {
            _buildGraphCompileGraphNodesGenerator = buildGraphCompileGraphNodesGenerator;
        }

        private static IEnumerable<string> NormalizePlatforms(IEnumerable<string> input)
        {
            return input.Select(x =>
            {
                if (x == "MetaQuest" || x == "GooglePlay")
                {
                    return "Android";
                }
                else
                {
                    return x;
                }
            });
        }

        public async Task WriteBuildGraphNodesAsync(
            IBuildGraphEmitContext context,
            XmlWriter writer,
            BuildConfigProjectDistribution buildConfigDistribution,
            bool filterHostToCurrentPlatformOnly)
        {
            var primaryHostPlatform = filterHostToCurrentPlatformOnly
                ? true switch
                {
                    var v when v == OperatingSystem.IsWindows() => "Win64",
                    var v when v == OperatingSystem.IsMacOS() => "Mac",
                    var v when v == OperatingSystem.IsLinux() => "Linux",
                    _ => "Win64",
                }
                : "Win64";

            var targetPlatforms = new HashSet<string>(NormalizePlatforms(
                buildConfigDistribution.Build
                    .Where(x => x.Type == BuildConfigBuildVectorType.Editor)
                    .SelectMany(x => x.Platforms ?? [new BuildConfigTargetPlatform { Platform = primaryHostPlatform }])
                    .Select(x => x.Platform) ?? []));

            // Set up initial vectors with required tools for compilation.
            var vectors = new List<CompilationVector>
            {
                new CompilationVector
                {
                    Platforms = [primaryHostPlatform],
                    Targets =
                    [
                        new("UnrealPak", "Editor", "'$(IsUnrealEngineInstalled)' != 'true'"),
                        new("ShaderCompileWorker", "Editor", "'$(IsUnrealEngineInstalled)' != 'true'"),
                        new("ZenLaunch", "Editor", "'$(IsUnrealEngineInstalled)' != 'true' and '$(UET_ZEN_PUBLISH_HOST)' != ''"),
                    ],
                    Configurations = ["Development"],
                    Arguments =
                    [
                        "-Project=\"$(UProjectPath)\"",
                        "$(AdditionalArguments)",
                    ],
                    TagPrefix = "BuildToolBinaries",
                },
                new CompilationVector
                {
                    Platforms = targetPlatforms.Where(x => x == "Win64" || x == "Mac" || x == "Linux").ToList(),
                    Targets =
                    [
                        new("BootstrapPackagedGame", "Editor", "'$(IsUnrealEngineInstalled)' != 'true'"),
                    ],
                    Configurations = ["Shipping"],
                    Arguments =
                    [
                        "-Project=\"$(UProjectPath)\"",
                        "$(AdditionalArguments)",
                    ],
                    TagPrefix = "BuildToolBinaries",
                },
                new CompilationVector
                {
                    Platforms = targetPlatforms.Where(x => x == "Win64" || x == "Mac" || x == "Linux").ToList(),
                    Targets =
                    [
                        new("CrashReportClient", "Editor", "'$(IsUnrealEngineInstalled)' != 'true'"),
                    ],
                    Configurations = ["Shipping"],
                    Arguments =
                    [
                        "$(AdditionalArguments)",
                    ],
                    TagPrefix = "BuildToolBinaries",
                }
            };

            // Iterate through configured vectors and convert them to compilation vectors.
            foreach (var vector in buildConfigDistribution.Build)
            {
                if (vector.Type == BuildConfigBuildVectorType.Editor)
                {
                    vectors.Add(new CompilationVector
                    {
                        Platforms = NormalizePlatforms(vector.Platforms == null ? [primaryHostPlatform] : vector.Platforms.Select(x => x.Platform)).ToArray(),
                        Targets = (vector.Targets ?? []).Select(x => new CompilationVectorTarget(x, "Editor")).ToArray(),
                        Configurations = ["Development"],
                        Arguments =
                        [
                            "-Project=\"$(UProjectPath)\"",
                            "$(AdditionalArguments)",
                        ],
                        TagPrefix = "Project",
                    });
                }
                else
                {
                    var type = vector.Type switch
                    {
                        BuildConfigBuildVectorType.Game => "Game",
                        BuildConfigBuildVectorType.Client => "Client",
                        BuildConfigBuildVectorType.Server => "Server",
                        _ => throw new NotSupportedException(),
                    };
                    vectors.Add(new CompilationVector
                    {
                        Platforms = NormalizePlatforms((vector.Platforms ?? []).Select(x => x.Platform)).ToArray(),
                        Targets = (vector.Targets ?? []).Select(x => new CompilationVectorTarget(x, type)).ToArray(),
                        Configurations = vector.Configurations ?? [],
                        Arguments =
                        [
                            "-Project=\"$(UProjectPath)\"",
                            "-SkipDeploy",
                            "$(AdditionalArguments)",
                        ],
                        TagPrefix = "Project",
                    });
                }
            }

            // Initialize properties for build.
            await writer.WritePropertyAsync(
                new PropertyElementProperties
                {
                    Name = "BuildToolBinaries",
                    Value = string.Empty,
                });
            await writer.WritePropertyAsync(
                new PropertyElementProperties
                {
                    Name = "EditorBinaries",
                    Value = string.Empty,
                });

            // @todo: Expose this setting somehow, like we currently do for plugins.
            await writer.WritePropertyAsync(
                new PropertyElementProperties
                {
                    Name = "StripDebugSymbols",
                    Value = "false",
                });

            // Compilation targets
            await writer.WriteDoAsync(
                new DoElementProperties
                {
                    If = "'$(ExecuteBuild)' == 'true'"
                },
                async writer =>
                {
                    await _buildGraphCompileGraphNodesGenerator.WriteBuildGraphNodesToCompileAsync(
                        context,
                        writer,
                        new CompilationContext
                        {
                            UniqueName = "Project",
                            ProjectPath = "$(ProjectRoot)",
                            StripPath = "$(ProjectRoot)",
                            RunDynamicBeforeCompileMacrosVariable = "$(DynamicBeforeCompileMacros)",
                            Requires = [],
                            ProductionCondition = async (productionResult) =>
                            {
                                switch (productionResult.HostPlatform)
                                {
                                    case "Win64":
                                        if (filterHostToCurrentPlatformOnly && !OperatingSystem.IsWindows())
                                        {
                                            return "false";
                                        }
                                        else
                                        {
                                            return "true";
                                        }
                                    case "Mac":
                                        if (filterHostToCurrentPlatformOnly && !OperatingSystem.IsMacOS())
                                        {
                                            return "false";
                                        }
                                        else
                                        {
                                            return "true";
                                        }
                                    case "Linux":
                                        if (filterHostToCurrentPlatformOnly && !OperatingSystem.IsLinux())
                                        {
                                            return "false";
                                        }
                                        else
                                        {
                                            return "true";
                                        }
                                    default:
                                        return null;
                                }
                            },
                            ActOnProductionTag = async (context, writer, productionResult) =>
                            {
                                if (productionResult.TagPrefix == "BuildToolBinaries")
                                {
                                    await writer.WritePropertyAsync(
                                        new PropertyElementProperties
                                        {
                                            Name = "BuildToolBinaries",
                                            Value = $"$(BuildToolBinaries){productionResult.BinariesTag};",
                                        });
                                }
                                else
                                {
                                    await writer.WritePropertyAsync(
                                        new PropertyElementProperties
                                        {
                                            Name = "EditorBinaries",
                                            Value = $"$(EditorBinaries){productionResult.BinariesTag};",
                                            If = $"'$(TargetPlatform)' == '{productionResult.HostPlatform}' and '$(TargetType)' == 'Editor'",
                                        });
                                    await writer.WritePropertyAsync(
                                        new PropertyElementProperties
                                        {
                                            Name = "$(TargetType)Binaries",
                                            Value = $"$($(TargetType)Binaries){productionResult.BinariesTag};",
                                            If = $"'$(TargetType)' != 'Editor'",
                                        });

                                    await writer.WritePropertyAsync(
                                        new PropertyElementProperties
                                        {
                                            Name = "VariantName",
                                            Value = "Compile_$(TargetType)_$(TargetName)_$(TargetPlatform)_$(TargetConfiguration)",
                                        });
                                    await writer.WritePropertyAsync(
                                        new PropertyElementProperties
                                        {
                                            Name = "GeneratedVariantsList",
                                            Value = "$(GeneratedVariantsList)$(VariantName);",
                                            If = "!ContainsItem('$(GeneratedVariantsList)', '$(VariantName)', ';')",
                                        });
                                }
                            },
                            BuildTasksVariable = null,
                        },
                        vectors);
                });

            // Cook targets.
            await writer.WriteDoAsync(
                new DoElementProperties
                {
                    If = "'$(ExecuteBuild)' == 'true'"
                },
                async writer =>
                {
                    foreach (var vector in buildConfigDistribution.Build)
                    {
                        if (vector.Type == BuildConfigBuildVectorType.Editor)
                        {
                            continue;
                        }

                        foreach (var platform in vector.Platforms ?? [])
                        {
                            var cookFlavors = platform.CookFlavors;
                            if (cookFlavors == null || vector.Type == BuildConfigBuildVectorType.Server)
                            {
                                cookFlavors = ["NoCookFlavor"];
                            }
                            foreach (var cookFlavor in cookFlavors)
                            {
                                await writer.WriteExpandAsync(
                                    new ExpandElementProperties
                                    {
                                        Name = "CookVariant",
                                        Attributes =
                                        {
                                            {
                                                "TargetType",
                                                vector.Type switch
                                                {
                                                    BuildConfigBuildVectorType.Game => "Game",
                                                    BuildConfigBuildVectorType.Client => "Client",
                                                    BuildConfigBuildVectorType.Server => "Server",
                                                    _ => throw new NotSupportedException(),
                                                }
                                            },
                                            { "TargetStore", platform.Platform },
                                            { "CookFlavor", cookFlavor },
                                            { "CookVersioned", (vector.ProjectPackaging?.CookVersioned ?? true) ? "true" : "false" },
                                            { "CreateReleaseVersion", (vector.ProjectPackaging?.CreateReleaseVersion ?? true) ? "true" : "false" },
                                        }
                                    });
                            }
                        }
                    }
                });

            // Packaging targets.
            await writer.WriteDoAsync(
                new DoElementProperties
                {
                    If = "'$(ExecuteBuild)' == 'true'"
                },
                async writer =>
                {
                    foreach (var vector in buildConfigDistribution.Build)
                    {
                        if (vector.Type == BuildConfigBuildVectorType.Editor)
                        {
                            continue;
                        }

                        foreach (var target in vector.Targets ?? [])
                        {
                            foreach (var platform in vector.Platforms ?? [])
                            {
                                foreach (var configuration in vector.Configurations ?? ["Development", "Shipping"])
                                {
                                    var cookFlavors = platform.CookFlavors;
                                    if (cookFlavors == null || vector.Type == BuildConfigBuildVectorType.Server)
                                    {
                                        cookFlavors = ["NoCookFlavor"];
                                    }
                                    foreach (var cookFlavor in cookFlavors)
                                    {
                                        await writer.WriteExpandAsync(
                                            new ExpandElementProperties
                                            {
                                                Name = "PackageVariant",
                                                Attributes =
                                                {
                                                    {
                                                        "TargetType",
                                                        vector.Type switch
                                                        {
                                                            BuildConfigBuildVectorType.Game => "Game",
                                                            BuildConfigBuildVectorType.Client => "Client",
                                                            BuildConfigBuildVectorType.Server => "Server",
                                                            _ => throw new NotSupportedException(),
                                                        }
                                                    },
                                                    { "TargetName", target },
                                                    { "TargetStore", platform.Platform },
                                                    { "TargetConfiguration", configuration },
                                                    { "CookFlavor", cookFlavor },
                                                    { "CreateReleaseVersion", (vector.ProjectPackaging?.CreateReleaseVersion ?? true) ? "true" : "false" },
                                                    { "MobileShippingDistribution", (vector.ProjectPackaging?.MobileShippingDistribution ?? true) ? "true" : "false" },
                                                    { "AndroidAutoStoreVersion", (vector.ProjectPackaging?.AndroidAutoStoreVersion ?? true) ? "true" : "false" },
                                                    { "BuildCookRunArguments", vector.ProjectPackaging?.BuildCookRunArguments ?? string.Empty },
                                                    { "WriteReleaseVersionToConfig", (vector.ProjectPackaging?.WriteReleaseVersionToConfig ?? true) ? "true" : "false" },
                                                }
                                            });
                                    }
                                }
                            }
                        }
                    }
                });
        }
    }
}
