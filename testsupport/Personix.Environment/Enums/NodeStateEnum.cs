namespace Personix.Environment.Enums;

/// <summary>
/// Reachability of a node registered in the simulated network. The map answers
/// "does it exist at all", this enum answers "does it respond right now".
/// Extensible as the scenarios we test grow.
/// </summary>
internal enum NodeStateEnum : byte
{
    Offline,
    Online,
}