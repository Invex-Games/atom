using System.Reflection;
using System.Runtime.Versioning;
using Invex.Atom.Workflows.Options;

namespace Invex.Atom.Workflows.Tests;

[TestFixture]
public class SetupDotnetOptionsTests
{
    [Test]
    public void Dotnet_WithMajorVersion_InstallsThatMajorVersion()
    {
        // Act
        var step = BuildOptions.Steps.SetupDotnet.Dotnet(11,
            SetupDotnetStep.DotnetQuality.Preview,
            true,
            "**/packages.lock.json");

        // Assert
        step.ShouldBe(new("11.0.x", SetupDotnetStep.DotnetQuality.Preview, true, "**/packages.lock.json"));
    }

    [Test]
    public void Dotnet_WithoutMajorVersion_InstallsBuildProjectMajorVersion()
    {
        // Arrange
        var expectedMajorVersion = BuildProjectDotnetVersion.GetMajorVersion();

        // Act
        var step = BuildOptions.Steps.SetupDotnet.Dotnet();

        // Assert
        step.DotnetVersion.ShouldBe($"{expectedMajorVersion}.0.x");
        step.Quality.ShouldBeNull();
        step.Cache.ShouldBeFalse();
        step.LockFile.ShouldBeNull();
    }

    [Test]
    public void GetMajorVersion_WithAssembly_ReturnsItsTargetFrameworkMajorVersion()
    {
        // Arrange
        var testAssembly = typeof(SetupDotnetOptionsTests).Assembly;
        var expectedMajorVersion = new FrameworkName(testAssembly
                .GetCustomAttribute<TargetFrameworkAttribute>()!
                .FrameworkName)
            .Version
            .Major;

        // Act / Assert
        BuildProjectDotnetVersion.GetMajorVersion(testAssembly).ShouldBe(expectedMajorVersion);
    }

    [Test]
    public void GetMajorVersion_WithNullAssembly_ReturnsNull() =>
        BuildProjectDotnetVersion.GetMajorVersion(null).ShouldBeNull();

    [TestCase(".NETCoreApp,Version=v10.0", 10)]
    [TestCase(".NETCoreApp,Version=v11.0", 11)]
    [TestCase(".NETCoreApp,Version=v8.0,Profile=Client", 8)]
    [TestCase(".NETStandard,Version=v2.0", null)]
    [TestCase(".NETFramework,Version=v4.8", null)]
    [TestCase("not a framework name", null)]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void ParseMajorVersion_ReturnsExpectedMajorVersion(string? frameworkName, int? expected) =>
        BuildProjectDotnetVersion.ParseMajorVersion(frameworkName).ShouldBe(expected);
}
