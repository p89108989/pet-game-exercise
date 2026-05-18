using UnityEngine;

/// <summary>
/// 滑鼠拖拽寵物：切換動畫、左右翻轉、顯示陰影。
/// 需求：GameObject 上須有 Collider2D；場景中需建立陰影子物件並指派給 shadowObject。
/// </summary>
public class PetDragController : MonoBehaviour
{
    [Header("Shadow")]
    [Tooltip("掛有 Shadow 貼圖的子物件")]
    [SerializeField] private GameObject shadowObject;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Camera mainCamera;

    private bool isDragging;

    /// <summary>供 PetBehaviorController 判斷是否正在被拖拽。</summary>
    public bool IsDragging => isDragging;
    private Vector3 dragOffset;
    private float previousX;

    void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        mainCamera = Camera.main;
    }

    void Start()
    {
        SetShadowActive(false);
    }

    void OnMouseDown()
    {
        isDragging = true;
        previousX = transform.position.x;
        dragOffset = transform.position - GetMouseWorldPos();

        animator.enabled = true;
        animator.Play("Drag");
        SetShadowActive(true);
    }

    void OnMouseDrag()
    {
        Vector3 targetPos = GetMouseWorldPos() + dragOffset;

        // 根據水平移動方向翻轉圖片
        float deltaX = targetPos.x - transform.position.x;
        if (Mathf.Abs(deltaX) > 0.001f)
            spriteRenderer.flipX = deltaX < 0;

        transform.position = targetPos;
    }

    void OnMouseUp()
    {
        isDragging = false;
        animator.enabled = true;
        animator.Play("walk");
        SetShadowActive(false);
    }

    private void SetShadowActive(bool active)
    {
        if (shadowObject != null)
            shadowObject.SetActive(active);
    }

    // 將螢幕座標轉為世界座標，保留物件原本的 Z 深度
    private Vector3 GetMouseWorldPos()
    {
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = mainCamera.WorldToScreenPoint(transform.position).z;
        return mainCamera.ScreenToWorldPoint(mousePos);
    }
}
