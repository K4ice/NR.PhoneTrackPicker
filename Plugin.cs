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
    public const string Version = "2.0.0";

    internal static ManualLogSource Logger;

    internal static ConfigEntry<bool> Verbose;

    public override void Load()
    {
        Logger = Log;

        Verbose = Config.Bind("Debug", "Verbose", false,
            "Подробный лог для отладки.");

        PhoneHooks.Install(new Harmony(Guid));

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
