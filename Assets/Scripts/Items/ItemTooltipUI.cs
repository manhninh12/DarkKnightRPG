using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemTooltipUI : MonoBehaviour
{
    private const float Gap = 8f;

    private Canvas targetCanvas;
    private RectTransform canvasRect;
    private RectTransform panelRect;
    private TextMeshProUGUI label;
    private Component currentOwner;

    public static ItemTooltipUI GetOrCreate(Transform source)
    {
        Canvas sourceCanvas = source.GetComponentInParent<Canvas>();
        if (sourceCanvas == null)
        {
            Debug.LogWarning("Không tìm thấy Canvas cho tooltip item.", source);
            return null;
        }

        Canvas rootCanvas = sourceCanvas.rootCanvas;
        ItemTooltipUI tooltip = rootCanvas.GetComponentInChildren<ItemTooltipUI>(true);
        if (tooltip != null)
        {
            return tooltip;
        }

        GameObject tooltipObject = new GameObject("ItemStatsTooltip", typeof(RectTransform), typeof(Image));
        tooltipObject.transform.SetParent(rootCanvas.transform, false);
        return tooltipObject.AddComponent<ItemTooltipUI>();
    }

    private void Awake()
    {
        targetCanvas = GetComponentInParent<Canvas>();
        if (targetCanvas == null)
        {
            Debug.LogError("ItemTooltipUI phải nằm bên trong một Canvas.", this);
            enabled = false;
            return;
        }

        canvasRect = targetCanvas.transform as RectTransform;
        panelRect = transform as RectTransform;
        panelRect.sizeDelta = new Vector2(180f, 42f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchorMin = canvasRect.pivot;
        panelRect.anchorMax = canvasRect.pivot;

        Image background = GetComponent<Image>();
        background.color = new Color(0.08f, 0.1f, 0.17f, 0.95f);
        background.raycastTarget = false;

        GameObject labelObject = new GameObject("Stats", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(transform, false);
        RectTransform labelRect = labelObject.transform as RectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(8f, 4f);
        labelRect.offsetMax = new Vector2(-8f, -4f);

        label = labelObject.GetComponent<TextMeshProUGUI>();
        label.color = new Color32(80, 180, 255, 255);
        label.fontSize = 18f;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        gameObject.SetActive(false);
    }

    public void Show(ItemData item, Component owner, RectTransform slotRect)
    {
        if (item == null || slotRect == null)
        {
            Hide(owner);
            return;
        }

        string statText = item.GetStatText();
        if (string.IsNullOrWhiteSpace(statText))
        {
            Hide(owner);
            return;
        }

        currentOwner = owner;
        label.text = statText;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        PositionBeside(slotRect);
    }

    public void Hide(Component owner)
    {
        if (currentOwner != owner)
        {
            return;
        }

        currentOwner = null;
        gameObject.SetActive(false);
    }

    private void PositionBeside(RectTransform slotRect)
    {
        Vector3[] corners = new Vector3[4];
        slotRect.GetWorldCorners(corners);
        Camera eventCamera = targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : targetCanvas.worldCamera;

        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[2]);
        Vector2 topLeft = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[1]);
        float width = panelRect.rect.width * targetCanvas.scaleFactor;
        float height = panelRect.rect.height * targetCanvas.scaleFactor;

        Vector2 screenPosition = new Vector2(topRight.x + Gap, topRight.y);
        if (screenPosition.x + width > Screen.width)
        {
            screenPosition.x = topLeft.x - width - Gap;
        }

        screenPosition.x = Mathf.Clamp(screenPosition.x, 0f, Mathf.Max(0f, Screen.width - width));
        screenPosition.y = Mathf.Clamp(screenPosition.y, height, Screen.height);

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPosition,
                eventCamera,
                out Vector2 localPosition))
        {
            panelRect.anchoredPosition = localPosition;
        }
    }
}
