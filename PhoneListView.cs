using System.Collections.Generic;
using Il2CppInterop.Runtime;
using PlanetJem.Phone;
using PlanetJem.UI.Components;
using TMPro;
using UnityEngine;

namespace NR.PhoneTrackPicker;

/// <summary>
/// Список треков строками родного меню телефона (3.2.7).
/// Строки — копии шаблона PhoneController.menuItemTemplate_ («Label ... State»),
/// добавленные в конец menuContent_ (VerticalLayoutGroup сам раскладывает их под плеером).
/// </summary>
internal sealed class PhoneListView
{
    /// <summary>Сколько строк влезает в меню под плеером (высота меню 136 = 4 строки по 34).</summary>
    private const int MenuCapacity = 4;
    private const int MinRows = 2;

    /// <summary>Отступ названия слева и ширина колонки «NOW» (строка меню шириной 244).</summary>
    private const float LabelIndent = 28f;
    private const float StateWidth = 52f;

    /// <summary>Один размер шрифта для всех строк (у родных пунктов меню 25).</summary>
    private const float FontSize = 22f;

    private readonly RectTransform menu_;
    private readonly List<Row> rows_ = new();

    private sealed class Row
    {
        public GameObject Go;
        public UIPhoneMenuItemView View;
        public UIText Label;
        public UIText State;
    }

    public bool IsAlive => menu_ != null && !menu_.WasCollected && menu_ != null && rows_.Count > 0 && rows_[0].Go != null;

    private PhoneListView(RectTransform menu)
    {
        menu_ = menu;
    }

    public static PhoneListView Create(PhoneController phone)
    {
        var menu = phone?.menuContent_;
        var template = phone?.menuItemTemplate_;
        if (menu == null || template == null)
        {
            Plugin.Logger.LogWarning("Phone menu not found — list disabled.");
            return null;
        }

        var view = new PhoneListView(menu);
        for (int i = 0; i < MenuCapacity; i++)
        {
            var go = Object.Instantiate(template.gameObject, menu, false).Cast<GameObject>();
            go.name = $"NR Track {i}";
            go.SetActive(false);

            // Строки не должны переводить свой текст по ключу локализации — текст наш.
            foreach (var binding in go.GetComponentsInChildren(Il2CppType.Of<PlanetJem.UI.UILocaleBinding>(), true))
                Object.Destroy(binding);

            var itemView = go.GetComponent<UIPhoneMenuItemView>();

            // У шаблона обрезка выключена (родные пункты короткие) — длинные названия
            // треков вылезали за экран и налезали на «NOW». Обрезаем с многоточием.
            var label = itemView?.label_?.text_;
            if (label != null)
            {
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Ellipsis;
                // У шаблона включено автоуменьшение: длинные названия становились мельче коротких.
                label.enableAutoSizing = false;
                label.fontSize = FontSize;
            }
            var state = itemView?.state_?.text_;
            if (state != null)
            {
                state.enableAutoSizing = false;
                state.fontSize = FontSize;
            }

            // Блок списка — ближе к середине экрана, а не у левого края:
            // отступ слева у названия и чуть уже колонка «NOW» справа.
            var labelRect = itemView?.label_?.RectTransform;
            if (labelRect != null)
            {
                labelRect.offsetMin = new Vector2(LabelIndent, labelRect.offsetMin.y);
                labelRect.offsetMax = new Vector2(-StateWidth, labelRect.offsetMax.y);
            }
            var stateRect = itemView?.state_?.RectTransform;
            if (stateRect != null)
                stateRect.sizeDelta = new Vector2(StateWidth, stateRect.sizeDelta.y);

            view.rows_.Add(new Row
            {
                Go = go,
                View = itemView,
                Label = itemView?.label_,
                State = itemView?.state_,
            });
        }

        Plugin.Debug($"Track list created in '{menu.name}' ({MenuCapacity} rows).");
        return view;
    }

    public void Hide()
    {
        if (!IsAlive)
            return;
        foreach (var row in rows_)
            if (row.Go.activeSelf)
                row.Go.SetActive(false);
    }

    /// <summary>names — весь плейлист, selected — выбранный, current — играющий.</summary>
    public void Show(IReadOnlyList<string> names, int selected, int current)
    {
        if (!IsAlive)
            return;

        int visible = Mathf.Clamp(MenuCapacity - CountNativeRows(), MinRows, MenuCapacity);
        visible = Mathf.Min(visible, names.Count);
        int first = Mathf.Clamp(selected - visible / 2, 0, Mathf.Max(0, names.Count - visible));

        for (int i = 0; i < rows_.Count; i++)
        {
            var row = rows_[i];
            int index = first + i;
            bool show = i < visible;
            if (row.Go.activeSelf != show)
                row.Go.SetActive(show);
            if (!show)
                continue;

            row.Go.transform.SetAsLastSibling();
            row.Label?.SetText(names[index]);
            row.State?.SetText(index == current ? "NOW" : "");
            row.View?.SetSelected(index == selected, PhoneHooks.NormalColor, PhoneHooks.FocusColor);
        }
    }

    /// <summary>Сколько родных строк меню сейчас видно (например, «Сообщения»).</summary>
    private int CountNativeRows()
    {
        int count = 0;
        for (int i = 0; i < menu_.childCount; i++)
        {
            var child = menu_.GetChild(i);
            if (child.gameObject.activeSelf && !child.name.StartsWith("NR Track"))
                count++;
        }
        return count;
    }
}
