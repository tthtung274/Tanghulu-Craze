using UnityEngine;

// HardLock là chướng ngại vật cố định, không có quảng cáo hoặc cơ chế mở khóa.
public class HardLockController : MonoBehaviour
{
    [Header("Lock Sprite")]
    public SpriteRenderer lockSprite;

    public bool IsLocked() => true;

    private void Awake()
    {
        if (lockSprite == null)
            lockSprite = GetComponentInChildren<SpriteRenderer>(true);
    }
}
