using System.Text;
using TMPro;
using UnityEngine;

namespace NR.PhoneTrackPicker;

/// <summary>Отладка: выгружает в лог иерархию интерфейса телефона.</summary>
internal static class UiDump
{
    public static void Dump(Transform root, int maxDepth = 8)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== UI dump of '{root.name}' ===");
        Walk(root, 0, maxDepth, sb);
        Plugin.Logger.LogInfo(sb.ToString());
    }

    private static void Walk(Transform t, int depth, int maxDepth, StringBuilder sb)
    {
        var indent = new string(' ', depth * 2);
        sb.Append(indent).Append(t.gameObject.activeSelf ? "+ " : "- ").Append(t.name);

        var rt = t.TryCast<RectTransform>();
        if (rt != null)
            sb.Append($"  pos={V(rt.anchoredPosition)} size={V(rt.sizeDelta)} rect={V(rt.rect.size)} " +
                      $"aMin={V(rt.anchorMin)} aMax={V(rt.anchorMax)} pivot={V(rt.pivot)} scale={t.localScale.x:0.##}");

        var comps = t.GetComponents<Component>();
        sb.Append("  [");
        foreach (var c in comps)
        {
            if (c == null) continue;
            var name = c.GetIl2CppType().Name;
            if (name is "RectTransform" or "Transform") continue;
            sb.Append(name).Append(' ');
        }
        sb.Append(']');

        var tmp = t.GetComponent<TMP_Text>();
        if (tmp != null)
            sb.Append($"  text='{tmp.text}' font={tmp.font?.name} size={tmp.fontSize:0.#} color={tmp.color} " +
                      $"align={tmp.alignment} wrap={tmp.enableWordWrapping} overflow={tmp.overflowMode}");

        var img = t.GetComponent<UnityEngine.UI.Image>();
        if (img != null)
            sb.Append($"  img={img.sprite?.name} color={img.color}");

        sb.AppendLine();

        if (depth >= maxDepth)
            return;
        for (int i = 0; i < t.childCount; i++)
            Walk(t.GetChild(i), depth + 1, maxDepth, sb);
    }

    private static string V(Vector2 v) => $"({v.x:0.#},{v.y:0.#})";
}
