using System.Collections.Generic;
using UnityEngine;

/// <summary>开裂的墙，只有膨胀者砸地才能震碎。逻辑放在两个世界之外，墙体在冷色世界里。</summary>
public class WeakWall : MonoBehaviour
{
    private static readonly List<WeakWall> All = new List<WeakWall>();

    [SerializeField] private float width = 1f; // 从物体位置向右
    [SerializeField] private GameObject wall;
    [SerializeField] private AudioClip breakSound;

    private GameManager manager;

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    private void Start()
    {
        manager = GameManager.Current;
        manager.OnPlayerRespawned += Rebuild;
    }

    private void OnDestroy()
    {
        if (manager) manager.OnPlayerRespawned -= Rebuild;
    }

    public static void Shake(float left, float right)
    {
        foreach (WeakWall target in All)
        {
            float x = target.transform.position.x;
            if (!target.wall.activeInHierarchy || x + target.width <= left || x >= right) continue;
            target.wall.SetActive(false);
            target.manager.PlayClip(target.breakSound);
        }
    }

    private void Rebuild() => wall.SetActive(true);
}
