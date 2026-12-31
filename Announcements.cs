using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Jotunn;

namespace BossGatedPortalsLite;

[HarmonyPatch(typeof(ZoneSystem), "RPC_SetGlobalKey")]
internal static class Announcements
{
    private static void Prefix(ZoneSystem __instance, string name, out bool __state)
    {
        try
        {
            __state = WasSet(__instance, name);
        }
        catch (Exception e)
        {
            Failsafe.Report("Tier unlock announcement", e);
            __state = true;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool WasSet(ZoneSystem zoneSystem, string name)
    {
        return zoneSystem.GetGlobalKey(name);
    }

    private static void Postfix(ZoneSystem __instance, string name, bool __state)
    {
        try
        {
            Announce(__instance, name, __state);
        }
        catch (Exception e)
        {
            Failsafe.Report("Tier unlock announcement", e);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Announce(ZoneSystem zoneSystem, string name, bool wasSet)
    {
        if (wasSet || !Settings.Enabled.Value || !Settings.AnnounceTierUnlock.Value || !zoneSystem.GetGlobalKey(name))
        {
            return;
        }
        string key = name.Trim().ToLowerInvariant();
        if (!Settings.TierByKey.TryGetValue(key, out Tier tier) || string.IsNullOrEmpty(tier.UnlockMessage))
        {
            return;
        }
        Logger.LogInfo($"AnnounceTierUnlock: '{key}' set; announcing T{tier.Index} {tier.Name}.");
        ZRoutedRpc.instance.InvokeRoutedRPC(0L, "ShowMessage",
            new object[] { (int)MessageHud.MessageType.Center, tier.UnlockMessage });
    }
}
