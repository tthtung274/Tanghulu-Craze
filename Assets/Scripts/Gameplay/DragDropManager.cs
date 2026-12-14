using UnityEngine;
using UnityEngine.UI;

public class DragDropManager : MonoBehaviour
{
    private Camera cam;
    private TrayFoodSlot currentSlot;
    private Vector3 startPosition;
    private Vector3 offset;
    private bool isDragging;
    private bool isClick;
    private float clickTimer;
    private SpriteRenderer spriteRenderer;
    private int originalSortingOrder;
    [Header("Snap")] public float snapRadius = 1.2f;
    [Header("Click & Drag Settings")] public float clickThreshold = 0.1f;
    public float selectedScale = 1.2f;
    private Vector3 originalScale;
    [Header("Popup Panel")] public string popupPanelName = "PausePopup";
    private GameObject popupPanel;
    public BoxCollider2D targetCollider;
    private static DragDropManager currentSelectedItem;
    private const int DRAGGING_SORTING_ORDER = 1000;

    private void Awake()
    {
        cam = Camera.main;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) originalSortingOrder = spriteRenderer.sortingOrder;
        originalScale = transform.localScale;
        FindPopupPanel();
    }
    private void FindPopupPanel()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            popupPanel = canvas.transform.Find(popupPanelName)?.gameObject;
            if (popupPanel == null)
                foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
                    if (t.name == popupPanelName) { popupPanel = t.gameObject; break; }
        }
        if (popupPanel == null) popupPanel = GameObject.Find(popupPanelName);
    }
    private void Update()
    {
        if (popupPanel == null && !string.IsNullOrEmpty(popupPanelName)) FindPopupPanel();
        if (targetCollider != null && popupPanel != null)
            targetCollider.enabled = !popupPanel.activeSelf;
    }
    private bool Frozen(TrayFoodSlot slot)
    {
        if (slot == null) return false;
        IceCell ice = slot.GetComponent<IceCell>();
        return ice != null && ice.IsFrozen;
    }
    private void OnMouseDown()
    {
        BoosterManager booster = FindObjectOfType<BoosterManager>();
        if (booster != null && booster.IsTargeting) return;
        if (IsBlockedByFoodLock()) return;
        if (popupPanel != null && popupPanel.activeSelf) return;
        if (currentSelectedItem != null && currentSelectedItem != this) currentSelectedItem.ResetSelection();
        currentSlot = GetComponent<TrayFoodSlot>();
        if (currentSlot == null || currentSlot.IsEmpty() || Frozen(currentSlot)) { currentSlot = null; return; }
        startPosition = transform.position;
        offset = transform.position - GetMouseWorldPosition();
        isDragging = false; isClick = true; clickTimer = 0f;
        transform.localScale = originalScale * selectedScale;
        if (spriteRenderer != null) spriteRenderer.sortingOrder = DRAGGING_SORTING_ORDER;
        currentSelectedItem = this;
    }
    private void OnMouseDrag()
    {
        if (popupPanel != null && popupPanel.activeSelf) return;
        if (currentSlot == null || Frozen(currentSlot)) return;
        clickTimer += Time.deltaTime;
        if (clickTimer >= clickThreshold && !isDragging) { isDragging = true; isClick = false; }
        if (isDragging)
        {
            transform.position = GetMouseWorldPosition() + offset;
            if (spriteRenderer != null) spriteRenderer.sortingOrder = DRAGGING_SORTING_ORDER;
        }
    }
    private void OnMouseUp()
    {
        if (currentSlot == null) return;
        if (popupPanel != null && popupPanel.activeSelf) { ReturnBack(); ResetDragState(); return; }
        if (isDragging)
        {
            TrayFoodSlot target = FindNearestValidSlot();
            if (target == null) ReturnBack(); else MoveToTarget(target);
        }
        else if (isClick && spriteRenderer != null)
            spriteRenderer.sortingOrder = DRAGGING_SORTING_ORDER;
        ResetDragState();
    }
    private TrayFoodSlot FindNearestValidSlot()
    {
        TrayFoodSlot nearest = null;
        float distanceMin = float.MaxValue;
        foreach (TrayFoodSlot slot in FindObjectsOfType<TrayFoodSlot>())
        {
            if (slot == currentSlot || !slot.IsEmpty() || Frozen(slot) || IsTrayLocked(slot.GetTray())) continue;
            float d = Vector2.Distance(transform.position, slot.transform.position);
            if (d <= snapRadius && d < distanceMin) { nearest = slot; distanceMin = d; }
        }
        return nearest;
    }
    private bool IsTrayLocked(TrayManager tray)
    {
        if (tray == null) return true;
        foreach (FoodLockController f in tray.GetComponentsInChildren<FoodLockController>(true))
            if (f != null && f.IsLocked()) return true;
        foreach (HardLockController h in tray.GetComponentsInChildren<HardLockController>(true))
            if (h != null && h.gameObject.activeInHierarchy && h.IsLocked()) return true;
        return false;
    }
    private void MoveToTarget(TrayFoodSlot target)
    {
        if (Frozen(currentSlot) || Frozen(target) || IsTrayLocked(currentSlot.GetTray()) || IsTrayLocked(target.GetTray()))
        { ReturnBack(); return; }
        Sprite moving = currentSlot.GetSprite();
        currentSlot.SetSprite(null);
        target.SetSprite(moving);
        TrayManager source = currentSlot.GetTray();
        TrayManager dest = target.GetTray();
        if (source != null) source.CheckTrayState();
        if (dest != null && dest != source) dest.CheckTrayState();
        transform.position = startPosition; ResetSortingOrder(); ResetScale();
    }
    private void ReturnBack() { transform.position = startPosition; ResetSortingOrder(); ResetScale(); }
    private void ResetSortingOrder() { if (spriteRenderer != null) spriteRenderer.sortingOrder = originalSortingOrder; }
    private void ResetScale() { transform.localScale = originalScale; }
    private void ResetDragState() { isDragging = false; isClick = false; clickTimer = 0; currentSlot = null; }
    private Vector3 GetMouseWorldPosition()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return Vector3.zero;
        Vector3 p = Input.mousePosition;
        p.z = Mathf.Abs(cam.transform.position.z);
        Vector3 v = cam.ScreenToWorldPoint(p); v.z = 0;
        return v;
    }
    public void ResetToOriginalPosition()
    {
        if (currentSlot != null) { startPosition = currentSlot.transform.position; transform.position = startPosition; }
        ResetSortingOrder(); ResetScale(); ResetDragState();
    }
    private void ResetSelection()
    {
        ResetScale(); ResetSortingOrder();
        if (currentSelectedItem == this) currentSelectedItem = null;
    }
    private void OnDestroy() { if (currentSelectedItem == this) currentSelectedItem = null; }
    private bool IsBlockedByFoodLock()
    {
        Vector2 pos = GetMouseWorldPosition();
        bool clickedItem = false, clickedLock = false;
        foreach (Collider2D hit in Physics2D.OverlapPointAll(pos))
        {
            if (hit == null) continue;
            if (hit.gameObject.layer == LayerMask.NameToLayer("FoodLock") ||
                hit.gameObject.layer == LayerMask.NameToLayer("HardLock")) clickedLock = true;
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) clickedItem = true;
        }
        return (clickedLock && clickedItem) || IsTrayLocked(GetComponent<TrayFoodSlot>()?.GetTray());
    }
}
