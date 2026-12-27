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
        context.AddString(string.Format("Boss Gated Portals Lite {0} - Enabled={1}, ", "1.0.0", Settings.Enabled.Value)
            + $"UnlockWhen={Settings.UnlockWhen.Value}, "
            + $"Cumulative={Settings.CumulativeTiers.Value}, AdminBypass={Settings.AdminBypass.Value}");
        foreach (Tier tier in Settings.Tiers)
        {
            bool flag2 = !string.IsNullOrEmpty(tier.GlobalKey) && ZoneSystem.instance.GetGlobalKey(tier.GlobalKey);
            bool flag3 = !string.IsNullOrEmpty(tier.BossItemToken) && localPlayer.IsMaterialKnown(tier.BossItemToken);
            bool flag4 = Gate.IsTierUnlocked(localPlayer, tier);
            context.AddString(string.Format("T{0} {1}: world {2} ({3}), ", tier.Index, tier.Name, flag2 ? "UNLOCKED" : "locked", tier.GlobalKey)
                + "you " + (flag3 ? "have" : "have not") + " held " + tier.BossItem + " -> "
                + (flag4 ? "UNLOCKED" : "LOCKED") + " for you");
        }
    }
}