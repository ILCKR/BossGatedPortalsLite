using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Jotunn;
using Logger = Jotunn.Logger;
using UnityEngine;
using ItemData = ItemDrop.ItemData;
using SharedData = ItemDrop.ItemData.SharedData;

namespace BossGatedPortalsLite;

internal static class Tooltips
{
    [HarmonyPatch(typeof(ItemData), "GetTooltip", new[]
    {
        typeof(ItemData),
        typeof(int),
        typeof(bool),
        typeof(float),
        typeof(int),
        typeof(bool)
    })]
    private static class GetTooltipPatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            FieldInfo fieldInfo = AccessTools.Field(typeof(ItemData), "m_shared");
            FieldInfo fieldInfo2 = AccessTools.Field(typeof(SharedData), "m_teleportable");
            MethodInfo methodInfo = AccessTools.Method(typeof(ZoneSystem), "GetGlobalKey", new[] { typeof(GlobalKeys) }, null);
            CodeMatcher val = new CodeMatcher(instructions).MatchStartForward(new CodeMatch[]
            {
                new CodeMatch(OpCodes.Ldarg_0),
                new CodeMatch(OpCodes.Ldfld, fieldInfo),
                new CodeMatch(OpCodes.Ldfld, fieldInfo2),
                new CodeMatch(i => i.opcode == OpCodes.Brtrue || i.opcode == OpCodes.Brtrue_S),
                new CodeMatch(OpCodes.Call),
                new CodeMatch(i => i.opcode == OpCodes.Ldc_I4 || i.opcode == OpCodes.Ldc_I4_S),
                new CodeMatch(OpCodes.Callvirt, methodInfo),
                new CodeMatch(i => i.opcode == OpCodes.Brtrue || i.opcode == OpCodes.Brtrue_S),
                new CodeMatch(OpCodes.Ldsfld),
                new CodeMatch(OpCodes.Ldstr, "\n<color=orange>$item_noteleport</color>")
            });
            if (val.IsInvalid)
            {
                Logger.LogWarning("AccurateTooltips: couldn't find the teleport line in the item tooltip (game update?). Tooltips will show vanilla text.");
                return instructions;
            }
            object operand = val.InstructionAt(3).operand;
            val.Advance(1).RemoveInstructions(7).Insert(new CodeInstruction[]
            {
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Tooltips), nameof(ShowNoTeleport))),
                new CodeInstruction(OpCodes.Brfalse, operand)
            });
            return val.InstructionEnumeration();
        }
    }

    [HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
    private static class InventoryGridIconPatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            FieldInfo fieldInfo = AccessTools.Field(typeof(InventoryElement), "m_noteleport");
            FieldInfo fieldInfo2 = AccessTools.Field(typeof(ItemData), "m_shared");
            FieldInfo fieldInfo3 = AccessTools.Field(typeof(SharedData), "m_teleportable");
            MethodInfo methodInfo = AccessTools.Method(typeof(ZoneSystem), "GetGlobalKey", new[] { typeof(GlobalKeys) }, null);
            CodeMatcher val = new CodeMatcher(instructions).MatchStartForward(new CodeMatch[]
            {
                new CodeMatch(OpCodes.Ldfld, fieldInfo),
                new CodeMatch(i => CodeInstructionExtensions.IsLdloc(i, null)),
                new CodeMatch(OpCodes.Ldfld, fieldInfo2),
                new CodeMatch(OpCodes.Ldfld, fieldInfo3),
                new CodeMatch(i => i.opcode == OpCodes.Brtrue || i.opcode == OpCodes.Brtrue_S),
                new CodeMatch(OpCodes.Call),
                new CodeMatch(i => i.opcode == OpCodes.Ldc_I4 || i.opcode == OpCodes.Ldc_I4_S),
                new CodeMatch(OpCodes.Callvirt, methodInfo),
                new CodeMatch(OpCodes.Ldc_I4_0),
                new CodeMatch(OpCodes.Ceq),
                new CodeMatch(i => i.opcode == OpCodes.Br || i.opcode == OpCodes.Br_S),
                new CodeMatch(OpCodes.Ldc_I4_0),
                new CodeMatch(OpCodes.Callvirt)
            });
            if (val.IsInvalid)
            {
                Logger.LogWarning("AccurateTooltips: couldn't find the no-teleport icon in the inventory grid (game update?). Slot icons will show vanilla state.");
                return instructions;
            }
            val.Advance(2).RemoveInstructions(10).Insert(new CodeInstruction[]
            {
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Tooltips), nameof(ShowNoTeleport)))
            });
            return val.InstructionEnumeration();
        }
    }

    public static bool ShowNoTeleport(ItemData item)
    {
        try
        {
            return Decide(item);
        }
        catch (Exception e)
        {
            Failsafe.Report("Teleport tooltip/icon", e);
            try
            {
                return Vanilla(item);
            }
            catch
            {
                return false;
            }
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool Decide(ItemData item)
    {
        Player localPlayer = Player.m_localPlayer;
        if (!Settings.Enabled.Value || !Settings.AccurateTooltips.Value || localPlayer == null)
        {
            return Vanilla(item);
        }
        return !Gate.CanTeleport(localPlayer, item);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool Vanilla(ItemData item)
    {
        if (!item.m_shared.m_teleportable)
        {
            return !Failsafe.TeleportAllSet();
        }
        return false;
    }
}