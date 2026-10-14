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
    public const string Version = "1.0.0";

    internal static ManualLogSource Logger;

    internal static ConfigEntry<float> HoldSeconds;
    internal static ConfigEntry<bool> Verbose;

    public override void Load()
    {
        Logger = Log;

        HoldSeconds = Config.Bind("Controls", "HoldSeconds", 0.35f,
            "Сколько держать кнопку телефона (↑), чтобы открыть/закрыть его.");
        Verbose = Config.Bind("Debug", "Verbose", false,
            "Подробный лог для отладки.");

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
