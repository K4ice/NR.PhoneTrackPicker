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
    internal static ConfigEntry<UnityEngine.KeyCode> MessagesKey;

    public override void Load()
    {
        Logger = Log;

        MessagesKey = Config.Bind("Controls", "MessagesKey", UnityEngine.KeyCode.Alpha0,
            "Клавиша, открывающая сообщения на телефоне (Alpha0 = цифра 0, работает и 0 на цифровом блоке).");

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
