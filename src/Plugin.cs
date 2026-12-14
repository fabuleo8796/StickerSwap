using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StickerStudio;

/// StickerSwap for Flipping is Hard: press K, pick Sticker 1, 2 or 3, open a picture, adjust it,
/// and it shows on the back of your phone in place of that sticker. The game's saves are never touched; with FIH Sync
/// installed, other modded players see your stickers too. Everything the mod keeps lives in
/// BepInEx/config/FabuleosStickerStudio/.
[BepInPlugin(Guid, "StickerSwap", "1.2.0")]
[BepInDependency("com.fabuleo8796.fihsync", BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
    public const string Guid = "com.fabuleo8796.stickerstudio";
    internal static ManualLogSource Logger;
    internal static ConfigEntry<Key> Hotkey;
    internal static ConfigEntry<int> Resolution;
    internal static ConfigEntry<string> FlipBackground;
    internal static ConfigEntry<bool> MacFilePicker;

    public override void Load()
    {
        Logger = Log;
        Hotkey = Config.Bind("General", "Hotkey", Key.K, "Opens and closes StickerSwap.");
        Resolution = Config.Bind("General", "StickerResolution", 512,
            new ConfigDescription("Size of your sticker textures in pixels (the game's own stickers are 256).",
                                  new AcceptableValueRange<int>(256, 1024)));
        FlipBackground = Config.Bind("Glass", "FlipBackground", "Auto",
            new ConfigDescription("Set to Yes if the blurred game behind the panel shows upside down (No forces it off).",
                                  new AcceptableValueList<string>("Auto", "Yes", "No")));
        MacFilePicker = Config.Bind("General", "MacFilePicker", true,
            "On a Mac (the game running in Wine), use the macOS file picker instead of the Windows one.");
        StickerStore.Load();
        ClassInjector.RegisterTypeInIl2Cpp<StudioDriver>();
        host = new GameObject("FabuleosStickerStudio");
        Object.DontDestroyOnLoad(host);
        host.hideFlags = HideFlags.HideAndDontSave;
        host.AddComponent<StudioDriver>();
        harmony = new Harmony(Guid);
        harmony.PatchAll(typeof(StickerPatches));
        SyncLink.Start();
        Log.LogInfo($"StickerSwap loaded ({StickerStore.CustomCount} custom sticker(s)), press {Hotkey.Value} in game");
    }

    static GameObject host;
    static Harmony harmony;

    /// FIH Mods Menu can switch the mod off without restarting: the game's own stickers come back, the panel goes.
    public override bool Unload()
    {
        harmony?.UnpatchSelf();
        harmony = null;
        try { StudioPanel.Shutdown(); } catch (System.Exception e) { Log.LogWarning($"switch off (panel): {e.Message}"); }
        GameInputPause.ReleaseNow();
        try { SyncLink.Stop(); } catch (System.Exception e) { Log.LogWarning($"switch off (FIH Sync): {e.Message}"); }
        try { StickerSlots.RestoreAll(); } catch (System.Exception e) { Log.LogWarning($"switch off (stickers): {e.Message}"); }
        Glass.Release();
        if (host != null) { host.SetActive(false); Object.Destroy(host); }
        host = null;
        Log.LogInfo("StickerSwap switched off: the game's stickers are back");
        return true;
    }
}
