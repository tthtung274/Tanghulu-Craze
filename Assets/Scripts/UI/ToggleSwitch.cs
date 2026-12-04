
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;

public class ToggleSwitch : MonoBehaviour, IPointerClickHandler
{
    [Header("References")]
    public RectTransform handle;
    public Image background;

    [Header("Sprites")]
    public Sprite onSprite;
    public Sprite offSprite;

    [Header("Animation")]
    public float slideSpeed = 10f;

    [Header("Events")]
    public UnityEvent<bool> OnValueChanged = new UnityEvent<bool>();

    private bool isOn = true;

    private float onX;
    private float offX;
    private float targetX;

    private bool initialized = false;

    public bool IsOn => isOn;

    private void Awake()
    {
        if (handle == null)
        {
            Debug.LogError("ToggleSwitch: Handle missing!", this);
            enabled = false;
            return;
        }

        // Lưu vị trí ON/OFF
        onX = Mathf.Abs(handle.anchoredPosition.x);
        offX = -onX;

        initialized = true;

        // Đồng bộ trạng thái ban đầu
        UpdateVisual(true);
    }

    private void Update()
    {
        if (!initialized || handle == null)
            return;

        Vector2 pos = handle.anchoredPosition;

        pos.x = Mathf.Lerp(
            pos.x,
            targetX,
            Mathf.Clamp01(slideSpeed * Time.unscaledDeltaTime)
        );

        handle.anchoredPosition = pos;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        SetIsOn(!isOn, true, true);
    }

    public void SetIsOn(
        bool value,
        bool notify = true,
        bool animate = false)
    {
        isOn = value;

        UpdateVisual(!animate);

        if (notify)
            OnValueChanged.Invoke(isOn);
    }

    private void UpdateVisual(bool instant)
    {
        if (!initialized || handle == null)
            return;

        targetX = isOn ? onX : offX;

        if (background != null)
            background.sprite = isOn ? onSprite : offSprite;

        // Cập nhật ngay vị trí, không chờ mở Popup
        if (instant)
        {
            Vector2 pos = handle.anchoredPosition;
            pos.x = targetX;
            handle.anchoredPosition = pos;
        }
    }
}
