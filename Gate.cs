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
        public Vagon Cart;
        public bool[] Earned = new bool[0];
    }

    private static readonly FrameState frame = new FrameState();

    // Empty string = permanently unresolved (item exists but has no prefab anywhere).
    private const string Unresolved = "";

    private static readonly ConditionalWeakTable<SharedData, string> prefabNames = new ConditionalWeakTable<SharedData, string>();

    public static bool CanTeleport(Player player, ItemData item, bool portalAllowsAll = false)
    {
        return CollectBlockers(player, item, portalAllowsAll, null, "");
    }

    public static bool CollectBlockers(Player player, ItemData item, bool portalAllowsAll, List<Hints.Blocked> blocked, string where)
    {
        return Collect(player, item, portalAllowsAll, blocked, where, null);
    }

    // where == null means the item sits inside a bag; the " in your <bag>" text is built
    // only if the item actually turns out to be blocked.
    private static bool Collect(Player player, ItemData item, bool portalAllowsAll, List<Hints.Blocked> blocked, string where, string bagName)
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
            blocked.Add(new Hints.Blocked { Item = item, Where = where ?? (" in your " + bagName) });
        }
        if (contents != null)
        {
            foreach (ItemData inner in contents.GetAllItems())
            {
                if (!Collect(player, inner, portalAllowsAll, blocked, null, item.m_shared.m_name))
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
        return IsTierUnlocked(player, tier, allowBypass: true);
    }

    public static bool IsTierUnlocked(Player player, Tier tier, bool allowBypass)
    {
        if (allowBypass && IsBypassing(player))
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
        frame.Cart = CartPulled(player);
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

    private static Vagon CartPulled(Player player)
    {
        if (!Settings.GateCompanionCargo.Value)
        {
            return null;
        }
        Vagon cart = Carts.CartPulledBy(player);
        return (cart != null && cart.m_container != null) ? cart : null;
    }

    // Cart the player is pulling right now (cached for the frame); null if none or gating is off.
    public static Vagon CartFor(Player player)
    {
        return ThisFrame(player).Cart;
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

    // Tier whose Hint explains why this item is blocked, or null if the item should not
    // produce a hint (NeverTeleport, cheat tier the final tier doesn't cover, no tiers).
    public static Tier HintTier(ItemData item)
    {
        Tier final = FinalTier();
        if (final == null)
        {
            return null;
        }
        string name = PrefabName(item);
        if (name != null && Settings.NeverTeleportItems.Contains(name))
        {
            return null;
        }
        if (item.m_shared.m_toolTier >= 1000)
        {
            return (Settings.FinalTierIncludesCheatTier.Value && final.AllowEverything) ? final : null;
        }
        return (name != null ? TierFor(name) : null) ?? final;
    }

    private static Tier FinalTier()
    {
        List<Tier> tiers = Settings.Tiers;
        return tiers.Count == 0 ? null : tiers[tiers.Count - 1];
    }

    private static bool FinalTierUnlocksEverything(Player player)
    {
        Tier tier = FinalTier();
        if (tier != null && tier.AllowEverything)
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
            return value == Unresolved ? null : value;
        }
        if (item.m_dropPrefab != null)
        {
            value = item.m_dropPrefab.name;
        }
        else if (ObjectDB.instance != null)
        {
            if (ObjectDB.instance.TryGetItemPrefab(item.m_shared, out GameObject prefab) && prefab != null)
            {
                value = prefab.name;
            }
            else
            {
                // ObjectDB is up and the item is unknown to it: it will never resolve.
                prefabNames.Add(item.m_shared, Unresolved);
                return null;
            }
        }
        if (value != null)
        {
            prefabNames.Add(item.m_shared, value);
        }
        return value;
    }
}
