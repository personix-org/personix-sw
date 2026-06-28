namespace Personix.Architecture.Tests;

/// <summary>
/// Verifies naming conventions bound to namespace/folder (per the project spec): a type living
/// in a given folder must carry the matching suffix, regardless of which layer it sits in.
/// Most rules match nothing today — they guard the convention the moment such a type appears.
/// </summary>
public sealed class NamingConventionTests
{
    [Fact]
    public void Models_ShouldEndWith_Model() => AssertSuffix(".Models", "Model");

    [Fact]
    public void Enums_ShouldEndWith_Enum() => AssertSuffix(".Enums", "Enum");

    [Fact]
    public void Entities_ShouldEndWith_EntityOrEntityConfiguration()
        => AssertSuffix(".Entities", "Entity", "EntityConfiguration");

    [Fact]
    public void Options_ShouldEndWith_Options() => AssertSuffix(".Options", "Options");

    [Fact]
    public void Dtos_ShouldEndWith_Dto() => AssertSuffix(".Dtos", "Dto");

    [Fact]
    public void Repositories_ShouldEndWith_Repository() => AssertSuffix(".Repositories", "Repository");

    [Fact]
    public void Workers_ShouldEndWith_Worker() => AssertSuffix(".Workers", "Worker");

    [Fact]
    public void Clients_ShouldEndWith_Client() => AssertSuffix(".Clients", "Client");

    /// <summary>
    /// Every type whose namespace contains <paramref name="folderSegment"/> (across production
    /// assemblies) must end with one of <paramref name="allowedSuffixes"/>.
    /// </summary>
    private static void AssertSuffix(string folderSegment, params string[] allowedSuffixes)
    {
        var violations = Types.InAssemblies(AssemblyReferences.Production)
            .That()
            .ResideInNamespaceContaining(folderSegment)
            .GetTypes()
            .Where(type => !type.Name.Contains('<')) // skip compiler-generated types
            .Where(type => !allowedSuffixes.Any(suffix => type.Name.EndsWith(suffix, StringComparison.Ordinal)))
            .Select(type => type.FullName)
            .ToList();

        violations.ShouldBeEmpty(
            $"Types in a '{folderSegment}' namespace must end with one of: {string.Join(" / ", allowedSuffixes)}. "
            + $"Violations: {string.Join(", ", violations)}");
    }
}
