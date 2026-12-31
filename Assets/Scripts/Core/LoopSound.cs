using UnityEngine;

/// <summary>
/// 场景里一直响的小东西，走近才听得到，例如收音机。
/// </summary>
public class LoopSound : MonoBehaviour
{
    [SerializeField] private AudioClip clip;
    [SerializeField] private float volume = 0.6f;

    private void Start() => Sound.Add(gameObject, clip, true, volume, true).Play();
}
