using System.Collections.Generic;
using Il2CppInterop.Runtime;
using PlanetJem.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NR.PhoneTrackPicker;

/// <summary>
/// Список треков на музыкальном экране телефона, под кнопками плеера.
/// Строки — копии родного текста названия трека (тот же шрифт и цвет).
///
/// Координаты — в системе объекта "phone MUSIC" (3.1.11): контент центрирован по x=50,
/// название трека y=-33, прогресс y=-61, кнопки y=-86, низ экрана ≈ y=-275.
/// </summary>
internal sealed class PhoneListView
{
    public const int Rows = 5;

    private const float CenterX = 50f;
    private const float Top = -108f;     // верх списка
    private const float Width = 196f;
    private const float RowHeight = 30f;
    private const float FontSize = 17f;

    private const float TextLeft = 18f;  // отступ слева — место под значок ▶
    private const float IconSize = 11f;

    private static readonly Color Normal = new(0.5f, 0.5f, 0.5f, 1f);
    private static readonly Color Selected = new(1f, 1f, 1f, 1f);
    private static readonly Color Highlight = new(0.6f, 0.6f, 0.6f, 0.13f);

    private readonly GameObject root_;
    private readonly RectTransform bar_;
    private readonly List<UIText> rows_ = new();
    private RectTransform icon_;

    public bool IsAlive => root_ != null && !root_.WasCollected && root_ != null;

    private PhoneListView(GameObject root, RectTransform bar)
    {
        root_ = root;
        bar_ = bar;
    }

    /// <summary>Создаёт список рядом с родным названием трека. null — если структура телефона не та.</summary>
    public static PhoneListView Create(UIText songName)
    {
        var mask = songName?.transform.parent;
        var music = mask?.parent;
        if (music == null)
        {
            Plugin.Logger.LogWarning("Phone music screen not found — list disabled.");
            return null;
        }

        var root = NewUiObject("NR TrackList", music);
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
        rootRt.pivot = new Vector2(0.5f, 1f);
        // Якорь по центру "phone MUSIC" — как у кнопок плеера (их x=50).
        rootRt.anchoredPosition = new Vector2(CenterX, Top);
        rootRt.sizeDelta = new Vector2(Width, RowHeight * Rows);
        root.AddComponent(Il2CppType.Of<RectMask2D>());

        // Полоса подсветки — под текстом.
        var barGo = NewUiObject("Highlight", root.transform);
        var bar = barGo.GetComponent<RectTransform>();
        SetRow(bar, 0);
        var img = barGo.AddComponent(Il2CppType.Of<Image>()).Cast<Image>();
        img.color = Highlight;
        img.raycastTarget = false;

        var view = new PhoneListView(root, bar);

        for (int i = 0; i < Rows; i++)
        {
            var go = Object.Instantiate(songName.gameObject, root.transform).Cast<GameObject>();
            go.name = $"Row {i}";
            var rt = go.GetComponent<RectTransform>();
            rt.localScale = Vector3.one;
            SetRow(rt, i);
            rt.offsetMin = new Vector2(TextLeft, rt.offsetMin.y);
            rt.offsetMax = new Vector2(-6f, rt.offsetMax.y);

            var tmp = go.GetComponent<TMP_Text>();
            tmp.fontSize = FontSize;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;

            view.rows_.Add(go.GetComponent<UIText>());
        }

        // Значок «играет» — копия родной кнопки PLAY с телефона.
        var play = music.Find("PLAY");
        if (play != null)
        {
            var iconGo = Object.Instantiate(play.gameObject, root.transform).Cast<GameObject>();
            iconGo.name = "Now Playing Icon";
            iconGo.SetActive(true);
            var icon = iconGo.GetComponent<RectTransform>();
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 1f);
            icon.pivot = new Vector2(0.5f, 0.5f);
            icon.sizeDelta = new Vector2(IconSize, IconSize);
            icon.localScale = Vector3.one;
            view.icon_ = icon;
        }
        else
        {
            Plugin.Logger.LogWarning("PLAY icon not found — current track will not be marked.");
        }

        root.SetActive(false);
        Plugin.Debug($"Track list created under '{music.name}'.");
        return view;
    }

    public void Hide()
    {
        if (IsAlive && root_.activeSelf)
            root_.SetActive(false);
    }

    /// <summary>Перерисовать: names — весь плейлист, selected — выбранный, current — играющий.</summary>
    public void Show(IReadOnlyList<string> names, int selected, int current)
    {
        if (!IsAlive)
            return;
        if (!root_.activeSelf)
            root_.SetActive(true);

        int count = names.Count;
        int first = Mathf.Clamp(selected - Rows / 2, 0, Mathf.Max(0, count - Rows));

        for (int i = 0; i < Rows; i++)
        {
            int index = first + i;
            var row = rows_[i];
            bool visible = index < count;
            row.gameObject.SetActive(visible);
            if (!visible)
                continue;

            row.SetText(names[index]);
            row.Color = index == selected ? Selected : Normal;
        }

        SetRow(bar_, selected - first);

        if (icon_ != null)
        {
            int row = current - first;
            bool show = row >= 0 && row < Rows;
            icon_.gameObject.SetActive(show);
            if (show)
                icon_.anchoredPosition = new Vector2(TextLeft / 2f + 1f, -row * RowHeight - RowHeight / 2f);
        }
    }

    private static void SetRow(RectTransform rt, int row)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -row * RowHeight);
        rt.sizeDelta = new Vector2(0f, RowHeight);
    }

    private static GameObject NewUiObject(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.AddComponent(Il2CppType.Of<RectTransform>());
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go;
    }
}
