using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace BossGatedPortalsLite;

internal static class Carts
{
    private static readonly FieldInfo VagonInstances = AccessTools.Field(typeof(Vagon), "m_instances");

    public static Vagon CartPulledBy(Character puller)
    {
        if (puller == null || !(VagonInstances?.GetValue(null) is List<Vagon> list))
        {
            return null;
        }
        foreach (Vagon cart in list)
        {
            if (cart == null)
            {
                continue;
            }
            try
            {
                if (cart.IsAttached(puller))
                {
                    return cart;
                }
            }
            catch (System.NullReferenceException)
            {
                // Cart not fully spawned yet.
            }
        }
        return null;
    }
}