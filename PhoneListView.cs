using System.Collections.Generic;
using Il2CppInterop.Runtime;
using PlanetJem.Phone;
using PlanetJem.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NR.PhoneTrackPicker;

/// <summary>
/// Список треков на домашнем экране телефона, под кнопками плеера — как в версии для 3.1.11:
/// полоса подсветки выбранной строки и значок ▶ у играющего трека. Цвета — в жёлтой гамме телефона.
///
/// Координаты — в системе объекта "phone MUSIC" (в 3.2.7 он не изменился):
/// контент центрирован по x=50, название трека y=-33, прогресс y=-61, кнопки y=-86.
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

    private readonly GameObject root_;
    private readonly RectTransform bar_;
    private readonly Image barImage_;
    private readonly List<UIText> rows_ = new();
    private Image icon_;

    public bool IsAlive => root_ != null && !root_.WasCollected && root_ != null;

    private PhoneListView(GameObject root, RectTransform bar, Image barImage)
    {
        root_ = root;
        bar_ = bar;
        barImage_ = barImage;
    }

    /// <summary>Создаёт список под плеером. null — если структура телефона не та.</summary>
    public static PhoneListView Create(PhoneController phone)
    {
        var songName = phone?.nowPlayingText_;
        var music = songName?.transform.parent?.parent;
        if (music == null)
        {
            Plugin.Logger.LogWarning("Phone music screen not found — list disabled.");
            return null;
        }

        var root = NewUiObject("NR TrackList", music);
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
        rootRt.pivot = new Vector2(0.5f, 1f);
        rootRt.anchoredPosition = new Vector2(CenterX, Top);
        rootRt.sizeDelta = new Vector2(Width, RowHeight * Rows);
        root.AddComponent(Il2CppType.Of<RectMask2D>());

        // Полоса подсветки — под текстом.
        var barGo = NewUiObject("Highlight", root.transform);
        var bar = barGo.GetComponent<RectTransform>();
        SetRow(bar, 0);
        var barImage = barGo.AddComponent(Il2CppType.Of<Image>()).Cast<Image>();
        barImage.raycastTarget = false;

        var view = new PhoneListView(root, bar, barImage);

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
            tmp.enableAutoSizing = false;
            tmp.fontSize = FontSize;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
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
            view.icon_ = iconGo.GetComponent<Image>();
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

    /// <summary>names — весь плейлист, selected — выбранный, current — играющий, accent — жёлтый цвет телефона.</summary>
    public void Show(IReadOnlyList<string> names, int selected, int current, Color accent)
    {
        if (!IsAlive)
            return;
        if (!root_.activeSelf)
            root_.SetActive(true);

        // Весь текст и ▶ — тем же жёлтым, что иконки плеера; выбор выделяет только полоса.
        barImage_.color = new Color(accent.r, accent.g, accent.b, 0.12f);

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
            row.Color = accent;
        }

        SetRow(bar_, selected - first);

        if (icon_ != null)
        {
            int row = current - first;
            bool show = row >= 0 && row < Rows;
            icon_.gameObject.SetActive(show);
            if (show)
            {
                icon_.rectTransform.anchoredPosition = new Vector2(TextLeft / 2f + 1f, -row * RowHeight - RowHeight / 2f);
                icon_.color = accent;
            }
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

    internal static GameObject NewUiObject(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.AddComponent(Il2CppType.Of<RectTransform>());
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go;
    }
}

/// <summary>
/// Уведомление о сообщениях в левом верхнем углу экрана: «MSG 2 [0]».
/// Копия родного текста часов (тот же шрифт), зеркально — у левого края.
/// </summary>
internal sealed class MessageBadge
{
    private readonly UIText text_;

    public bool IsAlive => text_ != null && !text_.WasCollected && text_ != null;

    private MessageBadge(UIText text) => text_ = text;

    public static MessageBadge Create(PhoneController phone)
    {
        var time = phone?.timeText_;
        if (time == null)
            return null;

        var parent = time.transform.parent;
        var go = Object.Instantiate(time.gameObject, parent).Cast<GameObject>();
        go.name = "NR Message Badge";
        var rt = go.GetComponent<RectTransform>();
        var src = time.RectTransform;

        // Часы прижаты к правому краю экрана. Ставим надпись зеркально: её левый край на таком же
        // расстоянии от левого края экрана, как правый край часов от правого (+ отступ под значок сети).
        float screenCenter = phone.homeScreen_ != null
            ? parent.InverseTransformPoint(phone.homeScreen_.transform.position).x
            : 0f;
        float width = src.rect.width * src.localScale.x;
        float timeRight = src.anchoredPosition.x + (1f - src.pivot.x) * width;
        float left = 2f * screenCenter - timeRight + BadgeShiftX;
        rt.pivot = new Vector2(0f, src.pivot.y);
        rt.anchoredPosition = new Vector2(left, src.anchoredPosition.y);

        var tmp = go.GetComponent<TMP_Text>();
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.enableAutoSizing = false;
        tmp.fontSize = time.text_ != null ? time.text_.fontSize * BadgeFontScale : tmp.fontSize;
        Plugin.Debug($"Message badge: screenCenter={screenCenter:0.#} timeRight={timeRight:0.#} left={left:0.#}");

        go.SetActive(false);
        Plugin.Debug("Message badge created.");
        return new MessageBadge(go.GetComponent<UIText>());
    }

    /// <summary>Сдвиг вправо, чтобы не налезать на значок сети в левом углу.</summary>
    private const float BadgeShiftX = 26f;

    /// <summary>Надпись чуть мельче часов.</summary>
    private const float BadgeFontScale = 0.8f;

    public void Show(int count, string key, Color accent)
    {
        if (!IsAlive)
            return;
        if (!text_.gameObject.activeSelf)
            text_.gameObject.SetActive(true);
        text_.SetText($"MSG {count} [{key}]");
        text_.Color = accent;
    }

    public void Hide()
    {
        if (IsAlive && text_.gameObject.activeSelf)
            text_.gameObject.SetActive(false);
    }
}
