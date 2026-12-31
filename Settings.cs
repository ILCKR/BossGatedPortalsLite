using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Jotunn;
using Logger = Jotunn.Logger;
using UnityEngine;

namespace BossGatedPortalsLite;

internal static class Settings
{
    private class TierEntries
    {
        public string Name;
        public ConfigEntry<string> GlobalKey;
        public ConfigEntry<string> BossItem;
        public ConfigEntry<string> Items;
        public ConfigEntry<string> Hint;
        public ConfigEntry<string> UnlockMessage;
        public ConfigEntry<bool> AllowEverything;
    }

    public static ConfigEntry<bool> Enabled;
    public static ConfigEntry<UnlockRule> UnlockWhen;
    public static ConfigEntry<bool> CumulativeTiers;
    public static ConfigEntry<string> NeverTeleport;
    public static ConfigEntry<bool> HildirChestsByTier;
    public static ConfigEntry<bool> LockListedItemsAlways;
    public static ConfigEntry<bool> FinalTierIncludesCheatTier;
    public static ConfigEntry<bool> RespectVanillaAllowAll;
    public static ConfigEntry<string> HintFormat;
    public static ConfigEntry<bool> AnnounceTierUnlock;
    public static ConfigEntry<bool> AccurateTooltips;
    public static ConfigEntry<bool> GateCompanionCargo;
    public static ConfigEntry<bool> WarnOnConflictingMods;
    public static ConfigEntry<bool> AdminBypass;
    public static ConfigEntry<bool> StatusCommand;
    public static ConfigEntry<bool> LogItemChecks;
    public static ConfigEntry<HintPosition> HintPosition;
    public static ConfigEntry<float> HintCooldownSeconds;

    public static List<Tier> Tiers = new List<Tier>();
    public static HashSet<string> NeverTeleportItems = new HashSet<string>();
    public static Dictionary<string, Tier> TierOfItem = new Dictionary<string, Tier>();
    public static Dictionary<string, Tier> TierByKey = new Dictionary<string, Tier>();

    private static readonly List<TierEntries> tierEntries = new List<TierEntries>();
    private static readonly HashSet<ConfigEntryBase> adminEntries = new HashSet<ConfigEntryBase>();

    private static readonly string[][] TierDefaults = new string[8][]
    {
        new[] { "Meadows", "defeated_eikthyr", "HardAntler", "", "", "" },
        new[] { "Black Forest", "defeated_gdking", "CryptKey", "CopperOre, Copper, CopperScrap, TinOre, Tin, Bronze, BronzeScrap", "Something old still stirs beneath the Black Forest canopy.", "The portals hum. Metals of the forest may now pass." },
        new[] { "Swamp", "defeated_bonemass", "Wishbone", "IronOre, IronScrap, Iron, Ironpit", "The Swamp's guardian has not yet been put to rest.", "The portals hum. Iron from the Swamp may now pass." },
        new[] { "Mountains", "defeated_dragon", "DragonTear", "SilverOre, Silver, DragonEgg", "The Mountain peaks answer to a ruler you have not faced.", "The portals hum. Treasures of the Mountains may now pass." },
        new[] { "Plains", "defeated_goblinking", "YagluthDrop", "BlackMetalScrap, BlackMetal", "The Plains still bow to their fallen king.", "The portals hum. Black metal may now pass." },
        new[] { "Mistlands", "defeated_queen", "QueenDrop", "MechanicalSpring, DvergrNeedle", "Something waits deep within the Mistlands.", "The portals hum. Relics of the Mistlands may now pass." },
        new[] { "Ashlands", "defeated_fader", "FaderDrop", "FlametalOreNew, FlametalNew, FlametalOre, Flametal, CharredCogwheel", "The Ashlands' guardian still smolders.", "The portals hum. Flametal may now pass." },
        new[] { "Deep North", "defeated_frozenking_p3", "FrozenKingDrop", "GoldOre, Gold", "The portal will not carry this until the far North is conquered.", "The portals roar. Nothing is barred from passage now." }
    };

    private static readonly Dictionary<string, int> HildirChestTiers = new Dictionary<string, int>
    {
        { "chest_hildir1", 1 },
        { "chest_hildir2", 3 },
        { "chest_hildir3", 4 }
    };

    private static ConfigFile config;
    private static int order;

    public static bool NeedsBossKill => UnlockWhen.Value != UnlockRule.DropHeld;
    public static bool NeedsBossDrop => UnlockWhen.Value != UnlockRule.BossKilled;

    public static void Bind(ConfigFile cfg)
    {
        config = cfg;
        bool saveOnConfigSet = cfg.SaveOnConfigSet;
        cfg.SaveOnConfigSet = false;
        try
        {
            BindEntries();
        }
        finally
        {
            cfg.Save();
            cfg.SaveOnConfigSet = saveOnConfigSet;
        }
        Parse();
    }

    // Parse() only reads admin (synced) settings, so client-only edits (hints) don't need it.
    public static void OnSettingChanged(SettingChangedEventArgs e)
    {
        if (adminEntries.Contains(e.ChangedSetting))
        {
            Parse();
        }
    }

    private static void BindEntries()
    {
        Enabled = Admin("1 - General", "Enabled", value: true, "Master switch for the mod.");
        UnlockWhen = Admin("1 - General", "UnlockWhen", UnlockRule.BossKilled, "What unlocks a tier. BossKilled = the boss has been killed on this world (for everyone). BossKilledAndDropHeld = also, each player must have picked up the boss's drop at least once. DropHeld = only the player's own boss drop counts.");
        CumulativeTiers = Admin("1 - General", "CumulativeTiers", value: false, "If true, unlocking a later tier also unlocks every earlier tier for that player. false = each tier must be earned on its own.");
        NeverTeleport = Admin("2 - Item Rules", "NeverTeleport", "", "Items that can NEVER be teleported, even after the final tier. Prefab names, comma-separated. Example: DragonEgg");
        HildirChestsByTier = Admin("2 - Item Rules", "HildirChestsByTier", value: false, "If true, Hildir's chests unlock with the tier of the biome they're found in (Brass = Black Forest, Silver = Mountains, Bronze = Plains). false = they never teleport, as in vanilla.");
        LockListedItemsAlways = Admin("2 - Item Rules", "LockListedItemsAlways", value: false, "If true, every item listed in a tier stays locked until that tier, even items the game (or another mod) would let through portals anyway. Use it to lock extra items by progression, e.g. Coal in the Black Forest tier. false = tiers only unlock items the game blocks; listing an item the game already allows does nothing.");
        FinalTierIncludesCheatTier = Admin("2 - Item Rules", "FinalTierIncludesCheatTier", value: false, "Vanilla blocks tool-tier 1000+ items at every portal. The only such item is FrozenKingDrop. If true, the final tier also unlocks those.");
        RespectVanillaAllowAll = Admin("2 - Item Rules", "RespectVanillaAllowAll", value: true, "Stone Portals: in vanilla the Stone Portal is the one portal that lets every item through, ores and metals included. true = keep it that way: the tiers never block items at a Stone Portal (or anywhere, while the 'Portals' world modifier allows all items). false = Stone Portals follow the tiers like wood portals.");
        HintFormat = Admin("3 - Messages", "HintFormat", "An item{where} blocks the portal. {hint}", "Shown when a locked item stops you at a portal. {hint} = the earliest locked tier's Hint. {where} = where that item is, if not in your inventory (\" in your cart\", \" in your backpack\"). Optional {item} names the item. Never names a boss. Empty = the game's usual message instead.");
        AnnounceTierUnlock = Admin("3 - Messages", "AnnounceTierUnlock", value: true, "When a boss's world key is first set, announce to everyone that portals accept more goods. Uses the tier's UnlockMessage; never names a boss.");
        AccurateTooltips = Admin("3 - Messages", "AccurateTooltips", value: true, "Item tooltips and inventory icons show whether the item can be teleported RIGHT NOW for this player, using the same check the portal uses.");
        GateCompanionCargo = Admin("6 - Compatibility", "GateCompanionCargo", value: true, "When another mod takes a cart through a portal with you, gate the cart's cargo like your own inventory. Covers a cart you're pulling, and carts from TeleportEverything or from Waypoints with 'Teleport Cart' on.");
        WarnOnConflictingMods = Admin("6 - Compatibility", "WarnOnConflictingMods", value: true, "Log a warning at startup if another mod that changes item teleport rules is installed (or set to let every item through), and once per item if a tier-listed item is teleportable anyway.");
        AdminBypass = Admin("7 - Admin", "AdminBypass", value: false, "Server admins ignore the gate (useful for building/testing).");
        StatusCommand = Admin("7 - Admin", "StatusCommand", value: true, "Admin console command 'itemgate status': lists each tier as locked/unlocked for the world and for the calling player. Admin-only; shows boss names.");
        LogItemChecks = Admin("7 - Admin", "LogItemChecks", value: true, "At startup, check the item lists and log problems: names that aren't items in this version of Valheim, items listed in two tiers, and teleport-blocked items no tier lists (those wait for the final tier).");
        HintPosition = Client("8 - Client", "HintPosition", BossGatedPortalsLite.HintPosition.Centered, "Where hints appear: Centered or TopLeft.");
        HintCooldownSeconds = Client("8 - Client", "HintCooldownSeconds", 5f, "Minimum seconds between repeat hints while standing in a portal.", new AcceptableValueRange<float>(0f, 60f));
        for (int i = 0; i < TierDefaults.Length; i++)
        {
            string[] defaults = TierDefaults[i];
            string name = defaults[0];
            string section = $"T{i} - {name}";
            bool isFinalTier = i == TierDefaults.Length - 1;
            order = 0;
            tierEntries.Add(new TierEntries
            {
                Name = name,
                GlobalKey = Admin(section, "GlobalKey", defaults[1], "World kill flag for this tier's boss."),
                BossItem = Admin(section, "BossItem", defaults[2], "Boss drop (prefab name) the player must have held."),
                AllowEverything = (isFinalTier ? Admin(section, "AllowEverything", value: true, "Final tier: unlocks every teleport-blocked item, including unlisted ones (except NeverTeleport, and cheat-tier unless FinalTierIncludesCheatTier).") : null),
                Items = Admin(section, "Items", defaults[3], "Item prefab names this tier unlocks, comma-separated."),
                Hint = Admin(section, "Hint", defaults[4], isFinalTier ? "Hint while locked. Also used for any unlisted blocked item. Never name a boss." : "Hint while locked. Never name a boss."),
                UnlockMessage = Admin(section, "UnlockMessage", defaults[5], "Server-wide message when this tier's world key is first set. Never name a boss.")
            });
        }
    }

    public static void Parse()
    {
        List<Tier> parsed = new List<Tier>();
        for (int i = 0; i < tierEntries.Count; i++)
        {
            TierEntries entry = tierEntries[i];
            parsed.Add(new Tier
            {
                Index = i,
                Name = entry.Name,
                GlobalKey = entry.GlobalKey.Value.Trim().ToLowerInvariant(),
                BossItem = entry.BossItem.Value.Trim(),
                Items = SplitList(entry.Items.Value),
                Hint = entry.Hint.Value.Trim(),
                UnlockMessage = entry.UnlockMessage.Value.Trim(),
                AllowEverything = (entry.AllowEverything != null && entry.AllowEverything.Value)
            });
        }
        NeverTeleportItems = SplitList(NeverTeleport.Value);
        foreach (KeyValuePair<string, int> hildirChest in HildirChestTiers)
        {
            if (HildirChestsByTier.Value)
            {
                parsed[hildirChest.Value].Items.Add(hildirChest.Key);
            }
            else
            {
                NeverTeleportItems.Add(hildirChest.Key);
            }
        }
        Dictionary<string, Tier> itemToTier = new Dictionary<string, Tier>();
        Dictionary<string, Tier> keyToTier = new Dictionary<string, Tier>();
        foreach (Tier tier in parsed)
        {
            foreach (string item in tier.Items)
            {
                if (!itemToTier.ContainsKey(item))
                {
                    itemToTier[item] = tier;
                }
            }
            if (!string.IsNullOrEmpty(tier.GlobalKey) && !keyToTier.ContainsKey(tier.GlobalKey))
            {
                keyToTier[tier.GlobalKey] = tier;
            }
        }
        TierOfItem = itemToTier;
        TierByKey = keyToTier;
        Tiers = parsed;
        if (ObjectDB.instance == null)
        {
            return;
        }
        foreach (Tier tier in parsed)
        {
            tier.BossItemToken = GetItemToken(tier.BossItem);
        }
    }

    public static void LogSummary()
    {
        List<string> lines = new List<string>
        {
            $"Settings: Enabled={Enabled.Value}, UnlockWhen={UnlockWhen.Value}, Cumulative={CumulativeTiers.Value}, "
                + $"LockListedItemsAlways={LockListedItemsAlways.Value}, AdminBypass={AdminBypass.Value}",
            "NeverTeleport: " + Describe(NeverTeleportItems),
            "Tiers:"
        };
        foreach (Tier tier in Tiers)
        {
            string token = (tier.BossItemToken != null) ? (" (" + tier.BossItemToken + ")") : "";
            string items = (tier.AllowEverything ? ("EVERYTHING" + ((tier.Items.Count > 0) ? (" + " + Describe(tier.Items)) : "")) : Describe(tier.Items));
            lines.Add($"  T{tier.Index} {tier.Name,-12} key={tier.GlobalKey}  bossItem={tier.BossItem}{token}  items={items}");
        }
        Logger.LogInfo(string.Join("\n", lines));
    }

    public static void Validate()
    {
        if (ObjectDB.instance == null)
        {
            return;
        }
        foreach (Tier tier in Tiers)
        {
            tier.BossItemToken = GetItemToken(tier.BossItem);
        }
        if (!LogItemChecks.Value)
        {
            return;
        }
        int problems = 0;
        foreach (string item in NeverTeleportItems)
        {
            Check(item, "NeverTeleport");
        }
        Dictionary<string, int> seenInTier = new Dictionary<string, int>();
        foreach (Tier tier in Tiers)
        {
            string where = $"[T{tier.Index} - {tier.Name}]";
            if (string.IsNullOrEmpty(tier.GlobalKey) && NeedsBossKill)
            {
                problems++;
                Logger.LogWarning("LogItemChecks: " + where + " has no GlobalKey, so it never unlocks.");
            }
            if (string.IsNullOrEmpty(tier.BossItem))
            {
                if (NeedsBossDrop)
                {
                    problems++;
                    Logger.LogWarning("LogItemChecks: " + where + " has no BossItem, so it never unlocks.");
                }
            }
            else
            {
                Check(tier.BossItem, where + " BossItem");
            }
            foreach (string item in tier.Items)
            {
                Check(item, where + " Items");
                if (seenInTier.TryGetValue(item, out int firstTier))
                {
                    problems++;
                    Logger.LogWarning($"LogItemChecks: '{item}' is listed in both T{firstTier} and T{tier.Index}.");
                }
                else
                {
                    seenInTier[item] = tier.Index;
                }
            }
        }
        if (problems == 0)
        {
            Logger.LogInfo("LogItemChecks: all item and boss-drop IDs exist.");
        }
        string duplicateKeys = FindDuplicateKeys();
        if (duplicateKeys != null)
        {
            Logger.LogWarning("LogItemChecks: several tiers share a GlobalKey (" + duplicateKeys + "); only the first one gets the unlock announcement.");
        }
        Hints.LogUntieredItems();

        void Check(string id, string where)
        {
            if (ObjectDB.instance.GetItemPrefab(id) == null)
            {
                problems++;
                Logger.LogWarning("LogItemChecks: '" + id + "' in " + where + " is not an item in this version of Valheim.");
            }
        }
    }

    private static string FindDuplicateKeys()
    {
        HashSet<string> seen = new HashSet<string>();
        HashSet<string> duplicates = new HashSet<string>();
        foreach (Tier tier in Tiers)
        {
            if (!string.IsNullOrEmpty(tier.GlobalKey) && !seen.Add(tier.GlobalKey))
            {
                duplicates.Add(tier.GlobalKey);
            }
        }
        return duplicates.Count == 0 ? null : string.Join(", ", duplicates);
    }

    private static string GetItemToken(string prefab)
    {
        if (string.IsNullOrEmpty(prefab))
        {
            return null;
        }
        GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(prefab);
        if (itemPrefab == null)
        {
            return null;
        }
        ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
        if (component == null)
        {
            return null;
        }
        return component.m_itemData.m_shared.m_name;
    }

    private static HashSet<string> SplitList(string value)
    {
        return new HashSet<string>(from s in value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                   select s.Trim() into s
                                   where s.Length > 0
                                   select s);
    }

    private static string Describe(HashSet<string> set)
    {
        if (set.Count != 0)
        {
            return string.Join(", ", set.OrderBy(s => s, StringComparer.Ordinal));
        }
        return "(none)";
    }

    private static ConfigEntry<T> Admin<T>(string section, string key, T value, string description, AcceptableValueBase range = null)
    {
        return Bind(section, key, value, description, range, adminOnly: true);
    }

    private static ConfigEntry<T> Client<T>(string section, string key, T value, string description, AcceptableValueBase range = null)
    {
        return Bind(section, key, value, description, range, adminOnly: false);
    }

    private static ConfigEntry<T> Bind<T>(string section, string key, T value, string description, AcceptableValueBase range, bool adminOnly)
    {
        ConfigurationManagerAttributes attributes = new ConfigurationManagerAttributes
        {
            IsAdminOnly = adminOnly,
            Order = (order -= 1)
        };
        if (!adminOnly)
        {
            description += " (Not synced.)";
        }
        ConfigEntry<T> entry = config.Bind(section, key, value, new ConfigDescription(description, range, new object[] { attributes }));
        if (adminOnly)
        {
            adminEntries.Add(entry);
        }
        return entry;
    }
}
