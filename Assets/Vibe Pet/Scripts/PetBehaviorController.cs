using System.Collections;
using UnityEngine;

/// <summary>
/// 北極熊自主行為：在設定範圍內隨機行走、睡覺、發呆。
/// 偵測到拖拽（PetDragController.IsDragging）或 Collider 停用（進食/搓澡）時自動暫停。
/// </summary>
public class PetBehaviorController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private Vector2 walkDurationRange = new Vector2(2f, 5f);

    [Header("Bounds")]
    [Tooltip("可移動範圍的中心（World Space）")]
    [SerializeField] private Vector2 boundsCenter;
    [SerializeField] private Vector2 boundsSize = new Vector2(10f, 4f);

    [Header("State Weights")]
    [Range(0f, 10f)] [SerializeField] private float walkWeight  = 6f;
    [Range(0f, 10f)] [SerializeField] private float sleepWeight = 2f;
    [Range(0f, 10f)] [SerializeField] private float idleWeight  = 2f;

    [Header("State Durations")]
    [SerializeField] private Vector2 sleepDurationRange = new Vector2(4f, 9f);
    [SerializeField] private Vector2 idleDurationRange  = new Vector2(2f, 5f);

    [Header("Sprites")]
    [Tooltip("睡覺 Sprite（留空則自動從 Resources 載入）")]
    [SerializeField] private Sprite sleepSprite;
    [Tooltip("發呆 Sprite（留空則自動從 Resources 載入）")]
    [SerializeField] private Sprite idleSprite;

    private enum PetState { Walking, Sleeping, Idling }

    private Animator          animator;
    private SpriteRenderer    spriteRenderer;
    private Collider2D        col;
    private PetDragController dragController;

    // 被拖拽中，或 Collider 停用（進食 / 搓澡），則視為忙碌
    private bool IsBusy =>
        (dragController != null && dragController.IsDragging) || !col.enabled;

    void Awake()
    {
        animator       = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        col            = GetComponent<Collider2D>();
        dragController = GetComponent<PetDragController>();

        if (sleepSprite == null) sleepSprite = Resources.Load<Sprite>("Art/PolarBear/Sleep");
        if (idleSprite  == null) idleSprite  = Resources.Load<Sprite>("Art/PolarBear/Think");
    }

    // Reset() 在 Editor 中加入組件時呼叫，自動以物件位置作為範圍中心
    void Reset() => boundsCenter = transform.position;

    void Start() => StartCoroutine(BehaviorLoop());

    // ── 主行為迴圈 ──────────────────────────────────────────────────────────

    private IEnumerator BehaviorLoop()
    {
        while (true)
        {
            while (IsBusy) yield return null;
            yield return StartCoroutine(RunState(PickNextState()));
        }
    }

    private PetState PickNextState()
    {
        float total = walkWeight + sleepWeight + idleWeight;
        float r = Random.Range(0f, total);
        if (r < walkWeight)               return PetState.Walking;
        if (r < walkWeight + sleepWeight) return PetState.Sleeping;
        return PetState.Idling;
    }

    private IEnumerator RunState(PetState state)
    {
        switch (state)
        {
            case PetState.Walking:
                yield return StartCoroutine(WalkState());
                break;
            case PetState.Sleeping:
                yield return StartCoroutine(StaticState(sleepSprite, sleepDurationRange));
                break;
            case PetState.Idling:
                yield return StartCoroutine(StaticState(idleSprite, idleDurationRange));
                break;
        }
    }

    // ── 各狀態協程 ──────────────────────────────────────────────────────────

    private IEnumerator WalkState()
    {
        animator.enabled = true;
        animator.Play("walk");

        Vector3 target     = GetRandomPointInBounds();
        float   elapsed    = 0f;
        float   maxDur     = Random.Range(walkDurationRange.x, walkDurationRange.y);

        while (elapsed < maxDur && !IsBusy)
        {
            elapsed += Time.deltaTime;

            Vector3 dir = target - transform.position;
            if (dir.magnitude < 0.05f)
            {
                target = GetRandomPointInBounds();
            }
            else
            {
                spriteRenderer.flipX = dir.x < 0;
                transform.position  += dir.normalized * moveSpeed * Time.deltaTime;
            }

            yield return null;
        }
    }

    private IEnumerator StaticState(Sprite sprite, Vector2 durationRange)
    {
        animator.enabled = false;
        if (sprite != null) spriteRenderer.sprite = sprite;

        float duration = Random.Range(durationRange.x, durationRange.y);
        float elapsed  = 0f;

        while (elapsed < duration && !IsBusy)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Animator 的重新啟用交由 WalkState 或進食/搓澡的恢復流程負責，
        // 此處不啟用以避免與外部動畫控制衝突。
    }

    // ── 工具 ────────────────────────────────────────────────────────────────

    private Vector3 GetRandomPointInBounds()
    {
        float x = Random.Range(boundsCenter.x - boundsSize.x * 0.5f,
                               boundsCenter.x + boundsSize.x * 0.5f);
        float y = Random.Range(boundsCenter.y - boundsSize.y * 0.5f,
                               boundsCenter.y + boundsSize.y * 0.5f);
        return new Vector3(x, y, transform.position.z);
    }

    void OnDrawGizmos()
    {
        Vector3 center = new Vector3(boundsCenter.x, boundsCenter.y, 0f);
        Vector3 size   = new Vector3(boundsSize.x,   boundsSize.y,   0f);

        Gizmos.color = new Color(0.2f, 1f, 0.45f, 0.12f);
        Gizmos.DrawCube(center, size);

        Gizmos.color = new Color(0.2f, 1f, 0.45f, 0.85f);
        Gizmos.DrawWireCube(center, size);
    }
}
