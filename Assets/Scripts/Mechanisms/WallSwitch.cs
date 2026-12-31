using UnityEngine;

/// <summary>按 E 的开关：每按一次，把连着的门和灯都变成相反的状态。</summary>
[RequireComponent(typeof(Interactable))]
public class WallSwitch : MonoBehaviour
{
    [SerializeField] private MechDoor[] doors;
    [SerializeField] private UVLamp[] lamps;
    [SerializeField] private SpriteRenderer view;
    [SerializeField] private Sprite off, on;
    [SerializeField] private AudioClip sound;

    private Interactable interactable;
    private GameManager manager;
    private bool pressed;

    private void Awake()
    {
        interactable = GetComponent<Interactable>();
        interactable.Used += Flip;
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

    private void Flip()
    {
        foreach (MechDoor door in doors) door.Toggle();
        foreach (UVLamp lamp in lamps) lamp.Toggle();
        Show(!pressed);
        manager.PlayClip(sound);
    }

    private void ResetState()
    {
        interactable.ResetUse();
        Show(false);
    }

    private void Show(bool value)
    {
        pressed = value;
        if (view) view.sprite = value ? on : off;
    }
}
