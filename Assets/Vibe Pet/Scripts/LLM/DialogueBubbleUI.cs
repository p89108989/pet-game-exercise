using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 顯示在寵物頭上的對話氣泡，掛在寵物子物件的 World Space Canvas 上。
/// 顯示訊息後會在 displayDuration 秒後自動隱藏。
/// </summary>
public class DialogueBubbleUI : MonoBehaviour
{
    /// <summary>場景中唯一的對話氣泡，讓餵食、洗澡等其他腳本不用手動拉 Inspector 引用也能顯示訊息。</summary>
    public static DialogueBubbleUI Instance { get; private set; }

    [Header("References")]
    [Tooltip("氣泡的顯示/隱藏根物件（通常是 Canvas 或其下的 Panel）")]
    [SerializeField] private GameObject bubbleRoot;
    [SerializeField] private Text bubbleText;

    [Header("Settings")]
    [Tooltip("訊息顯示幾秒後自動消失")]
    [SerializeField] private float displayDuration = 4f;

    [Header("Follow Target")]
    [Tooltip("氣泡要跟隨的物件（例如寵物），留空則氣泡固定不動")]
    [SerializeField] private Transform followTarget;
    [Tooltip("氣泡相對於跟隨目標的世界座標偏移量（例如往上偏移，顯示在頭上）")]
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 1.1f, 0f);

    private Coroutine hideCoroutine;
    private RectTransform bubbleRectTransform;
    private RectTransform canvasRectTransform;
    private Camera uiCamera;

    void Awake()
    {
        Instance = this;

        if (bubbleRoot != null)
        {
            bubbleRectTransform = bubbleRoot.GetComponent<RectTransform>();
            var canvas = bubbleRoot.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var rootCanvas = canvas.rootCanvas;
                canvasRectTransform = rootCanvas.GetComponent<RectTransform>();
                uiCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            }

            bubbleRoot.SetActive(false);
        }
    }

    // 讓對話氣泡的畫面位置跟著寵物的世界座標移動
    void LateUpdate()
    {
        if (followTarget == null || bubbleRectTransform == null || canvasRectTransform == null) return;
        if (!bubbleRoot.activeSelf) return;

        var screenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, followTarget.position + followOffset);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRectTransform, screenPoint, uiCamera, out var localPoint))
        {
            bubbleRectTransform.anchoredPosition = localPoint;
        }
    }

    /// <summary>顯示一句話，蓋掉尚未消失的前一句。</summary>
    public void ShowMessage(string message)
    {
        if (bubbleRoot == null || bubbleText == null) return;

        if (hideCoroutine != null)
            StopCoroutine(hideCoroutine);

        bubbleText.text = message;
        bubbleRoot.SetActive(true);
        hideCoroutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        bubbleRoot.SetActive(false);
        hideCoroutine = null;
    }

    void OnDisable()
    {
        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }
    }
}
