using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 附在 ScrollView Content 的道具 Image 上。
/// 拖拽時在場景中生成世界空間 Prefab，大小自動對應 UI Image 的尺寸。
/// 放開後道具留在場景中可獨立使用；拖拽期間底部 UI 面板半透明，放開後恢復。
/// 需求：掛有此腳本的 Image 父層（或自身）需有 CanvasGroup；
///       worldPrefab 掛有 FeedingFishController 或 SoapBathController。
/// </summary>
public class UIItemSpawner : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Spawn")]
    [Tooltip("拖拽時在場景生成的世界空間 Prefab")]
    [SerializeField] private GameObject worldPrefab;

    [Header("UI Feedback")]
    [Tooltip("拖拽期間要半透明的 CanvasGroup（留空則自動往父層尋找）")]
    [SerializeField] private CanvasGroup panelCanvasGroup;
    [Range(0f, 1f)]
    [SerializeField] private float dragAlpha = 0.4f;

    private Camera mainCamera;
    private Canvas parentCanvas;
    private RectTransform imageRect;
    private GameObject spawnedItem;

    void Awake()
    {
        mainCamera = Camera.main;
        imageRect  = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();

        if (panelCanvasGroup == null)
            panelCanvasGroup = GetComponentInParent<CanvasGroup>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (worldPrefab == null) return;

        spawnedItem = Instantiate(worldPrefab, ScreenToWorldPos(eventData.position), Quaternion.identity);
        ApplyUIScale(spawnedItem);

        if (panelCanvasGroup != null)
            panelCanvasGroup.alpha = dragAlpha;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (spawnedItem == null) return;
        spawnedItem.transform.position = ScreenToWorldPos(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (panelCanvasGroup != null)
            panelCanvasGroup.alpha = 1f;

        if (spawnedItem != null)
        {
            // 命中寵物則觸發效果，未命中則 TryUse() 內部自行銷毀
            var item = spawnedItem.GetComponent<IWorldItem>();
            if (item != null)
                item.TryUse();
            else
                Destroy(spawnedItem);
        }

        spawnedItem = null;
    }

    // 將 UI 螢幕座標轉換為世界座標（Z 對應相機距離，使物件出現在 Z=0 平面）
    private Vector3 ScreenToWorldPos(Vector2 screenPos)
    {
        Vector3 pos = new Vector3(screenPos.x, screenPos.y,
            Mathf.Abs(mainCamera.transform.position.z));
        return mainCamera.ScreenToWorldPoint(pos);
    }

    // 根據 UI Image 的像素尺寸換算世界單位，套用到生成物件的 scale
    private void ApplyUIScale(GameObject item)
    {
        if (imageRect == null || parentCanvas == null) return;

        var sr = item.GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;

        // UI Image 的螢幕像素大小（含 Canvas scaleFactor）
        float canvasScale   = parentCanvas.scaleFactor;
        float targetWidthPx = imageRect.rect.width  * canvasScale;
        float targetHeightPx= imageRect.rect.height * canvasScale;

        // 螢幕像素 → 世界單位（正交相機：螢幕高度 = 2 × orthographicSize）
        float pxPerUnit     = Screen.height / (2f * mainCamera.orthographicSize);
        float targetWorldW  = targetWidthPx  / pxPerUnit;
        float targetWorldH  = targetHeightPx / pxPerUnit;

        // Sprite 的原始世界尺寸
        Vector2 naturalSize = sr.sprite.bounds.size;

        item.transform.localScale = new Vector3(
            targetWorldW / naturalSize.x,
            targetWorldH / naturalSize.y,
            1f
        );
    }
}
