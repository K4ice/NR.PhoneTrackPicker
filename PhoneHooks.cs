using System.Collections.Generic;
using HarmonyLib;
using PlanetJem.Input;
using PlanetJem.Phone;
using UnityEngine;
using UnityEngine.UI;

namespace NR.PhoneTrackPicker;

/// <summary>
/// Хуки на новый телефон (3.2.7, PlanetJem.Phone.PhoneController).
///
/// Мелкие методы телефона (SampleInput, RefreshPlayer, GetHomePrompts...) в сборке игры
/// встроены компилятором в вызывающий код, и хуки на них не срабатывают. Поэтому цепляемся
/// за PhoneController.Update — его вызывает сам движок:
///  - перед Update: читаем ↑/↓/Enter и «съедаем» их через GameInput.Consume, пока фокус в списке;
///  - после Update: гасим подсветку плеера и меняем подсказку Pause → Play.
/// </summary>
internal static class PhoneHooks
{
    /// <summary>Цвета строк меню: обычный и фокус (фокус снимаем с иконок плеера перед входом в список).</summary>
    public static Color NormalColor = new(0.5f, 0.5f, 0.5f, 1f);
    public static Color FocusColor = new(1f, 0.8f, 0.2f, 1f);

    private static readonly InputActionId[] ListActions =
        { InputActionId.NavUp, InputActionId.NavDown, InputActionId.NavConfirm };

    private static readonly List<Image> playerIcons_ = new();
    private static PhoneController iconsOwner_;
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
        LogStateOnKeys(__instance, picker);
        if (!picker.CanUseList())
        {
            picker.ExitList("phone not available");
            return;
        }

        bool up = GameInput.Pressed(InputActionId.NavUp);
        bool down = GameInput.Pressed(InputActionId.NavDown);
        bool confirm = GameInput.Pressed(InputActionId.NavConfirm);

        if (!picker.ListActive)
        {
            // ↓ на последней строке меню — фокус «проваливается» в наш список.
            if (down && picker.IsFocusOnLastRow())
            {
                RememberFocusColor(__instance);
                picker.EnterList();
                GameInput.Consume(InputActionId.NavDown);
            }
            return;
        }

        if (up) picker.Move(-1);
        if (down) picker.Move(+1);
        if (confirm) picker.PlaySelected();

        foreach (var action in ListActions)
            GameInput.Consume(action);
    }

    private static void AfterPhoneUpdate(PhoneController __instance)
    {
        var picker = TrackPicker.Instance;
        if (picker is not { ListActive: true })
            return;

        // Фокус в списке — иконки плеера рисуем без подсветки.
        foreach (var icon in PlayerIcons(__instance))
            if (icon != null && icon.color != NormalColor)
                icon.color = NormalColor;

        // Правая подсказка: «Pause» → «Play».
        var softKey = __instance.softKeyRight_;
        var text = softKey?.Text;
        if (text != null && text.Contains("Pause"))
            softKey.SetText(text.Replace("Pause", "Play"));
    }

    /// <summary>Иконки плеера (PLAY, PAUSE, REWIND, NEXT) рядом с названием трека.</summary>
    private static List<Image> PlayerIcons(PhoneController phone)
    {
        if (iconsOwner_ == phone && playerIcons_.Count > 0)
            return playerIcons_;

        playerIcons_.Clear();
        iconsOwner_ = phone;
        var music = phone.nowPlayingText_?.transform.parent?.parent;
        if (music == null)
            return playerIcons_;
        foreach (var name in new[] { "PLAY", "PAUSE", "REWIND", "NEXT" })
        {
            var t = music.Find(name);
            var img = t != null ? t.GetComponent<Image>() : null;
            if (img != null)
                playerIcons_.Add(img);
        }
        Plugin.Debug($"Player icons found: {playerIcons_.Count}");
        return playerIcons_;
    }

    /// <summary>Пока фокус на плеере, его иконки нарисованы цветом фокуса — запоминаем его для списка.</summary>
    private static void RememberFocusColor(PhoneController phone)
    {
        foreach (var icon in PlayerIcons(phone))
        {
            if (icon == null || !icon.gameObject.activeInHierarchy)
                continue;
            if (icon.color != NormalColor)
            {
                FocusColor = icon.color;
                Plugin.Debug($"Focus color: {FocusColor}");
            }
            return;
        }
    }

    /// <summary>Отладка: при нажатии стрелок/Enter пишем, что видит мод.</summary>
    private static void LogStateOnKeys(PhoneController phone, TrackPicker picker)
    {
        if (!Plugin.Verbose.Value)
            return;

        bool rawUp = false, rawDown = false, rawEnter = false;
        try
        {
            var kb = Rewired.ReInput.controllers?.Keyboard;
            if (kb != null)
            {
                rawUp = kb.GetKeyDown(KeyCode.UpArrow);
                rawDown = kb.GetKeyDown(KeyCode.DownArrow);
                rawEnter = kb.GetKeyDown(KeyCode.Return);
            }
        }
        catch { }

        if (!rawUp && !rawDown && !rawEnter)
            return;

        Plugin.Logger.LogInfo(
            $"[f{Time.frameCount}] keys up={rawUp} down={rawDown} enter={rawEnter} | " +
            $"Pressed NavUp={GameInput.Pressed(InputActionId.NavUp)} NavDown={GameInput.Pressed(InputActionId.NavDown)} " +
            $"NavConfirm={GameInput.Pressed(InputActionId.NavConfirm)} | raised={PhoneController.IsRaised} " +
            $"screen={phone.Screen} call={phone.CallActive}/{phone.CallSequenceActive}/{phone.IsCallPromptOpen} " +
            $"foreign={phone.foreignUiDepth_} house={phone.houseViewingActive_} focus={phone.focus_}/{phone.FocusCount} " +
            $"canUse={picker.CanUseList()} listActive={picker.ListActive}");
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
