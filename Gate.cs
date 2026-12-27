using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Jotunn.Managers;
using UnityEngine;

using ItemData = ItemDrop.ItemData;
using SharedData = ItemDrop.ItemData.SharedData;

namespace BossGatedPortalsLite;

internal static class Gate
{
    private class FrameState
    {
        public int Frame = -1;
        public Player Player;
        public List<Tier> Tiers;
        public bool TeleportAll;
        public bool[] Earned = new bool[0];
    }

    private static readonly FrameState frame = new FrameState();

    private static readonly ConditionalWeakTable<SharedData, string> prefabNames = new ConditionalWeakTable<SharedData, string>();

    public static bool CanTeleport(Player player, ItemData item, bool portalAllowsAll = false)
    {
        return CollectBlockers(player, item, portalAllowsAll, null, "");
    }

    public static bool CollectBlockers(Player player, ItemData item, bool portalAllowsAll, List<Hints.Blocked> blocked, string where)
    {
        Inventory contents = Bags.Contents(item);
        bool vanillaTeleportable = contents != null || item.m_shared.m_teleportable;
        bool allowed = CanTeleportItem(player, item, vanillaTeleportable, portalAllowsAll);
        if (!allowed)
        {
            if (blocked == null)
            {
                return false;
            }
            blocked.Add(new Hints.Blocked { Item = item, Where = where });
        }
        if (contents != null)
        {
            string text = " in your " + item.m_shared.m_name;
            foreach (ItemData inner in contents.GetAllItems())
            {
                if (!CollectBlockers(player, inner, portalAllowsAll, blocked, text))
                {
                    if (blocked == null)
                    {
                        return false;
                    }
                    allowed = false;
                }
            }
        }
        return allowed;
    }

    private static bool CanTeleportItem(Player player, ItemData item, bool vanillaTeleportable, bool portalAllowsAll)
    {
        bool cheatTier = item.m_shared.m_toolTier >= 1000;
        bool allowAll = portalAllowsAll || ThisFrame(player).TeleportAll;
        if (!Settings.Enabled.Value)
        {
            if (!cheatTier)
            {
                return allowAll || vanillaTeleportable;
            }
            return false;
        }
        string name = PrefabName(item);
        if (name != null && Settings.NeverTeleportItems.Contains(name))
        {
            return false;
        }
        if (cheatTier)
        {
            if (Settings.FinalTierIncludesCheatTier.Value)
            {
                return FinalTierUnlocksEverything(player);
            }
            return false;
        }
        if (allowAll && Settings.RespectVanillaAllowAll.Value)
        {
            return true;
        }
        Tier tier = name != null ? TierFor(name) : null;
        if (vanillaTeleportable && (tier == null || !Settings.LockListedItemsAlways.Value))
        {
            if (tier != null)
            {
                Compatibility.WarnListedButTeleportable(name, tier);
            }
            return true;
        }
        if (tier == null || !IsTierUnlocked(player, tier))
        {
            return FinalTierUnlocksEverything(player);
        }
        return true;
    }

    public static bool IsTierUnlocked(Player player, Tier tier)
    {
        if (IsBypassing(player))
        {
            return true;
        }
        bool[] earned = ThisFrame(player).Earned;
        int last = Settings.CumulativeTiers.Value ? earned.Length - 1 : tier.Index;
        for (int i = tier.Index; i <= last && i < earned.Length; i++)
        {
            if (earned[i])
            {
                return true;
            }
        }
        return false;
    }

    private static FrameState ThisFrame(Player player)
    {
        List<Tier> tiers = Settings.Tiers;
        if (frame.Frame == Time.frameCount && frame.Player == player && frame.Tiers == tiers)
        {
            return frame;
        }
        frame.Frame = Time.frameCount;
        frame.Player = player;
        frame.Tiers = tiers;
        frame.TeleportAll = Failsafe.TeleportAllSet();
        if (frame.Earned.Length != tiers.Count)
        {
            frame.Earned = new bool[tiers.Count];
        }
        for (int i = 0; i < tiers.Count; i++)
        {
            frame.Earned[i] = IsTierEarned(player, tiers[i]);
        }
        return frame;
    }

    public static bool IsTierEarned(Player player, Tier tier)
    {
        if (Settings.NeedsBossKill && (string.IsNullOrEmpty(tier.GlobalKey) || !ZoneSystem.instance.GetGlobalKey(tier.GlobalKey)))
        {
            return false;
        }
        if (Settings.NeedsBossDrop && (string.IsNullOrEmpty(tier.BossItemToken) || !player.IsMaterialKnown(tier.BossItemToken)))
        {
            return false;
        }
        return true;
    }

    public static Tier TierFor(string prefab)
    {
        if (!Settings.TierOfItem.TryGetValue(prefab, out Tier tier))
        {
            return null;
        }
        return tier;
    }

    private static bool FinalTierUnlocksEverything(Player player)
    {
        List<Tier> tiers = Settings.Tiers;
        if (tiers.Count == 0)
        {
            return false;
        }
        Tier tier = tiers[tiers.Count - 1];
        if (tier.AllowEverything)
        {
            return IsTierUnlocked(player, tier);
        }
        return false;
    }

    private static bool IsBypassing(Player player)
    {
        if (Settings.AdminBypass.Value && player == Player.m_localPlayer)
        {
            return SynchronizationManager.Instance.PlayerIsAdmin;
        }
        return false;
    }

    public static string PrefabName(ItemData item)
    {
        if (prefabNames.TryGetValue(item.m_shared, out string value))
        {
            return value;
        }
        GameObject prefab = null;
        if (item.m_dropPrefab != null)
        {
            value = item.m_dropPrefab.name;
        }
        else if (ObjectDB.instance != null && ObjectDB.instance.TryGetItemPrefab(item.m_shared, out prefab) && prefab != null)
        {
            value = prefab.name;
        }
        if (value != null)
        {
            prefabNames.Remove(item.m_shared);
            prefabNames.Add(item.m_shared, value);
        }
        return value;
    }
}