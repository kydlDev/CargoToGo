// SourceRules.cs - the game-free decision whether a container may hand materials to a cargo.

using CargoToGo.Core;

namespace CargoToGo.Features.Packing.Domain;

/// <summary>What the game says about one container in range, read by PackSources before it asks SourceRules.</summary>
internal readonly struct ContainerFacts
{
    internal ContainerFacts(bool networked, bool gravestone, bool inUse, bool vehicle, bool vehicleInUse,
        bool access)
    {
        Networked = networked;
        Gravestone = gravestone;
        InUse = inUse;
        Vehicle = vehicle;
        VehicleInUse = vehicleInUse;
        Access = access;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ContainerFacts.ContainerFacts", RuleLog.StatusSeconds,
                $"ContainerFacts.ContainerFacts({Summary})");
        }
    }

    /// <summary>The container's own or its cart's / ship's ZNetView is valid and it has an inventory.</summary>
    internal bool Networked { get; }

    internal bool Gravestone { get; }

    /// <summary>Somebody has the container open right now.</summary>
    internal bool InUse { get; }

    /// <summary>The storage of a cart or a ship (Container.m_rootObjectOverride is set).</summary>
    internal bool Vehicle { get; }

    /// <summary>A cart somebody is pulling (vanilla refuses to open it then, Container.RPC_RequestOpen).</summary>
    internal bool VehicleInUse { get; }

    /// <summary>Container.CheckAccess for the player (private chests of other players say no).</summary>
    internal bool Access { get; }

    /// <summary>The facts in one line, for the log.</summary>
    internal string Summary =>
        $"networked={Networked}, gravestone={Gravestone}, inUse={InUse}, vehicle={Vehicle}, " +
        $"vehicleInUse={VehicleInUse}, access={Access}";
}

/// <summary>
///     Whether a container in range may hand materials to a cargo. Kept free of Unity / Valheim types so the unit tests
///     cover it; PackSources reads the facts from the game and asks here.
/// </summary>
internal static class SourceRules
{
    /// <summary>
    ///     A networked container that is not a gravestone, nobody has open and the player may open. The storage of a
    ///     cart or a ship counts only with <paramref name="includeVehicles" />, and a cart somebody pulls never does.
    /// </summary>
    internal static bool IsUsable(ContainerFacts facts, bool includeVehicles)
    {
        bool basic = facts.Networked && !facts.Gravestone && !facts.InUse && facts.Access;
        bool vehicleOk = !facts.Vehicle || (includeVehicles && !facts.VehicleInUse);
        bool usable = basic && vehicleOk;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("SourceRules.IsUsable", RuleLog.StatusSeconds,
                $"SourceRules.IsUsable: returns {usable} - {facts.Summary}, includeVehicles={includeVehicles}");
        }

        return usable;
    }
}
