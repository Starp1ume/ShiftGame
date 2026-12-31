using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [SerializeField] private GameObject activeMark;
    [SerializeField] private GameObject inactiveMark;
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private AudioClip lightSound; // 第一次点亮时播放

    public Vector2 RespawnPosition => respawnPoint ? respawnPoint.position : transform.position;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent<PlayerController>(out _)) return;
        if (lightSound && !activeMark.activeSelf) GameManager.Current.PlayClip(lightSound);
        GameManager.Current.SaveCheckpoint(this);
    }

    public void ShowActive(bool active)
    {
        activeMark.SetActive(active);
        if (inactiveMark) inactiveMark.SetActive(!active);
    }
}
