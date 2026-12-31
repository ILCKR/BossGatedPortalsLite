using System.Collections.Generic;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace BossGatedPortalsLite;

internal class StatusCommand : ConsoleCommand
{
    public override string Name => "itemgate";

    public override string Help => "itemgate status - Boss Gated Portals Lite tiers for the world and for you";

    public override List<string> CommandOptionList()
    {
        return new List<string> { "status" };
    }

    public override void Run(string[] args, Terminal context)
    {
        string obj = (args.Length != 0) ? args[0].ToLowerInvariant() : "";
        if (obj != "status")
        {
            context.AddString("Usage: itemgate status");
            return;
        }
        if (!Settings.StatusCommand.Value)
        {
            context.AddString("itemgate status is turned off (StatusCommand).");
            return;
        }
        if (!SynchronizationManager.Instance.PlayerIsAdmin)
        {
            context.AddString("itemgate is for server admins only.");
            return;
        }
        Player localPlayer = Player.m_localPlayer;
        if (localPlayer == null || ZoneSystem.instance == null)
        {
            context.AddString("Join a world first.");
            return;
        }
        context.AddString($"{BossGatedPortalsLitePlugin.PluginName} {BossGatedPortalsLitePlugin.PluginVersion} - Enabled={Settings.Enabled.Value}, "
            + $"UnlockWhen={Settings.UnlockWhen.Value}, "
            + $"Cumulative={Settings.CumulativeTiers.Value}, AdminBypass={Settings.AdminBypass.Value}");
        foreach (Tier tier in Settings.Tiers)
        {
            bool worldUnlocked = !string.IsNullOrEmpty(tier.GlobalKey) && ZoneSystem.instance.GetGlobalKey(tier.GlobalKey);
            bool dropHeld = !string.IsNullOrEmpty(tier.BossItemToken) && localPlayer.IsMaterialKnown(tier.BossItemToken);
            // Raw answer (no AdminBypass) so the status never claims a locked tier is open.
            bool unlockedForPlayer = Gate.IsTierUnlocked(localPlayer, tier, allowBypass: false);
            context.AddString($"T{tier.Index} {tier.Name}: world {(worldUnlocked ? "UNLOCKED" : "locked")} ({tier.GlobalKey}), "
                + "you " + (dropHeld ? "have" : "have not") + " held " + tier.BossItem + " -> "
                + (unlockedForPlayer ? "UNLOCKED" : "LOCKED") + " for you");
        }
    }
}