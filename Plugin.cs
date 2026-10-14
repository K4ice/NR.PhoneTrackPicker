using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;

namespace NR.PhoneTrackPicker;

[BepInPlugin(Guid, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "nr.phonetrackpicker";
    public const string Name = "Phone Track Picker";
    public const string Version = "0.3.1";

    internal static ManualLogSource Logger;

    internal static ConfigEntry<float> HoldSeconds;
    internal static ConfigEntry<float> PreviewSeconds;
    internal static ConfigEntry<bool> Verbose;

    public override void Load()
    {
        Logger = Log;

        HoldSeconds = Config.Bind("Controls", "HoldSeconds", 0.35f,
            "Сколько держать кнопку телефона (↑), чтобы открыть/закрыть его.");
        PreviewSeconds = Config.Bind("Controls", "PreviewSeconds", 4f,
            "Сколько секунд показывать выбранный трек, если ничего не нажимать.");
        Verbose = Config.Bind("Debug", "Verbose", true,
            "Подробный лог (пока мод в разработке — включено).");

        Harmony.CreateAndPatchAll(typeof(PhoneInput), Guid);

        ClassInjector.RegisterTypeInIl2Cpp<TrackPicker>();
        AddComponent<TrackPicker>();

        Logger.LogInfo($"{Name} {Version} loaded.");
    }

    internal static void Debug(string message)
    {
        if (Verbose.Value)
            Logger.LogInfo(message);
    }
}
