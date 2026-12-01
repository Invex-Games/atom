namespace Invex.Atom.Module.GitVersion.Providers;

/// <summary>
///     Provides the build ID using GitVersion.
/// </summary>
/// <remarks>
///     This provider executes the GitVersion tool to extract the full semantic version,
///     which is then used as the build ID. It installs the pinned <see cref="GitVersionTool.Version" /> of GitVersion.Tool
///     when needed.
/// </remarks>
internal sealed class GitVersionBuildIdProvider(
    IDotnetToolInstallHelper dotnetToolInstallHelper,
    IProcessRunner processRunner,
    IBuildOptionService buildOptionService,
    IRootedFileSystem fileSystem,
    ILogger<GitVersionBuildIdProvider> logger
) : IBuildIdProvider
{
    private readonly Lock _lock = new();

    /// <summary>
    ///     Gets the build ID, derived from GitVersion's FullSemVer.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    ///     Thrown if GitVersion is not enabled via <see cref="GitVersionProvideBuildIdOption" />
    ///     or if the build ID cannot be determined from GitVersion's output.
    /// </exception>
    [field: AllowNull]
    [field: MaybeNull]
    public string BuildId
    {
        get
        {
            if (!GitVersionProvideBuildIdOption.IsEnabled(buildOptionService.Options))
                throw new InvalidOperationException(
                    "GitVersion is not enabled for build ID generation. Ensure GitVersionProvideBuildIdOption is enabled.");

            if (field is { Length: > 0 })
                return field;

            var cacheKey = GitVersionCacheKey.Compute(processRunner, fileSystem);

            lock (_lock)
            {
                JsonElement jsonOutput;

                if (GitVersionCache.TryRead(fileSystem, cacheKey, logger) is { } cachedOutput)
                {
                    jsonOutput = cachedOutput;
                }
                else
                {
                    dotnetToolInstallHelper.InstallTool(GitVersionTool.PackageId, GitVersionTool.Version);

                    var gitVersionResult = processRunner.Run(new("dotnet", GitVersionTool.OutputJsonArguments)
                    {
                        InvocationLogLevel = LogLevel.Debug,
                    });

                    jsonOutput = JsonSerializer.Deserialize(gitVersionResult.Output,
                        JsonElementContext.Default.JsonElement);

                    GitVersionCache.Write(fileSystem, cacheKey, jsonOutput);
                }

                var buildId = jsonOutput
                    .GetProperty("FullSemVer")
                    .GetString();

                return field = buildId ?? throw new InvalidOperationException("Failed to determine build ID");
            }
        }
    }

    /// <summary>
    ///     Gets a group identifier for the given build ID, typically representing the major.minor.patch version.
    /// </summary>
    /// <param name="buildId">The build ID (expected to be a semantic version string).</param>
    /// <returns>A string representing the major.minor.patch group.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the build ID cannot be parsed as a semantic version.</exception>
    public string GetBuildIdGroup(string buildId) =>
        !SemVer.TryParse(buildId, out var version)
            ? throw new InvalidOperationException($"Failed to parse build ID '{buildId}' as a semantic version.")
            : $"{version.Major}.{version.Minor}.{version.Patch}";
}
