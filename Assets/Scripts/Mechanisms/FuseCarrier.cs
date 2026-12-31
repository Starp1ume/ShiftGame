using UnityEngine;

/// <summary>主角抱着的保险丝，挂在主角上。死亡后回到原位。</summary>
public class FuseCarrier : MonoBehaviour
{
    private GameManager manager;

    public bool IsCarrying { get; private set; }

    private void Start()
    {
        manager = GameManager.Current;
        manager.OnPlayerRespawned += Drop;
    }

    private void OnDestroy()
    {
        if (manager) manager.OnPlayerRespawned -= Drop;
    }

    public void PickUp() => IsCarrying = true;
    public void Drop() => IsCarrying = false;
}
