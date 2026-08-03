using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 肥皂道具控制器：場景中可拖拽，放到寵物身上觸發搓澡。
/// 搓澡期間隨機生成泡泡、寵物無法被拖拽；結束後肥皂回到原位。
/// 需求：Collider2D（點擊偵測）；寵物設 Tag "Pet" 並掛有 PetDragController；
///       bubblePrefab 為帶有 SpriteRenderer 的簡單 Prefab。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SoapBathController : MonoBehaviour, IWorldItem
{
    [Header("Detection")]
    [Tooltip("寵物的 Tag")]
    [SerializeField] private string petTag = "Pet";

    [Header("Bath Effect")]
    [Tooltip("寵物搓澡的 Sprite")]
    [SerializeField] private Sprite bathSprite;
    [Range(1f, 10f)]
    [SerializeField] private float bathDuration = 4f;

    [Header("Bubbles")]
    [Tooltip("泡泡 Prefab（需有 SpriteRenderer）")]
    [SerializeField] private GameObject bubblePrefab;
    [Tooltip("每顆泡泡生成間隔（秒）")]
    [Range(0.05f, 1f)]
    [SerializeField] private float bubbleInterval = 0.25f;
    [Tooltip("泡泡隨機散布半徑")]
    [Range(0.1f, 3f)]
    [SerializeField] private float bubbleSpawnRadius = 0.8f;

    [Header("Dialogue")]
    [Tooltip("開始洗澡時顯示的台詞")]
    [SerializeField] private string bathDialogue = "好開心～好舒服～";

    private Camera mainCamera;
    private Vector3 startPosition;
    private Vector3 dragOffset;
    private bool isBathing;
    private readonly List<GameObject> activeBubbles = new List<GameObject>();

    void Awake()
    {
        mainCamera = Camera.main;
        startPosition = transform.position;
    }

    void OnMouseDown()
    {
        if (isBathing) return;
        dragOffset = transform.position - GetMouseWorldPos();
    }

    void OnMouseDrag()
    {
        if (isBathing) return;
        transform.position = GetMouseWorldPos() + dragOffset;
    }

    void OnMouseUp() => TryUse();

    /// <summary>
    /// 偵測目前位置是否命中寵物：命中則開始搓澡，未命中則銷毀自身。
    /// </summary>
    public void TryUse()
    {
        if (isBathing) return;

        Collider2D[] hits = Physics2D.OverlapPointAll(transform.position);
        foreach (Collider2D hit in hits)
        {
            if (hit.gameObject == gameObject) continue;
            if (!hit.CompareTag(petTag)) continue;

            StartCoroutine(BathRoutine(hit.gameObject));
            return;
        }

        Destroy(gameObject);
    }

    private IEnumerator BathRoutine(GameObject pet)
    {
        isBathing = true;

        var petAnimator = pet.GetComponent<Animator>();
        var petRenderer = pet.GetComponent<SpriteRenderer>();
        var petCollider = pet.GetComponent<Collider2D>();

        // 停用碰撞體，防止搓澡期間被拖拽
        if (petCollider != null) petCollider.enabled = false;

        // 暫停動畫並切換為搓澡圖片
        if (petAnimator != null) petAnimator.enabled = false;
        if (petRenderer != null && bathSprite != null) petRenderer.sprite = bathSprite;

        if (!string.IsNullOrEmpty(bathDialogue))
            DialogueBubbleUI.Instance?.ShowMessage(bathDialogue);

        // 搓澡期間持續隨機生成泡泡
        float elapsed = 0f;
        float nextBubbleTime = 0f;

        while (elapsed < bathDuration)
        {
            elapsed += Time.deltaTime;

            if (elapsed >= nextBubbleTime)
            {
                SpawnBubble(pet.transform.position);
                nextBubbleTime += bubbleInterval;
            }

            yield return null;
        }

        // 恢復寵物步行動畫與碰撞體
        if (petAnimator != null)
        {
            petAnimator.enabled = true;
            petAnimator.Play("walk");
        }
        if (petCollider != null) petCollider.enabled = true;

        Destroy(gameObject);
    }

    void OnDestroy()
    {
        // 肥皂銷毀時清除所有尚未消失的泡泡
        foreach (var bubble in activeBubbles)
            if (bubble != null) Destroy(bubble);
    }

    private void SpawnBubble(Vector3 petCenter)
    {
        if (bubblePrefab == null) return;

        Vector2 offset = Random.insideUnitCircle * bubbleSpawnRadius;
        Vector3 spawnPos = petCenter + new Vector3(offset.x, offset.y + 0.5f, 0f);
        GameObject bubble = Instantiate(bubblePrefab, spawnPos, Quaternion.identity);
        activeBubbles.Add(bubble);
        StartCoroutine(AnimateBubble(bubble));
    }

    // 泡泡向上漂移 + 淡出，結束後自動銷毀
    private IEnumerator AnimateBubble(GameObject bubble)
    {
        if (bubble == null) yield break;

        float lifetime  = Random.Range(0.8f, 1.8f);
        float riseSpeed = Random.Range(0.8f, 2.0f);
        float elapsed   = 0f;
        var sr = bubble.GetComponent<SpriteRenderer>();

        while (elapsed < lifetime)
        {
            if (bubble == null) yield break;

            elapsed += Time.deltaTime;
            bubble.transform.position += Vector3.up * riseSpeed * Time.deltaTime;

            if (sr != null)
            {
                Color c = sr.color;
                c.a = 1f - (elapsed / lifetime);
                sr.color = c;
            }

            yield return null;
        }

        if (bubble != null)
        {
            activeBubbles.Remove(bubble);
            Destroy(bubble);
        }
    }

    // 將螢幕座標轉為世界座標，保留物件原本的 Z 深度
    private Vector3 GetMouseWorldPos()
    {
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = mainCamera.WorldToScreenPoint(transform.position).z;
        return mainCamera.ScreenToWorldPoint(mousePos);
    }
}
