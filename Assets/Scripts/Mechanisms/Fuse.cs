using UnityEngine;

/// <summary>暖色世界里完好的保险丝，按 E 抱起来。</summary>
[RequireComponent(typeof(Interactable))]
public class Fuse : MonoBehaviour
{
    [SerializeField] private SpriteRenderer view;
    [SerializeField] private AudioClip pickUpSound;

    private Interactable interactable;
    private GameManager manager;

    private void Awake()
    {
        interactable = GetComponent<Interactable>();
        interactable.Used += PickUp;
    }

    private void Start()
    {
        manager = GameManager.Current;
        manager.OnPlayerRespawned += ResetState;
    }

    private void OnDestroy()
    {
        if (manager) manager.OnPlayerRespawned -= ResetState;
    }

    private void PickUp()
    {
        manager.Player.GetComponent<FuseCarrier>().PickUp();
        view.enabled = false;
        manager.PlayClip(pickUpSound);
    }

    private void ResetState()
    {
        interactable.ResetUse();
        view.enabled = true;
    }
}
