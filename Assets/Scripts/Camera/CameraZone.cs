using UnityEngine;

/// <summary>
/// 定格画面：主角在区域里时镜头略微拉远或移开，离开后恢复。
/// </summary>
public class CameraZone : MonoBehaviour
{
    [SerializeField] private CameraFollow follow;
    [SerializeField] private float size = 6.5f; // 画面高度的一半，新版平时是 3.75
    [SerializeField] private Vector2 offset;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerController>(out _)) follow.SetView(size, offset);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerController>(out _)) follow.ResetView();
    }
}
