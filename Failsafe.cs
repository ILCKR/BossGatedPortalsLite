using System;
using System.Collections.Generic;
using Jotunn;

namespace BossGatedPortalsLite;

internal static class Failsafe
{
    private static readonly HashSet<string> reported = new HashSet<string>();

    public static void Report(string where, Exception e)
    {
        if (reported.Add(where))
        {
            Logger.LogError($"{where} failed, using vanilla behaviour there instead (game update?): {e}");
        }
    }

    public static bool TeleportAllSet()
    {
        return ZoneSystem.instance.GetGlobalKey("teleportall");
    }
}