using System;
using System.Collections;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace BossGatedPortalsLite;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.jotunn.jotunn")]
[NetworkCompatibility(CompatibilityLevel.NotEnforced, VersionStrictness.None)]
public class BossGatedPortalsLitePlugin : BaseUnityPlugin
{
    public const string PluginGuid = "LCKR.BossGatedPortalsLite";
    public const string PluginName = "Boss Gated Portals Lite";
    public const string PluginVersion = "1.0.1";

    // Full version by BarryWhite. When it is loaded, Lite stands down entirely
    // (no patches, no command, no hints) and tells the player in-game.
    private const string OriginalGuid = "BarryWhite.BossGatedPortals";

    private bool originalLoaded;

    private readonly Harmony harmony = new Harmony(PluginGuid + ".harmony");

    private void Awake()
    {
        Settings.Bind(Config);
        Settings.LogSummary();
        originalLoaded = Chainloader.PluginInfos.TryGetValue(OriginalGuid, out var original) && original.Instance != null;
        if (originalLoaded)
        {
            Logger.LogWarning(OriginalGuid + " is loaded - Lite stands down: no patches, no command, no hints. " +
                "The full version handles item gating.");
            StartCoroutine(NotifyOriginalLoaded());
            return;
        }
        Config.SettingChanged += (s, e) => Settings.OnSettingChanged(e);
        SynchronizationManager.OnConfigurationSynchronized += (s, e) => ReportSettings();
        SynchronizationManager.OnConfigurationWindowClosed += ReportSettings;
        ItemManager.OnItemsRegistered += Settings.Validate;
        PatchEachHook();
        CommandManager.Instance.AddConsoleCommand(new StatusCommand());
        Logger.LogInfo($"{PluginName} {PluginVersion} loaded.");
    }

    private void Start()
    {
        if (!originalLoaded)
        {
            Compatibility.LogInstalledMods();
        }
    }

    private static IEnumerator NotifyOriginalLoaded()
    {
        float waited = 0f;
        while (MessageHud.instance == null && waited < 300f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
        MessageHud.instance?.ShowMessage(MessageHud.MessageType.Center,
            "<b>Boss Gated Portals Lite</b>\n"
            + "<b>BossGatedPortals</b> (full version) is also installed,\n"
            + "so Lite is disabled and the full version handles item gating.\n"
            + "Remove one of the two mods to change this.",
            showDespiteHiddenHUD: true);
    }

    private void PatchEachHook()
    {
        foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(BossGatedPortalsLitePlugin).Assembly))
        {
            try
            {
                harmony.CreateClassProcessor(type).Patch();
            }
            catch (Exception e)
            {
                Logger.LogError($"Couldn't hook the game for {type.Name} (game update?). " +
                    $"That feature stays vanilla; the rest of the mod still works. {e}");
            }
        }
    }

    private static void ReportSettings()
    {
        Settings.Parse();
        Settings.LogSummary();
        Settings.Validate();
    }
}