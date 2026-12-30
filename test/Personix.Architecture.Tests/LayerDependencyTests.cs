namespace Personix.Architecture.Tests;

/// <summary>
/// Verifies Clean Architecture dependency rules. Dependencies point inward:
/// WebApi.Common -> Infrastructure / Persistence -> Application -> Domain.
/// PluginContracts stays free of the inner layers, and the test-only
/// Personix.Environment must never be referenced by production (src/) code.
/// </summary>
public sealed class LayerDependencyTests
{
    private const string Domain = "Personix.Domain";
    private const string Networking = "Personix.Networking";
    private const string Application = "Personix.Application";
    private const string Infrastructure = "Personix.Infrastructure";
    private const string Persistence = "Personix.Persistence";
    private const string WebApiCommon = "Personix.WebApi.Common";
    private const string Environment = "Personix.Environment";

    [Fact]
    public void Domain_ShouldNotDependOn_AnyOtherLayer()
    {
        var result = Types.InAssembly(AssemblyReferences.Domain)
            .Should()
            .NotHaveDependencyOnAny(Networking, Application, Infrastructure, Persistence, WebApiCommon)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe("Domain", result));
    }

    [Fact]
    public void Networking_ShouldOnlyDependOn_Domain()
    {
        // The wire contract sits at the bottom next to Domain: it may use domain models (addresses) but
        // must not reach up into any layer above, so every layer can reference it downward.
        var result = Types.InAssembly(AssemblyReferences.Networking)
            .Should()
            .NotHaveDependencyOnAny(Application, Infrastructure, Persistence, WebApiCommon)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe("Networking", result));
    }

    [Fact]
    public void Application_ShouldNotDependOn_OuterLayers()
    {
        var result = Types.InAssembly(AssemblyReferences.Application)
            .Should()
            .NotHaveDependencyOnAny(Infrastructure, Persistence, WebApiCommon)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe("Application", result));
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOn_PersistenceOrWebApiCommon()
    {
        var result = Types.InAssembly(AssemblyReferences.Infrastructure)
            .Should()
            .NotHaveDependencyOnAny(Persistence, WebApiCommon)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe("Infrastructure", result));
    }

    [Fact]
    public void Persistence_ShouldNotDependOn_InfrastructureOrWebApiCommon()
    {
        var result = Types.InAssembly(AssemblyReferences.Persistence)
            .Should()
            .NotHaveDependencyOnAny(Infrastructure, WebApiCommon)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe("Persistence", result));
    }

    [Fact]
    public void PluginContracts_ShouldNotDependOn_InnerLayers()
    {
        var result = Types.InAssembly(AssemblyReferences.PluginContracts)
            .Should()
            .NotHaveDependencyOnAny(Application, Infrastructure, Persistence)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe("PluginContracts", result));
    }

    [Fact]
    public void Production_ShouldNotDependOn_TestEnvironment()
    {
        var result = Types.InAssemblies(AssemblyReferences.Production)
            .Should()
            .NotHaveDependencyOn(Environment)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe("Production code", result));
    }

    private static string Describe(string layer, TestResult result)
        => $"{layer} has forbidden dependencies. Violations: {string.Join(", ", result.FailingTypeNames ?? [])}";
}
