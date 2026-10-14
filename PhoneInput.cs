using HarmonyLib;
using PlanetJem.Input;
using UnityEngine;

namespace NR.PhoneTrackPicker;

/// <summary>
/// Перехват ввода (проверено на 3.1.11):
///  - игра открывает/закрывает телефон по GameInput.Released(DrivePhone) → phoneMove(false);
///    мы отдаём ей «отпускание» только когда кнопку продержали HoldSeconds;
///  - короткое нажатие ↑ при открытом телефоне — листание вверх;
///  - пока телефон открыт, ↑/↓/Enter не доходят до игры (↓ = ещё и меню машины).
/// </summary>
internal static class PhoneInput
{
    /// <summary>Наше представление о том, поднят ли телефон.</summary>
    public static bool PhoneOpen;

    /// <summary>Во время звонков ничего не перехватываем.</summary>
    public static bool Suspended;

    /// <summary>В этом кадре кнопку додержали — пора переключить телефон.</summary>
    public static bool ToggleNow { get; private set; }

    /// <summary>В этом кадре кнопку телефона коротко нажали и отпустили.</summary>
    public static bool TapUp { get; private set; }

    // Телефон переключили мы (удержанием) — в отличие от игры (звонок, сюжет).
    private static int ourToggleFrame_ = -1;

    private static int frame_ = -1;
    private static bool wasHeld_, fired_;
    private static float pressStart_;
    private static bool bypass_;

    /// <summary>Считает состояние один раз за кадр, кто бы ни спросил первым.</summary>
    public static void Tick()
    {
        if (frame_ == Time.frameCount)
            return;
        frame_ = Time.frameCount;

        bool held = Raw.Held(InputActionId.DrivePhone);
        ToggleNow = false;
        TapUp = false;

        if (held && !wasHeld_)
        {
            pressStart_ = Time.unscaledTime;
            fired_ = false;
        }

        if (held && !fired_ && Time.unscaledTime - pressStart_ >= Plugin.HoldSeconds.Value)
        {
            fired_ = true;
            ToggleNow = true;
        }

        if (!held && wasHeld_ && !fired_)
            TapUp = true;

        wasHeld_ = held;
    }

    /// <summary>Вызовы GameInput в обход наших патчей.</summary>
    public static class Raw
    {
        public static bool Held(InputActionId a) { bypass_ = true; try { return GameInput.Held(a); } finally { bypass_ = false; } }
        public static bool Pressed(InputActionId a) { bypass_ = true; try { return GameInput.Pressed(a); } finally { bypass_ = false; } }
    }

    private static bool IsBlockedWhileOpen(InputActionId a) =>
        a is InputActionId.NavUp or InputActionId.NavDown or InputActionId.DriveCarMenu
          or InputActionId.NavConfirm or InputActionId.DriveInteract;

    /// <returns>true — пропустить оригинальный метод и вернуть __result.</returns>
    private static bool Intercept(InputActionId action, bool isRelease, ref bool result)
    {
        if (bypass_ || Suspended)
            return false;

        if (action == InputActionId.DrivePhone)
        {
            Tick();
            result = isRelease && ToggleNow;
            if (result)
            {
                ourToggleFrame_ = Time.frameCount;
                Plugin.Debug($"[f{Time.frameCount}] hold reached → toggle phone");
            }
            return true;
        }

        if (PhoneOpen && IsBlockedWhileOpen(action))
        {
            result = false;
            return true;
        }

        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(GameInput), nameof(GameInput.Released))]
    private static bool Released(InputActionId action, ref bool __result) => !Intercept(action, true, ref __result);

    [HarmonyPrefix, HarmonyPatch(typeof(GameInput), nameof(GameInput.Pressed))]
    private static bool Pressed(InputActionId action, ref bool __result) => !Intercept(action, false, ref __result);

    [HarmonyPrefix, HarmonyPatch(typeof(GameInput), nameof(GameInput.Held))]
    private static bool Held(InputActionId action, ref bool __result) => !Intercept(action, false, ref __result);

    [HarmonyPrefix, HarmonyPatch(typeof(GameInput), nameof(GameInput.LongPressed))]
    private static bool LongPressed(InputActionId action, ref bool __result) => !Intercept(action, false, ref __result);

    [HarmonyPrefix, HarmonyPatch(typeof(GameInput), nameof(GameInput.DoublePressed))]
    private static bool DoublePressed(InputActionId action, ref bool __result) => !Intercept(action, false, ref __result);

    [HarmonyPostfix, HarmonyPatch(typeof(RCC_DashboardInputs), nameof(RCC_DashboardInputs.phoneMove))]
    private static void PhoneMove(RCC_DashboardInputs __instance, bool forceDown)
    {
        bool ours = ourToggleFrame_ == Time.frameCount;
        bool wasUp = IsPhoneUp(__instance);
        // Открыт для выбора музыки, только если поднимали мы. Если телефон двигает
        // сама игра (звонок, сюжет) — режим выбора выключен.
        PhoneOpen = ours && !forceDown && !wasUp;
        Plugin.Debug($"[f{Time.frameCount}] phoneMove(forceDown={forceDown}, ours={ours}, wasUp={wasUp}, " +
                     $"lerp={__instance.phoneLerp:0}, low={__instance.phoneHeightLow:0}, full={__instance.phoneHeightFull:0}) → PhoneOpen={PhoneOpen}");
    }

    /// <summary>Поднят ли телефон сейчас — по его положению на экране (закрыт ≈ -1005, открыт ≈ -360).</summary>
    private static bool IsPhoneUp(RCC_DashboardInputs dash)
    {
        float low = dash.phoneHeightLow, full = dash.phoneHeightFull;
        float mid = Mathf.Abs(full - low) > 1f ? (low + full) / 2f : -680f;
        return full > low ? dash.phoneLerp > mid : dash.phoneLerp < mid;
    }
}
