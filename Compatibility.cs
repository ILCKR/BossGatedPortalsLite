using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using Jotunn;
using Logger = Jotunn.Logger;

namespace BossGatedPortalsLite;

internal static class Compatibility
{
    private class SettingConflict
    {
        public readonly string GUID;
        public readonly string Fix;
        public readonly (string Section, string Key, string Value)[] When;

        public SettingConflict(string guid, string fix, params (string, string, string)[] when)
        {
            GUID = guid;
            Fix = fix;
            When = when;
        }
    }

    private static readonly Dictionary<string, string> Conflicts = new Dictionary<string, string>
    {
        { "unrestrictedportals", "it changes which items portals allow" },
        { "advancedportals", "it has its own item tiers for portals; two item gates together give unpredictable results" },
        { "progressionportals", "it has its own progression item gate; two item gates together give unpredictable results" },
        { "worldadvancementprogression", "it hooks the SAME item check and can switch a block back to allowed; never run it alongside this mod" },
        { "serversideqol.portalprogression", "it holds blocked items for you near a portal and gives them back after you travel, which skips this gate; remove it or set its Enabled = false" },
        { "adjustableportals", "its item check runs after this one and turns a block back into allowed whenever your own inventory passes its boss lists, so cart cargo, bag contents and this mod's player requirement stop being gated; don't run it alongside this mod" },
        { "serversideqol.tameassist", "with its TeleportFollowers on (the default), tames following you are moved to you after a portal trip, so items in their saddlebags skip this mod's tiers; turn TeleportFollowers off, or keep locked items out of saddlebags" },
        { "teleportationmeads", "its meads teleport you as if every item were allowed, so they carry items this mod's tiers still lock" }
    };

    private static readonly SettingConflict[] SettingConflicts = new SettingConflict[]
    {
        new SettingConflict("Azumatt.AzuMiscPatches", "set 'Disable Teleport check for items' to Off", ("3 - Inventory & Items", "Disable Teleport check for items", "On")),
        new SettingConflict("org.bepinex.plugins.valheim_plus", "set noTeleportPrevention to false in its [Items] section", ("Items", "enabled", "True"), ("Items", "noTeleportPrevention", "True")),
        new SettingConflict("zenox.teleporteverything", "set TransportRestrictedItems to false in its [Items] section", ("General", "Enabled", "True"), ("Items", "TransportRestrictedItems", "True")),
        new SettingConflict("com.kpro.TeleportEverything", "set 'Transport Ores' to false in its [--- Transport Items ---] section", ("--- Mod ---", "Enable Mod", "True"), ("--- Transport Items ---", "Transport Ores", "True")),
        new SettingConflict("org.bepinex.plugins.targetportal", "set 'Ignore item teleport restrictions' to Default or Never", ("1 - General", "Ignore item teleport restrictions", "Always")),
        new SettingConflict("com.xman0922.unifiedtargetportal", "set IgnoreItemTeleportRestrictions to Default or Never", ("Portals", "IgnoreItemTeleportRestrictions", "Always")),
        new SettingConflict("RustyMods.PortalStations", "set '1 - Teleport Anything' to Off", ("Settings", "1 - Teleport Anything", "On")),
        new SettingConflict("RustyMods.Waypoints", "set '3 - Teleport Anything' to Off", ("2 - Settings", "3 - Teleport Anything", "On")),
        new SettingConflict("shudnal.Waystones", "set 'Ignore nonteleportable items to start search' to false", ("Restrictions", "Ignore nonteleportable items to start search", "True")),
        new SettingConflict("marlthon.ReturnScroll", "set 'Allow Teleport Without Restriction' to Off", ("1 - General", "Allow Teleport Without Restriction", "On")),
        new SettingConflict("sighsorry.PortalRules", "set 'Portal Fare Mode' to Off (Pay lets players pay to carry items this mod's tiers still lock)", ("5 - Portal Travel Costs", "Portal Fare Mode", "Pay"))
    };

    private static readonly HashSet<string> warnedListed = new HashSet<string>();

    public static void LogInstalledMods()
    {
        List<PluginInfo> installed = Chainloader.PluginInfos.Values
            .Where(info => info.Metadata.GUID != BossGatedPortalsLitePlugin.PluginGuid)
            .ToList();
        if (Settings.WarnOnConflictingMods.Value)
        {
            foreach (PluginInfo plugin in installed)
            {
                if (SettingConflicts.Any(c => c.GUID == plugin.Metadata.GUID))
                {
                    continue;
                }
                string id = Normalize(plugin.Metadata.GUID) + " " + Normalize(plugin.Metadata.Name);
                foreach (KeyValuePair<string, string> conflict in Conflicts.Where(c => id.Contains(c.Key)))
                {
                    Logger.LogWarning("WarnOnConflictingMods: " + Describe(plugin) + " also changes item teleport rules: " + conflict.Value + ".");
                }
            }
            foreach (SettingConflict conflict in SettingConflicts)
            {
                CheckSetting(conflict);
            }
        }
    }

    private static void CheckSetting(SettingConflict conflict)
    {
        if (!Chainloader.PluginInfos.TryGetValue(conflict.GUID, out PluginInfo plugin) || plugin.Instance == null)
        {
            return;
        }
        bool allPresent = true;
        bool allLetEverythingThrough = true;
        foreach (var (section, key, value) in conflict.When)
        {
            ConfigEntryBase entry = FindSetting(conflict.GUID, section, key);
            if (entry == null)
            {
                allPresent = false;
                break;
            }
            allLetEverythingThrough &= IsSet(entry, value);
        }
        if (!allPresent)
        {
            Logger.LogWarning("WarnOnConflictingMods: " + Describe(plugin) + " can let every item through portals, overriding this mod. Make sure it's off (" + conflict.Fix + ").");
        }
        else if (allLetEverythingThrough)
        {
            Logger.LogWarning("WarnOnConflictingMods: " + Describe(plugin) + " is set to let every item through portals, which overrides this mod's tiers. To use the tiers, " + conflict.Fix + ".");
        }
    }

    public static void WarnListedButTeleportable(string prefab, Tier tier)
    {
        if (Settings.WarnOnConflictingMods.Value && warnedListed.Add(prefab))
        {
            Logger.LogWarning("WarnOnConflictingMods: '" + prefab + "' is listed in the " + tier.Name + " tier but is teleportable anyway (vanilla, or another mod changed it), so it passes portals before that tier unlocks. To lock it until its tier, set LockListedItemsAlways = true.");
        }
    }

    public static ConfigEntryBase FindSetting(string guid, string section, string key)
    {
        if (!Chainloader.PluginInfos.TryGetValue(guid, out PluginInfo plugin) || plugin.Instance == null)
        {
            return null;
        }
        ConfigFile config = plugin.Instance.Config;
        ConfigDefinition definition = new ConfigDefinition(section, key);
        if (!config.ContainsKey(definition))
        {
            return null;
        }
        return config[definition];
    }

    public static bool IsSet(ConfigEntryBase entry, string value)
    {
        return string.Equals(entry?.BoxedValue?.ToString(), value, StringComparison.OrdinalIgnoreCase);
    }

    private static string Normalize(string s)
    {
        return new string((from c in (s ?? "").ToLowerInvariant()
                          where c != ' ' && c != '-' && c != '_'
                          select c).ToArray());
    }

    private static string Describe(PluginInfo p)
    {
        return $"{p.Metadata.Name} {p.Metadata.Version} ({p.Metadata.GUID})";
    }
}
