using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
public sealed class SortingProgressHUD : MonoBehaviour
{
    private sealed class Badge
    {
        public Collider bin;
        public int count, capacity;
        public RectTransform panel;
        public TextMeshProUGUI label;
    }

    private readonly Dictionary<WasteType, Badge> badges = new();

    private RectTransform root;
    private TMP_FontAsset font;
    private Camera view;
    private Canvas canvas;
    private static readonly Color Mint = new Color(.3f, 1f, .58f);

    private static RectTransform Panel(string name, Transform parent, Vector2 size, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.raycastTarget = false;
        image.color = color;
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        return rect;
    }

    private TextMeshProUGUI Label(RectTransform parent, float size)
    {
        var text = new GameObject("Count", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(parent, false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    public void Build(WasteSortingManager owner, Dictionary<WasteType, int> totals)
    {

        font = owner.scoreText.font;
        canvas = owner.scoreText.canvas.rootCanvas;
        root = new GameObject("Sorting progress", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(canvas.transform, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        Color ink = new Color(.025f, .09f, .16f, .94f);
        foreach (var bin in FindObjectsByType<RecyclingBin>(FindObjectsSortMode.None))
        {
            var type = bin.acceptedWasteType;
            if (!totals.TryGetValue(type, out int capacity)) continue;
            var panel = Panel(type + " capacity", root, new Vector2(124, 48), ink);
            var badge = new Badge { bin = bin.GetComponent<Collider>(), capacity = capacity,
                panel = panel, label = Label(panel, 31) };
            badge.label.text = $"0/{capacity}";
            badges[type] = badge;
        }
    }

    public void Record(WasteType type)
    {
        if (!badges.TryGetValue(type, out var badge)) return;
        badge.count++;
        badge.label.text = $"{badge.count}/{badge.capacity}";
        if (badge.count != badge.capacity) return;
        badge.label.color = Mint;
        badge.label.rectTransform.offsetMax = new Vector2(-30, 0);
        // Draw the tick without relying on a glyph in the game's font.
        var shortArm = Panel("Tick left", badge.panel, new Vector2(14, 5), Mint);
        shortArm.anchoredPosition = new Vector2(35, -3);
        shortArm.localRotation = Quaternion.Euler(0, 0, -45);
        var longArm = Panel("Tick right", badge.panel, new Vector2(24, 5), Mint);
        longArm.anchoredPosition = new Vector2(47, 1);
        longArm.localRotation = Quaternion.Euler(0, 0, 52);
    }

    private void LateUpdate()
    {
        if (!view) view = Camera.main;
        if (!view || !root) return;
        Camera ui = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        foreach (var badge in badges.Values)
        {
            if (!badge.bin) continue;
            var bounds = badge.bin.bounds;
            Vector3 point = view.WorldToScreenPoint(bounds.center - Vector3.up * bounds.extents.y);
            float span = Vector3.Distance(point, view.WorldToScreenPoint(bounds.center +
                Vector3.down * bounds.extents.y + view.transform.right * 2.55f));
            point.y -= span * .65f;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            bool behindClock = Mathf.Abs(point.x - Screen.width * .5f) < 130 * scale &&
                point.y > Screen.height - 110 * scale;
            bool visible = !behindClock && point.z > 0 && view.pixelRect.Contains(point);
            badge.panel.gameObject.SetActive(visible);
            if (!visible) continue;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, point, ui, out var local);
            badge.panel.anchoredPosition = local;
            badge.panel.localScale = Vector3.one * Mathf.Min(1f, span / (124f * canvas.scaleFactor));
        }
    }

    public void Hide()
    {
        if (root) root.gameObject.SetActive(false);
        enabled = false;
    }
}
