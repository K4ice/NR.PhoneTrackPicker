using System.Collections.Generic;
using HarmonyLib;
using PlanetJem.Input;
using PlanetJem.Phone;
using UnityEngine;
using UnityEngine.UI;

namespace NR.PhoneTrackPicker;

/// <summary>
/// Хуки на телефон 3.2.7 (PlanetJem.Phone.PhoneController).
///
/// Мелкие методы телефона (SampleInput, RefreshPlayer...) в сборке игры встроены компилятором
/// в вызывающий код, и хуки на них не срабатывают. Поэтому цепляемся за PhoneController.Update —
/// его вызывает сам движок:
///  - перед Update: ↑/↓ листают список, Enter включает выбранный трек — эти нажатия
///    «съедаем» через GameInput.Consume, чтобы телефон их не увидел;
///    Enter на уже играющем треке отдаём телефону — это его родная пауза;
///  - после Update: подсказка Pause → Play, скрываем родное меню и большое уведомление.
/// </summary>
internal static class PhoneHooks
{
    /// <summary>Жёлтый цвет телефона (цвет фокуса иконок плеера). Уточняется на лету.</summary>
    public static Color Accent = new(0.698f, 0.593f, 0.253f, 1f);
    private static bool accentKnown_;

    private static readonly InputActionId[] ListActions = { InputActionId.NavUp, InputActionId.NavDown };

    private static bool loggedNavActions_;

    public static void Install(Harmony harmony)
    {
        TryPatch(harmony, typeof(PhoneController), nameof(PhoneController.Update),
            prefix: nameof(BeforePhoneUpdate), postfix: nameof(AfterPhoneUpdate));
    }

    private static void TryPatch(Harmony harmony, System.Type type, string method, string prefix = null, string postfix = null)
    {
        try
        {
            var original = AccessTools.Method(type, method) ?? throw new System.MissingMethodException(type.Name, method);
            harmony.Patch(original,
                prefix != null ? new HarmonyMethod(typeof(PhoneHooks), prefix) : null,
                postfix != null ? new HarmonyMethod(typeof(PhoneHooks), postfix) : null);
            Plugin.Debug($"Hook installed: {type.Name}.{method}");
        }
        catch (System.Exception e)
        {
            Plugin.Logger.LogWarning($"Hook {type.Name}.{method} not installed: {e.Message}");
        }
    }

    private static void BeforePhoneUpdate(PhoneController __instance)
    {
        LogNavActionsOnce();

        var picker = TrackPicker.Instance;
        if (picker == null)
            return;

        if (!picker.CanUseList())
        {
            picker.SetActive(false, __instance);
            return;
        }
        picker.SetActive(true, __instance);

        // Фокус телефона держим на плеере: тогда Enter на играющем треке — родная пауза.
        if (__instance.focus_ != 0)
            __instance.SetFocus(0);

        if (GameInput.Pressed(InputActionId.NavUp)) picker.Move(-1);
        if (GameInput.Pressed(InputActionId.NavDown)) picker.Move(+1);
        foreach (var action in ListActions)
            GameInput.Consume(action);

        if (GameInput.Pressed(InputActionId.NavConfirm) && !picker.SelectedIsCurrent())
        {
            picker.PlaySelected();
            GameInput.Consume(InputActionId.NavConfirm);
        }

        if (MessagesKeyPressed() && picker.MessageCount(__instance) > 0)
        {
            Plugin.Debug("Open inbox");
            __instance.OpenInbox();
        }
    }

    private static void AfterPhoneUpdate(PhoneController __instance)
    {
        var picker = TrackPicker.Instance;
        if (picker is not { ListActive: true })
            return;

        RememberAccent(__instance);

        // Родное меню под плеером и большое уведомление о сообщениях скрываем —
        // вместо них наш список и уведомление в левом верхнем углу.
        var menu = __instance.menuContent_;
        if (menu != null && menu.gameObject.activeSelf)
            menu.gameObject.SetActive(false);
        var alert = __instance.alert_;
        if (alert != null && alert.activeSelf)
            alert.SetActive(false);

        // Правая подсказка: «Pause» → «Play», если выбран не тот трек, что играет.
        if (!picker.SelectedIsCurrent())
        {
            var softKey = __instance.softKeyRight_;
            var text = softKey?.Text;
            if (text != null && text.Contains("Pause"))
                softKey.SetText(text.Replace("Pause", "Play"));
        }
    }

    /// <summary>Когда список выключается — возвращаем родное меню.</summary>
    public static void RestoreNativeMenu(PhoneController phone)
    {
        var menu = phone?.menuContent_;
        if (menu != null && !menu.gameObject.activeSelf)
            menu.gameObject.SetActive(true);
    }

    private static bool MessagesKeyPressed()
    {
        var key = Plugin.MessagesKey.Value;
        if (key == KeyCode.None)
            return false;
        try
        {
            var kb = Rewired.ReInput.controllers?.Keyboard;
            if (kb == null)
                return false;
            if (kb.GetKeyDown(key))
                return true;
            // Цифра 0 — и на верхнем ряду, и на цифровом блоке.
            return key == KeyCode.Alpha0 && kb.GetKeyDown(KeyCode.Keypad0);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Цвет фокуса берём с иконки плеера: фокус телефона всегда на плеере.</summary>
    private static void RememberAccent(PhoneController phone)
    {
        if (accentKnown_)
            return;
        var music = phone.nowPlayingText_?.transform.parent?.parent;
        var rewind = music?.Find("REWIND")?.GetComponent<Image>();
        if (rewind == null)
            return;
        var c = rewind.color;
        if (c.r > c.b + 0.15f) // жёлтый, а не серый «без фокуса»
        {
            Accent = c;
            accentKnown_ = true;
            Plugin.Debug($"Accent color: {Accent}");
        }
    }

    private static void LogNavActionsOnce()
    {
        if (loggedNavActions_ || !Plugin.Verbose.Value)
            return;
        loggedNavActions_ = true;
        var actions = PhoneController.navActions_;
        if (actions == null)
            return;
        var names = new List<string>();
        foreach (var a in actions)
            names.Add(a.ToString());
        Plugin.Debug($"Phone nav actions: {string.Join(", ", names)}");
    }
}
