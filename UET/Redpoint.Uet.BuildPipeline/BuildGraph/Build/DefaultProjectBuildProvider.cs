namespace Redpoint.Uet.BuildPipeline.BuildGraph.Build
{
    using Microsoft.Extensions.Logging;
    using Redpoint.Uet.BuildGraph;
    using Redpoint.Uet.BuildPipeline.BuildGraph.Compile;
    using Redpoint.Uet.Configuration;
    using Redpoint.Uet.Configuration.Dynamic;
    using Redpoint.Uet.Configuration.Project;
    using System.Xml;

    internal class DefaultProjectBuildProvider : IProjectBuildProvider
    {
        private readonly IBuildGraphCompileGraphNodesGenerator _buildGraphCompileGraphNodesGenerator;
        private readonly ILogger<DefaultProjectBuildProvider> _logger;

        public DefaultProjectBuildProvider(
            IBuildGraphCompileGraphNodesGenerator buildGraphCompileGraphNodesGenerator,
            ILogger<DefaultProjectBuildProvider> logger)
        {
            _buildGraphCompileGraphNodesGenerator = buildGraphCompileGraphNodesGenerator;
            _logger = logger;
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

        private static string TargetTypeToString(BuildConfigBuildVectorType value)
        {
            return value switch
            {
                BuildConfigBuildVectorType.Editor => "Editor",
                BuildConfigBuildVectorType.Game => "Game",
                BuildConfigBuildVectorType.Client => "Client",
                BuildConfigBuildVectorType.Server => "Server",
                _ => throw new NotSupportedException()
            };
        }

        private record class CookVariant
        {
            public required string ProducesTag { get; init; }

            public required string TargetType { get; init; }

            public required string TargetPlatform { get; init; }

            public required string CookFlavor { get; init; }

            public required string CookPlatform { get; init; }

            public required CookSettings CookSettings { get; init; }
        }

        private record struct CookSettings(bool CookVersioned, bool CreateReleaseVersion, bool ValidateAssets)
        {
            public string GetCookName()
            {
                return $"Cook {(CookVersioned ? "Versioned" : "Unversioned")} {(CreateReleaseVersion ? "Released" : "Unreleased")} {(ValidateAssets ? "Validated" : "Unvalidated")}";
            }

            public string GetCookArguments()
            {
                var arguments = new List<string>();
                if (CreateReleaseVersion)
                {
                    arguments.Add("-CreateReleaseVersion=\"$(ReleaseVersion)\"");
                }
                if (ValidateAssets)
                {
                    arguments.Add("-RunAssetValidation");
                    arguments.Add("-RunMapValidation");
                    arguments.Add("-ValidationErrorsAreFatal");
                }
                if (System.Environment.GetEnvironmentVariable("UET_DISABLE_INCREMENTAL_COOK") != "1")
                {
                    arguments.Add($"-cookincremental");
                }
                if (System.Environment.GetEnvironmentVariable("UET_DISABLE_MULTIPROCESS_COOK") != "1")
                {
                    arguments.Add($"-cookprocesscount={Math.Clamp(Math.Floor(System.Environment.ProcessorCount / 6.0), 1, 12)}");
                }
                return string.Join(" ", arguments);
            }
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
                    var type = TargetTypeToString(vector.Type);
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
                    var cookVariantsGenerated = new HashSet<string>();
                    var cookMappings = new Dictionary<string, CookVariant>();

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
                                var cookPlatform = platform.Platform;
                                if (cookPlatform == "Win64")
                                {
                                    cookPlatform = "Windows";
                                }
                                if (cookFlavor != "NoCookFlavor")
                                {
                                    cookPlatform = $"{cookPlatform}_{cookFlavor}";
                                }
                                if (vector.Type == BuildConfigBuildVectorType.Client)
                                {
                                    cookPlatform += "Client";
                                }
                                if (vector.Type == BuildConfigBuildVectorType.Server &&
                                    (cookPlatform == "Mac" || cookPlatform == "Linux" || cookPlatform == "Windows"))
                                {
                                    cookPlatform += "Server";
                                }

                                var targetType = TargetTypeToString(vector.Type);

                                var targetPlatform = NormalizePlatforms([platform.Platform]).First();

                                var cookVariant = $"{targetType}CookedContent_{targetPlatform}_{cookFlavor}";
                                if (cookVariantsGenerated.Contains(cookVariant))
                                {
                                    continue;
                                }

                                var newCookVariant = new CookVariant
                                {
                                    ProducesTag = "#" + cookVariant,
                                    TargetType = targetType,
                                    TargetPlatform = targetPlatform,
                                    CookFlavor = cookFlavor,
                                    CookPlatform = cookPlatform,
                                    CookSettings = new CookSettings(
                                        CookVersioned: vector.ProjectPackaging?.CookVersioned ?? true,
                                        CreateReleaseVersion: vector.ProjectPackaging?.CreateReleaseVersion ?? true,
                                        ValidateAssets: vector.ProjectPackaging?.ValidateAssets ?? false),
                                };
                                if (cookMappings.TryGetValue(cookVariant, out var existingCookVariant))
                                {
                                    if (existingCookVariant != newCookVariant)
                                    {
                                        _logger.LogWarning($"Multiple build targets for '{platform.Platform}' contain different cook settings for the same cook flavor, which is not supported. Only the first discovered cook settings for this platform will be used.");
                                    }
                                }
                                else
                                {
                                    cookMappings.Add(cookVariant, newCookVariant);
                                }
                            }
                        }
                    }

                    if (context.IsLocalBuild && System.Environment.GetEnvironmentVariable("UET_ALWAYS_USE_DISTRIBUTED_COOK") != "1")
                    {
                        // Merge all cook tasks into a single job, so that we eliminate the overhead of initializing the Unreal Editor every time.
                        foreach (var t in cookMappings.Values.GroupBy(x => x.CookSettings))
                        {
                            var name = t.Key.GetCookName();
                            await writer.WriteAgentNodeAsync(
                                new AgentNodeElementProperties
                                {
                                    AgentName = name,
                                    AgentStage = "Windows Cook",
                                    AgentType = "Win64",
                                    NodeName = name,
                                    Produces = string.Join(";", t.Select(x => x.ProducesTag)),
                                    Requires = "$(EditorBinaries);$(BuildToolBinaries)",
                                },
                                async writer =>
                                {
                                    await writer.WriteCookAsync(
                                        new CookElementProperties
                                        {
                                            Project = "$(UProjectPath)",
                                            Platform = string.Join("+", t.Select(x => x.CookPlatform)),
                                            Tag = "#AllCookedContent",
                                            Versioned = t.Key.CookVersioned ? "true" : "false",
                                            Arguments = t.Key.GetCookArguments(),
                                        });

                                    // @note: Local builds aren't expected to use UET_ZEN_PUBLISH_HOST, so we don't handle that here. If UE's cooking system
                                    // ends up being distributed via UBA, we will have to support it and make this unified cook path work on build servers.

                                    foreach (var cookVariant in t)
                                    {
                                        await writer.WriteTagAsync(
                                            new TagElementProperties
                                            {
                                                Files = $"#AllCookedContent",
                                                With = cookVariant.ProducesTag,
                                            });
                                    }
                                });
                            foreach (var cookVariant in t)
                            {
                                await writer.WritePropertyAsync(
                                    new PropertyElementProperties
                                    {
                                        Name = $"{cookVariant.TargetType}CookedContent",
                                        Value = $"$({cookVariant.TargetType}CookedContent){cookVariant.ProducesTag};",
                                    });
                            }
                        }
                    }
                    else
                    {
                        // Distribute cook jobs across multiple build nodes.
                        foreach (var cookVariant in cookMappings.Values)
                        {
                            await writer.WriteAgentNodeAsync(
                                new AgentNodeElementProperties
                                {
                                    AgentName = $"Cook {cookVariant.TargetType} {cookVariant.TargetPlatform} {cookVariant.CookFlavor}",
                                    AgentStage = "Windows Cook",
                                    AgentType = "Win64",
                                    NodeName = $"Cook {cookVariant.TargetType} {cookVariant.TargetPlatform} {cookVariant.CookFlavor}",
                                    Produces = cookVariant.ProducesTag,
                                    Requires = "$(EditorBinaries);$(BuildToolBinaries)",
                                },
                                async writer =>
                                {
                                    await writer.WriteCookAsync(
                                        new CookElementProperties
                                        {
                                            Project = "$(UProjectPath)",
                                            Platform = cookVariant.CookPlatform,
                                            Tag = cookVariant.ProducesTag,
                                            Versioned = cookVariant.CookSettings.CookVersioned ? "true" : "false",
                                            Arguments = cookVariant.CookSettings.GetCookArguments(),
                                        });

                                    await writer.WriteDoAsync(
                                        new DoElementProperties
                                        {
                                            If = "'$(IsUnrealEngineInstalled)' != 'true' and '$(UET_ZEN_PUBLISH_HOST)' != ''"
                                        },
                                        async writer =>
                                        {
                                            await writer.WriteCopyAsync(
                                                new CopyElementProperties
                                                {
                                                    From = "$(ProjectRoot)/Binaries/Win64/ZenLaunch.exe",
                                                    To = "$(EnginePath)/Engine/Binaries/Win64/ZenLaunch.exe",
                                                    If = "!Exists('$(EnginePath)/Engine/Binaries/Win64/ZenLaunch.exe')"
                                                });

                                            await writer.WriteStartElementAsync(null, "ZenExportSnapshot", null).ConfigureAwait(false);
                                            await writer.WriteAttributeStringAsync(null, "Project", null, "$(UProjectPath)").ConfigureAwait(false);
                                            await writer.WriteAttributeStringAsync(null, "Platform", null, cookVariant.CookPlatform).ConfigureAwait(false);
                                            await writer.WriteAttributeStringAsync(null, "DestinationStorageType", null, "Zen").ConfigureAwait(false);
                                            await writer.WriteAttributeStringAsync(null, "DestinationZenHost", null, "$(UET_ZEN_PUBLISH_HOST)").ConfigureAwait(false);
                                            await writer.WriteAttributeStringAsync(null, "DestinationIdentifier", null, $"{cookVariant.TargetType}CookedContent_{cookVariant.TargetPlatform}_{cookVariant.CookFlavor}_$(Timestamp)").ConfigureAwait(false);
                                            await writer.WriteAttributeStringAsync(null, "SnapshotDescriptorFile", null, $"$(ProjectRoot)/Saved/Cooked/{cookVariant.TargetType}CookedContent_{cookVariant.TargetPlatform}_{cookVariant.CookFlavor}-zen.json").ConfigureAwait(false);
                                            await writer.WriteEndElementAsync().ConfigureAwait(false);

                                            await writer.WriteTagAsync(
                                                new TagElementProperties
                                                {
                                                    Files = $"$(ProjectRoot)/Saved/Cooked/{cookVariant.TargetType}CookedContent_{cookVariant.TargetPlatform}_{cookVariant.CookFlavor}-zen.json",
                                                    With = cookVariant.ProducesTag,
                                                });

                                            await writer.WriteLogAsync(
                                                new LogElementProperties
                                                {
                                                    Message = $"Creating Zen snapshot descriptor file at: $(ProjectRoot)/Saved/Cooked/{cookVariant.TargetType}CookedContent_{cookVariant.TargetPlatform}_{cookVariant.CookFlavor}-zen.json"
                                                });
                                        });
                                });
                            await writer.WritePropertyAsync(
                                new PropertyElementProperties
                                {
                                    Name = $"{cookVariant.TargetType}CookedContent",
                                    Value = $"$({cookVariant.TargetType}CookedContent){cookVariant.ProducesTag};",
                                });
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
