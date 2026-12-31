using UnityEngine;

/// <summary>
/// 用代码加音源。旧场景里的音源是手动摆的，新版的音源都从这里建，参数一致。
/// </summary>
public static class Sound
{
    /// <summary>加一个音源。inWorld 为真时离得远就听不到；镜头在 z = -10，所以从 12 格开始衰减。</summary>
    public static AudioSource Add(GameObject host, AudioClip clip, bool loop, float volume, bool inWorld = false)
    {
        var source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.loop = loop;
        source.volume = volume;
        source.dopplerLevel = 0f;
        source.spatialBlend = inWorld ? 1f : 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 11f;
        source.maxDistance = 20f;
        return source;
    }

    public static AudioClip Pick(AudioClip[] clips, ref int last)
    {
        if (clips.Length == 0) return null;
        // 不连续播同一个变体
        int next = Random.Range(0, clips.Length);
        if (next == last) next = (next + 1) % clips.Length;
        last = next;
        return clips[next];
    }
}
