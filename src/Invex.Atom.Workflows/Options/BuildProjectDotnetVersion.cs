namespace Invex.Atom.Workflows.Options;

/// <summary>
///     Finds the .NET major version that the build project running Atom targets.
/// </summary>
internal static class BuildProjectDotnetVersion
{
    private const string NetCoreAppIdentifier = ".NETCoreApp";

    /// <summary>
    ///     Gets the .NET major version of the build project running Atom.
    /// </summary>
    /// <returns>
    ///     The major version from the entry assembly's target framework (for example, 10 for <c>net10.0</c>), or the
    ///     major version of the running .NET runtime when the entry assembly doesn't name a .NET target framework.
    /// </returns>
    public static int GetMajorVersion() =>
        GetMajorVersion(Assembly.GetEntryAssembly()) ?? Environment.Version.Major;

    /// <summary>
    ///     Gets the .NET major version that an assembly targets.
    /// </summary>
    /// <param name="assembly">The assembly to inspect.</param>
    /// <returns>
    ///     The major version from the assembly's <see cref="TargetFrameworkAttribute" />, or null if the assembly is null
    ///     or doesn't target .NET (Core).
    /// </returns>
    public static int? GetMajorVersion(Assembly? assembly) =>
        ParseMajorVersion(assembly
            ?.GetCustomAttribute<TargetFrameworkAttribute>()
            ?.FrameworkName);

    /// <summary>
    ///     Parses the .NET major version from a target framework name such as <c>.NETCoreApp,Version=v10.0</c>.
    /// </summary>
    /// <param name="frameworkName">The target framework name.</param>
    /// <returns>The major version, or null if the name is missing, malformed or not a .NET (Core) framework.</returns>
    public static int? ParseMajorVersion(string? frameworkName)
    {
        if (string.IsNullOrWhiteSpace(frameworkName))
            return null;

        FrameworkName parsed;

        try
        {
            parsed = new(frameworkName);
        }
        catch (ArgumentException)
        {
            return null;
        }

        return parsed.Identifier == NetCoreAppIdentifier
            ? parsed.Version.Major
            : null;
    }
}
