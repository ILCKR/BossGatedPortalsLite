using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Jotunn;
using Logger = Jotunn.Logger;
using UnityEngine;

using ItemData = ItemDrop.ItemData;
using SharedData = ItemDrop.ItemData.SharedData;

namespace BossGatedPortalsLite;

internal static class Hints
{
    internal struct Blocked
    {
        public ItemData Item;
        public string Where;
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Message))]
    private static class PlayerMessagePatch
    {
        private static bool Prefix(Player __instance, ref MessageHud.MessageType type, ref string msg)
        {
            try
            {
                return SwapForHint(__instance, ref type, ref msg);
            }
            catch (Exception e)
            {
                Failsafe.Report("Unlock hint", e);
                return true;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool SwapForHint(Player player, ref MessageHud.MessageType type, ref string msg)
        {
            if (msg != "$msg_noteleport" || player != Player.m_localPlayer || !Settings.Enabled.Value
                || (PortalLocked == null && string.IsNullOrEmpty(Settings.HintFormat.Value)))
            {
                return true;
            }
            string text = PortalLocked ?? BuildMessage();
            if (text == null)
            {
                return true;
            }
            if (Time.time - lastHintTime < Settings.HintCooldownSeconds.Value)
            {
                return false;
            }
            lastHintTime = Time.time;
            msg = text;
            type = (Settings.HintPosition.Value == HintPosition.TopLeft)
                ? MessageHud.MessageType.TopLeft
                : MessageHud.MessageType.Center;
            return true;
        }
    }

    public static readonly List<Blocked> LastBlocked = new List<Blocked>();

    public static string PortalLocked;

    public const string DefaultFormat = "An item{where} blocks the portal. {hint}";

    private static float lastHintTime = float.NegativeInfinity;

    public static string BuildMessage()
    {
        List<Tier> tiers = Settings.Tiers;
        if (tiers.Count == 0)
        {
            return null;
        }
        Tier tier = tiers[tiers.Count - 1];
        Tier tier2 = null;
        Blocked blocked = default(Blocked);
        foreach (Blocked item2 in LastBlocked)
        {
            ItemData item = item2.Item;
            string text = Gate.PrefabName(item);
            if (text != null && Settings.NeverTeleportItems.Contains(text))
            {
                continue;
            }
            Tier tier3;
            if (item.m_shared.m_toolTier >= 1000)
            {
                if (!Settings.FinalTierIncludesCheatTier.Value || !tier.AllowEverything)
                {
                    continue;
                }
                tier3 = tier;
            }
            else
            {
                tier3 = ((text != null) ? Gate.TierFor(text) : null) ?? tier;
            }
            if (tier2 == null || tier3.Index < tier2.Index)
            {
                tier2 = tier3;
                blocked = item2;
            }
        }
        if (tier2 == null || string.IsNullOrEmpty(tier2.Hint))
        {
            return null;
        }
        return Settings.HintFormat.Value
            .Replace("{hint}", tier2.Hint)
            .Replace("{item}", blocked.Item.m_shared.m_name)
            .Replace("{where}", blocked.Where ?? "");
    }

    public static void LogUntieredItems()
    {
        if (ObjectDB.instance == null)
        {
            return;
        }
        List<string> list = new List<string>();
        foreach (GameObject item in ObjectDB.instance.m_items)
        {
            ItemDrop val = (item != null) ? item.GetComponent<ItemDrop>() : null;
            if (val != null && !val.m_itemData.m_shared.m_teleportable
                && !Settings.NeverTeleportItems.Contains(item.name)
                && Gate.TierFor(item.name) == null)
            {
                list.Add(item.name);
            }
        }
        if (list.Count == 0)
        {
            Logger.LogInfo("LogItemChecks: every teleport-blocked item is listed in a tier.");
            return;
        }
        Logger.LogInfo("LogItemChecks: teleport-blocked items not in any tier (locked until the final tier): "
            + string.Join(", ", list.OrderBy(n => n)));
    }
}