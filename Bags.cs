using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using Jotunn;
using Logger = Jotunn.Logger;
using UnityEngine;

using ItemData = ItemDrop.ItemData;
using SharedData = ItemDrop.ItemData.SharedData;

namespace BossGatedPortalsLite;

internal static class Bags
{
    public const string BackpacksGUID = "org.bepinex.plugins.backpacks";
    public const string RustyBagsGUID = "RustyMods.RustyBags";
    public const string AdventureBackpacksGUID = "vapok.mods.adventurebackpacks";

    private static bool backpacksResolved;
    private static Func<ItemData, Inventory> backpackInventory;

    private static bool adventureResolved;
    private static Func<ItemData, Inventory> adventureInventory;
    private static Func<ItemData, bool> isAdventureBackpack;
    private static readonly ConditionalWeakTable<SharedData, object> adventureTypes = new ConditionalWeakTable<SharedData, object>();
    private static readonly object IsBag = new object();
    private static readonly object NotBag = new object();

    private static bool rustyResolved;
    private static Type rustyBag;
    private static FieldInfo rustyInventory;

    public static Inventory Contents(ItemData item)
    {
        return RustyBagContents(item) ?? BackpackContents(item) ?? AdventureContents(item);
    }

    public static bool IsBagIn(Inventory carrier, Inventory inventory)
    {
        foreach (ItemData allItem in carrier.GetAllItems())
        {
            if (Contents(allItem) == inventory)
            {
                return true;
            }
        }
        return false;
    }

    private static Inventory AdventureContents(ItemData item)
    {
        if (!ResolveAdventureBackpacks())
        {
            return null;
        }
        try
        {
            if (!adventureTypes.TryGetValue(item.m_shared, out object value))
            {
                adventureTypes.Add(item.m_shared, value = (isAdventureBackpack(item) ? IsBag : NotBag));
            }
            return (value == IsBag) ? adventureInventory(item) : null;
        }
        catch (Exception e)
        {
            Failsafe.Report("AdventureBackpacks bag check", e);
            adventureInventory = null;
            return null;
        }
    }

    private static Inventory BackpackContents(ItemData item)
    {
        if (!ResolveBackpacks())
        {
            return null;
        }
        try
        {
            return backpackInventory(item);
        }
        catch (Exception e)
        {
            Failsafe.Report("Backpacks bag check", e);
            backpackInventory = null;
            return null;
        }
    }

    private static Inventory RustyBagContents(ItemData item)
    {
        if (!ResolveRustyBags() || !rustyBag.IsInstanceOfType(item))
        {
            return null;
        }
        try
        {
            object value = rustyInventory.GetValue(item);
            return (value is Inventory) ? (Inventory)value : null;
        }
        catch (Exception e)
        {
            Failsafe.Report("RustyBags bag check", e);
            rustyBag = null;
            return null;
        }
    }

    private static bool ResolveBackpacks()
    {
        if (backpacksResolved)
        {
            return backpackInventory != null;
        }
        Assembly assembly = LoadedAssembly(BackpacksGUID, ref backpacksResolved);
        if (assembly == null)
        {
            return false;
        }
        Type type = assembly.GetType("Backpacks.ItemContainer");
        MethodInfo methodInfo = assembly.GetType("ItemDataManager.ItemExtensions")?.GetMethod("Data", new[] { typeof(ItemData) });
        MethodInfo methodInfo2 = methodInfo?.ReturnType.GetMethods().FirstOrDefault(m => m.Name == "Get" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1);
        FieldInfo fieldInfo = type?.GetField("Inventory");
        if (type == null || methodInfo2 == null || fieldInfo == null || !typeof(Inventory).IsAssignableFrom(fieldInfo.FieldType))
        {
            ApiChanged("Backpacks");
            return false;
        }
        backpackInventory = DataReader("Backpacks", methodInfo, methodInfo2.MakeGenericMethod(type), fieldInfo);
        Logger.LogInfo("Backpacks detected: items in its bags unlock with their tiers.");
        return true;
    }

    private static bool ResolveAdventureBackpacks()
    {
        if (adventureResolved)
        {
            return adventureInventory != null;
        }
        Assembly assembly = LoadedAssembly(AdventureBackpacksGUID, ref adventureResolved);
        if (assembly == null)
        {
            return false;
        }
        Type type = assembly.GetType("AdventureBackpacks.Components.BackpackComponent");
        MethodInfo methodInfo = assembly.GetType("AdventureBackpacks.Extensions.ItemDataExtensions")?.GetMethod("IsBackpack", new[] { typeof(ItemData) });
        MethodInfo methodInfo2 = assembly.GetType("Vapok.Common.Managers.ItemExtensions")?.GetMethod("Data", BindingFlags.Static | BindingFlags.Public, null, new[] { typeof(ItemData) }, null);
        MethodInfo methodInfo3 = methodInfo2?.ReturnType.GetMethods().FirstOrDefault(m => m.Name == "Get" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1);
        MethodInfo methodInfo4 = type?.GetMethod("GetInventory", Type.EmptyTypes);
        if (type == null || methodInfo == null || methodInfo.ReturnType != typeof(bool) || methodInfo3 == null || methodInfo4 == null || !typeof(Inventory).IsAssignableFrom(methodInfo4.ReturnType))
        {
            Logger.LogWarning("AdventureBackpacks is installed but its bag code changed. With version 2.4.5 or newer, a backpack holding unlocked items can stay blocked until this mod is updated.");
            return false;
        }
        isAdventureBackpack = (Func<ItemData, bool>)Delegate.CreateDelegate(typeof(Func<ItemData, bool>), methodInfo);
        adventureInventory = DataReader("AdventureBackpacks", methodInfo2, methodInfo3.MakeGenericMethod(type), methodInfo4);
        Logger.LogInfo("AdventureBackpacks detected: items in its bags unlock with their tiers.");
        return true;
    }

    private static Func<ItemData, Inventory> DataReader(string mod, MethodInfo data, MethodInfo get, MemberInfo inventory)
    {
        try
        {
            ParameterExpression itemParam = Expression.Parameter(typeof(ItemData), "item");
            ParameterExpression bagParam = Expression.Variable(get.ReturnType, "bag");
            Expression expression = (inventory is FieldInfo field)
                ? (Expression)Expression.Field(bagParam, field)
                : (Expression)Expression.Call(bagParam, (MethodInfo)inventory);
            return Expression.Lambda<Func<ItemData, Inventory>>(
                Expression.Block(
                    new[] { bagParam },
                    Expression.Assign(bagParam, Expression.Call(Expression.Call(data, itemParam), get, Expression.Constant(""))),
                    Expression.Condition(
                        Expression.Equal(bagParam, Expression.Constant(null, get.ReturnType)),
                        Expression.Constant(null, typeof(Inventory)),
                        Expression.Convert(expression, typeof(Inventory)))),
                itemParam).Compile();
        }
        catch (Exception ex)
        {
            Logger.LogInfo(mod + ": using the slower bag check (" + ex.Message + ").");
            object[] args = new object[] { "" };
            return delegate(ItemData item)
            {
                object obj = get.Invoke(data.Invoke(null, new object[] { item }), args);
                if (obj == null)
                {
                    return null;
                }
                object obj2 = (inventory is FieldInfo fieldInfo) ? fieldInfo.GetValue(obj) : ((MethodInfo)inventory).Invoke(obj, null);
                return (obj2 is Inventory) ? (Inventory)obj2 : null;
            };
        }
    }

    private static bool ResolveRustyBags()
    {
        if (rustyResolved)
        {
            return rustyBag != null;
        }
        Assembly assembly = LoadedAssembly(RustyBagsGUID, ref rustyResolved);
        if (assembly == null)
        {
            return false;
        }
        rustyBag = assembly.GetType("RustyBags.Bag");
        rustyInventory = rustyBag?.GetField("inventory");
        if (rustyBag == null || rustyInventory == null || !typeof(ItemData).IsAssignableFrom(rustyBag) || !typeof(Inventory).IsAssignableFrom(rustyInventory.FieldType))
        {
            rustyBag = null;
            ApiChanged("RustyBags");
            return false;
        }
        Logger.LogInfo("RustyBags detected: items in its bags unlock with their tiers.");
        return true;
    }

    private static Assembly LoadedAssembly(string guid, ref bool resolved)
    {
        if (!Chainloader.PluginInfos.TryGetValue(guid, out var value))
        {
            resolved = true;
            return null;
        }
        if (value.Instance == null)
        {
            return null;
        }
        resolved = true;
        return value.Instance.GetType().Assembly;
    }

    private static void ApiChanged(string mod)
    {
        Logger.LogWarning(mod + " is installed but its bag code changed. Items in its bags stay blocked until the final tier (" + mod + "'s own rule) until this mod is updated.");
    }
}