using System;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class SoulMobileUiChecks
{
    [MenuItem(ProjectKMenu.SoulDev + "모바일 UI 검증")]
    public static void Validate()
    {
        var canvas = SoulUi.OverlayCanvas("MobileUiCheck", 0);
        SoulTooltip tooltip = null;
        try
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            Require(scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand, "Wide screens must retain the full layout");
            var row = SoulUi.Row(canvas.transform, 36);
            var button = SoulUi.Button(row, "검증", Color.white, null, 16);
            SoulUi.Layout(button.gameObject, 36, 36);
            var size = button.GetComponent<LayoutElement>();
            Require(size.minWidth >= 80 && size.minHeight >= 80, "Small callers must retain an 80-unit touch target");
            Require(row.GetComponent<LayoutElement>().minHeight >= size.minHeight, "The button row must reserve the touch target height");
            var text = SoulUi.Text(row, "작은 글자", 12, Color.white);
            SoulUi.Layout(text.gameObject, -1, 16);
            Require(text.fontSize >= 28 && text.GetComponent<LayoutElement>().minHeight >= text.fontSize, "Small text must reserve readable line height");
            var dropdown = SoulUi.Dropdown(row, new[] { "보통", "어려움" }, 0, _ => {});
            Require(dropdown.template.GetComponentInChildren<Toggle>(true).GetComponent<RectTransform>().rect.height >= 80,
                "Inactive dropdown template items must retain their touch height");
            var grid = SoulKit.Grid(canvas.transform, new Vector2(40, 40));
            var cells = grid.GetComponent<GridLayoutGroup>().cellSize;
            Require(cells.x >= 80 && cells.y >= 80, "Square icon grids must retain touch-sized cells");
            SoulTooltip.Show((RectTransform)canvas.transform, null, "짧은 설명", new[] { new SoulLine(null, "한 줄 설명") });
            tooltip = UnityEngine.Object.FindFirstObjectByType<SoulTooltip>();
            var panel = tooltip.GetComponentInChildren<CanvasGroup>();
            Require(!panel.blocksRaycasts && !panel.interactable, "Tooltips must pass pointer input to the stat underneath");
            Require(tooltip.GetComponentInChildren<ScrollRect>() == null, "Stat tooltips must not require scrolling");
            float shortHeight = ((RectTransform)panel.transform).rect.height;
            var longLines = new System.Collections.Generic.List<SoulLine>();
            for (int i = 0; i < 40; i++) longLines.Add(new SoulLine(null, $"계산 항목 {i + 1}: +10%"));
            UnityEngine.Object.DestroyImmediate(tooltip.gameObject);
            SoulTooltip.Show((RectTransform)canvas.transform, null, "긴 설명", longLines);
            tooltip = UnityEngine.Object.FindFirstObjectByType<SoulTooltip>();
            panel = tooltip.GetComponentInChildren<CanvasGroup>();
            var bounds = (RectTransform)panel.transform;
            Require(bounds.rect.height > shortHeight, "Tooltip height must follow its contents");
            float availableHeight = Screen.safeArea.height / tooltip.GetComponent<Canvas>().scaleFactor;
            Require(bounds.rect.height <= availableHeight, "Long tooltips must fit inside the screen using columns");
            var rows = bounds.Find("Rows");
            foreach (RectTransform line in rows)
                Require(line.anchoredPosition.x + line.rect.xMax <= bounds.rect.width - 39, "Every tooltip column must fit inside the panel");
            Debug.Log("[SoulMobileUi] checks passed");
        }
        finally
        {
            if (tooltip != null) UnityEngine.Object.DestroyImmediate(tooltip.gameObject);
            UnityEngine.Object.DestroyImmediate(canvas.gameObject);
        }
    }
    static void Require(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }
}
