using UnityEngine;

// Attach automatically to TrayFood or PlateFood containers at runtime.
public class IceCell : MonoBehaviour
{
    public int Layers { get; private set; }
    public bool IsFrozen => Layers > 0;
    private GameObject iceTop;
    private GameObject iceBottom;

    private void Awake()
    {
        Transform a = transform.Find("Tanghulu_Ice_top");
        Transform b = transform.Find("Tanghulu_Ice_bottom");
        iceTop = a != null ? a.gameObject : null;
        iceBottom = b != null ? b.gameObject : null;
    }

    public void SetLayers(int layers)
    {
        Layers = Mathf.Clamp(layers, 0, 2);
        // When both layers are present, draw both. First match removes top.
        if (iceTop != null) iceTop.SetActive(Layers == 2);
        if (iceBottom != null) iceBottom.SetActive(Layers >= 1);
        if (Layers > 0 && (iceTop == null || iceBottom == null))
            Debug.LogWarning($"[Ice] Missing Tanghulu_Ice_top/bottom on {name}", this);
    }

    public void BreakOneLayer() { if (Layers > 0) SetLayers(Layers - 1); }

    public static IceCell Ensure(Transform foodContainer)
    {
        if (foodContainer == null) return null;
        IceCell cell = foodContainer.GetComponent<IceCell>();
        if (cell == null) cell = foodContainer.gameObject.AddComponent<IceCell>();
        return cell;
    }
}
