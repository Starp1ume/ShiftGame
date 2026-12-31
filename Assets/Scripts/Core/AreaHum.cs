using UnityEngine;

/// <summary>
/// 主角走进触发区就淡入一段循环声，离开就淡出。用于铅板区的低鸣。
/// </summary>
public class AreaHum : MonoBehaviour
{
    [SerializeField] private AudioClip hum;
    [SerializeField] private float volume = 0.8f;

    private AudioSource source;
    private bool inside;

    private void Awake() => source = Sound.Add(gameObject, hum, true, 0f);

    private void OnTriggerEnter2D(Collider2D other) => inside |= other.TryGetComponent<PlayerController>(out _);

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerController>(out _)) inside = false;
    }

    private void Update()
    {
        source.volume = Mathf.MoveTowards(source.volume, inside ? volume : 0f, Time.deltaTime * 2f);
        if (source.volume > 0f == source.isPlaying) return;
        if (source.volume > 0f) source.Play();
        else source.Stop();
    }
}
