using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 一章的双世界音乐和环境声。暖、冷两轨同时播放，切换世界只交叉淡化音量，所以总在同一拍上。
/// 进入同一章的下一关时接着放，进入别的章节或菜单时淡出。
/// </summary>
public class WorldAudio : MonoBehaviour
{
    [SerializeField] private AudioClip warmMusic, coldMusic, warmAmbience, coldAmbience;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.7f, ambienceVolume = 0.8f;

    private const float SwitchSeconds = 0.35f, StartSeconds = 2f, StopSeconds = 1.5f;

    private static WorldAudio current;

    private AudioSource[] warm, cold;
    private float blend; // 0 冷，1 暖
    private float level; // 整体音量，用于开始和结束时淡入淡出
    private bool wantedHere, stopping;

    private void Awake()
    {
        if (current && !current.stopping && current.SameAs(this))
        {
            current.wantedHere = true;
            enabled = false;
            Destroy(gameObject);
            return;
        }

        if (current) current.stopping = true;
        current = this;
        wantedHere = true;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        double start = AudioSettings.dspTime + 0.1;
        warm = new[] { Begin(warmMusic, start), Begin(warmAmbience, start) };
        cold = new[] { Begin(coldMusic, start), Begin(coldAmbience, start) };
        warm[0].ignoreListenerVolume = cold[0].ignoreListenerVolume = true; // 音乐有自己的音量
        blend = Goal();
        SceneManager.sceneLoaded += OnSceneLoaded;
        Apply();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (current == this) current = null;
    }

    // 新场景里物体的 Awake 先跑完才到这里，所以没人认领就说明这一章结束了。
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!wantedHere) stopping = true;
        wantedHere = false;
    }

    private void Update()
    {
        blend = Mathf.MoveTowards(blend, Goal(), Time.unscaledDeltaTime / SwitchSeconds);
        level = Mathf.MoveTowards(level, stopping ? 0f : 1f, Time.unscaledDeltaTime / (stopping ? StopSeconds : StartSeconds));
        Apply();
        if (stopping && level <= 0f) Destroy(gameObject);
    }

    private float Goal()
    {
        GameManager manager = GameManager.Current;
        if (!manager || !manager.Phase) return blend;
        return manager.Phase.CurrentPhase == WorldPhase.Warm ? 1f : 0f;
    }

    private void Apply()
    {
        // 等功率淡化，中途听起来不会变小声
        float warmGain = Mathf.Sin(blend * Mathf.PI * 0.5f) * level, coldGain = Mathf.Cos(blend * Mathf.PI * 0.5f) * level;
        SetVolumes(warm, warmGain);
        SetVolumes(cold, coldGain);
    }

    private void SetVolumes(AudioSource[] pair, float gain)
    {
        pair[0].volume = musicVolume * gain * GameSettings.Music;
        pair[1].volume = ambienceVolume * gain;
    }

    private AudioSource Begin(AudioClip clip, double start)
    {
        AudioSource source = Sound.Add(gameObject, clip, true, 0f);
        if (clip) source.PlayScheduled(start);
        return source;
    }

    private bool SameAs(WorldAudio other) =>
        warmMusic == other.warmMusic && coldMusic == other.coldMusic && warmAmbience == other.warmAmbience && coldAmbience == other.coldAmbience;
}
