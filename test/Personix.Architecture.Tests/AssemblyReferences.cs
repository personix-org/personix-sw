using System.Reflection;

namespace Personix.Architecture.Tests;

/// <summary>
/// Central assembly references used across the architecture tests. Each assembly is resolved
/// via its layer-specific <c>AssemblyMarker</c> anchor type.
/// </summary>
internal static class AssemblyReferences
{
    internal static readonly Assembly Domain = typeof(global::Personix.Domain.AssemblyMarker).Assembly;
    internal static readonly Assembly Networking = typeof(global::Personix.Networking.AssemblyMarker).Assembly;
    internal static readonly Assembly Application = typeof(global::Personix.Application.AssemblyMarker).Assembly;
    internal static readonly Assembly Infrastructure = typeof(global::Personix.Infrastructure.AssemblyMarker).Assembly;
    internal static readonly Assembly Persistence = typeof(global::Personix.Persistence.AssemblyMarker).Assembly;
    internal static readonly Assembly WebApiCommon = typeof(global::Personix.WebApi.Common.AssemblyMarker).Assembly;
    internal static readonly Assembly PluginContracts = typeof(global::Personix.PluginContracts.AssemblyMarker).Assembly;

    /// <summary>All production (src/) assemblies — used for rules that must hold across the board.</summary>
    internal static readonly Assembly[] Production =
        [Domain, Networking, Application, Infrastructure, Persistence, WebApiCommon, PluginContracts];
}
