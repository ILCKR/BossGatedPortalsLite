using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Jotunn;
using Logger = Jotunn.Logger;
using UnityEngine;

using ItemData = ItemDrop.ItemData;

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
                || string.IsNullOrEmpty(Settings.HintFormat.Value))
            {
                return true;
            }
            string text = BuildMessage();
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

    private static float lastHintTime = float.NegativeInfinity;

    public static string BuildMessage()
    {
        Tier earliest = null;
        Blocked earliestBlocked = default(Blocked);
        foreach (Blocked candidate in LastBlocked)
        {
            Tier tier = Gate.HintTier(candidate.Item);
            if (tier == null)
            {
                continue;
            }
            if (earliest == null || tier.Index < earliest.Index)
            {
                earliest = tier;
                earliestBlocked = candidate;
            }
        }
        if (earliest == null || string.IsNullOrEmpty(earliest.Hint))
        {
            return null;
        }
        return Settings.HintFormat.Value
            .Replace("{hint}", earliest.Hint)
            .Replace("{item}", earliestBlocked.Item.m_shared.m_name)
            .Replace("{where}", earliestBlocked.Where ?? "");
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
