using System.Collections;
using UnityEngine;

/// <summary>
/// 魚道具控制器：由 UIItemSpawner 拖拽後放開，命中寵物觸發餵食並銷毀，未命中直接銷毀。
/// 需求：Collider2D；寵物設 Tag "Pet" 並掛有 PetDragController、Animator、AudioSource。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class FeedingFishController : MonoBehaviour, IWorldItem
{
    [Header("Detection")]
    [Tooltip("寵物的 Tag")]
    [SerializeField] private string petTag = "Pet";

    [Header("Eat Effect")]
    [Tooltip("寵物吃東西的 Sprite（留空則自動從 Resources 載入）")]
    [SerializeField] private Sprite eatSprite;
    [Tooltip("寵物吃東西的音效")]
    [SerializeField] private AudioClip eatSound;
    [Range(0.5f, 5f)]
    [SerializeField] private float eatDuration = 2f;

    [Header("Dialogue")]
    [Tooltip("咀嚼食物時隨機顯示的狀聲詞")]
    [SerializeField] private string[] eatDialogues = { "喀滋喀滋...", "嗯嗯～好好吃！" };

    private Camera mainCamera;
    private Vector3 dragOffset;

    void Awake()
    {
        mainCamera = Camera.main;

        if (eatSprite == null)
            eatSprite = Resources.Load<Sprite>("Art/PolarBear/Eat");
    }

    void OnMouseDown()
    {
        dragOffset = transform.position - GetMouseWorldPos();
    }

    void OnMouseDrag()
    {
        transform.position = GetMouseWorldPos() + dragOffset;
    }

    void OnMouseUp() => TryUse();

    /// <summary>
    /// 偵測目前位置是否命中寵物：命中則餵食，未命中則銷毀自身。
    /// </summary>
    public void TryUse()
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(transform.position);
        foreach (Collider2D hit in hits)
        {
            if (!hit.CompareTag(petTag)) continue;

            FeedPet(hit.gameObject);
            return;
        }

        Destroy(gameObject);
    }

    private void FeedPet(GameObject pet)
    {
        var petAnimator = pet.GetComponent<Animator>();
        var petRenderer = pet.GetComponent<SpriteRenderer>();
        var petAudio    = pet.GetComponent<AudioSource>();
        var petCollider = pet.GetComponent<Collider2D>();
        var petMono     = pet.GetComponent<PetDragController>();

        if (petCollider != null) petCollider.enabled = false;
        if (petAnimator != null) petAnimator.enabled = false;
        if (petRenderer != null && eatSprite != null) petRenderer.sprite = eatSprite;
        if (petAudio    != null && eatSound  != null) petAudio.PlayOneShot(eatSound);

        if (eatDialogues != null && eatDialogues.Length > 0)
            DialogueBubbleUI.Instance?.ShowMessage(eatDialogues[Random.Range(0, eatDialogues.Length)]);

        if (petMono != null)
            petMono.StartCoroutine(RestoreAfterEat(petCollider, petAnimator, eatDuration));

        Destroy(gameObject);
    }

    private IEnumerator RestoreAfterEat(Collider2D petCollider, Animator petAnimator, float duration)
    {
        yield return new WaitForSeconds(duration);

        if (petAnimator != null)
        {
            petAnimator.enabled = true;
            petAnimator.Play("walk");
        }
        if (petCollider != null) petCollider.enabled = true;
    }

    private Vector3 GetMouseWorldPos()
    {
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = mainCamera.WorldToScreenPoint(transform.position).z;
        return mainCamera.ScreenToWorldPoint(mousePos);
    }
}
