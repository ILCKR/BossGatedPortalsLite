using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

using ItemData = ItemDrop.ItemData;
using SharedData = ItemDrop.ItemData.SharedData;

namespace BossGatedPortalsLite;

[HarmonyPatch(typeof(Inventory), nameof(Inventory.IsTeleportable))]
internal static class InventoryIsTeleportablePatch
{
    private static int ownCheckDepth;
    private static bool ownAllowAll;
    private static readonly List<Hints.Blocked> scratch = new List<Hints.Blocked>();

    [HarmonyPriority(800)]
    private static void Prefix(Inventory __instance, bool allowAllItems, out bool __state)
    {
        __state = false;
        try
        {
            __state = EnterOwnCheck(__instance, allowAllItems);
        }
        catch (Exception e)
        {
            Failsafe.Report("Portal item check (start)", e);
        }
    }

    [HarmonyPriority(800)]
    private static void Postfix(Inventory __instance, bool allowAllItems, ref bool __result)
    {
        try
        {
            Gatekeep(__instance, allowAllItems, ref __result);
        }
        catch (Exception e)
        {
            Failsafe.Report("Portal item check", e);
        }
    }

    private static void Finalizer(bool __state)
    {
        if (__state)
        {
            ownCheckDepth--;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool EnterOwnCheck(Inventory inventory, bool allowAllItems)
    {
        Player localPlayer = Player.m_localPlayer;
        if (localPlayer == null || localPlayer.GetInventory() != inventory)
        {
            return false;
        }
        if (ownCheckDepth++ == 0)
        {
            ownAllowAll = allowAllItems;
        }
        return true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Gatekeep(Inventory inventory, bool allowAllItems, ref bool result)
    {
        Player localPlayer = Player.m_localPlayer;
        if (!Settings.Enabled.Value || localPlayer == null)
        {
            return;
        }
        Vagon val = AttachedCart(localPlayer);
        Inventory val2 = (val != null && val.m_container != null) ? val.m_container.GetInventory() : null;
        bool flag = localPlayer.GetInventory() == inventory;
        if (!flag && ownCheckDepth > 0)
        {
            scratch.Clear();
            AddBlocked(localPlayer, inventory, allowAllItems, " in your backpack", scratch);
            if (allowAllItems == ownAllowAll)
            {
                foreach (Hints.Blocked item in scratch)
                {
                    if (!Listed(item.Item))
                    {
                        Hints.LastBlocked.Add(item);
                    }
                }
            }
            result = scratch.Count == 0;
            return;
        }
        if (!flag && inventory != val2)
        {
            if (!Bags.IsBagIn(localPlayer.GetInventory(), inventory))
            {
                return;
            }
            result = true;
            foreach (ItemData allItem in inventory.GetAllItems())
            {
                result &= Gate.CanTeleport(localPlayer, allItem, allowAllItems);
            }
            return;
        }
        Hints.LastBlocked.Clear();
        Hints.PortalLocked = null;
        AddBlocked(localPlayer, inventory, allowAllItems, flag ? "" : (" in your " + val.GetHoverName()));
        if (flag && val2 != null)
        {
            AddBlocked(localPlayer, val2, allowAllItems, " in your " + val.GetHoverName());
        }
        result = Hints.LastBlocked.Count == 0;
    }

    private static bool Listed(ItemData item)
    {
        foreach (Hints.Blocked item2 in Hints.LastBlocked)
        {
            if (item2.Item == item)
            {
                return true;
            }
        }
        return false;
    }

    private static void AddBlocked(Player player, Inventory inventory, bool allowAllItems, string where, List<Hints.Blocked> blocked = null)
    {
        foreach (ItemData allItem in inventory.GetAllItems())
        {
            Gate.CollectBlockers(player, allItem, allowAllItems, blocked ?? Hints.LastBlocked, where);
        }
    }

    private static Vagon AttachedCart(Player player)
    {
        if (!Settings.GateCompanionCargo.Value)
        {
            return null;
        }
        Vagon val = Carts.CartPulledBy(player);
        if (val == null || val.m_container == null)
        {
            return null;
        }
        return val;
    }
}