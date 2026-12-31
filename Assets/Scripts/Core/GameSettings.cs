using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 设置页里的选项，存在 PlayerPrefs 里，启动时应用。
/// 音效和环境声跟随 AudioListener 的音量；音乐和配音不受它影响，由播放它们的脚本各自乘上这里的值。
/// </summary>
public static class GameSettings
{
    public const int VolumeSteps = 10;

    private const string MusicKey = "v2.music", EffectsKey = "v2.effects", VoiceKey = "v2.voice", SyncKey = "v2.vsync", QualityKey = "v2.lowQuality";
    private const float LowScale = 0.67f; // 低画质时按这个比例渲染，再放大到屏幕

    private static Vector2Int size;

    public static float Music => MusicStep / (float)VolumeSteps;
    public static float Voice => VoiceStep / (float)VolumeSteps;

    public static int MusicStep
    {
        get => PlayerPrefs.GetInt(MusicKey, VolumeSteps);
        set => Store(MusicKey, Mathf.Clamp(value, 0, VolumeSteps));
    }

    public static int EffectsStep
    {
        get => PlayerPrefs.GetInt(EffectsKey, VolumeSteps);
        set => Store(EffectsKey, Mathf.Clamp(value, 0, VolumeSteps));
    }

    public static int VoiceStep
    {
        get => PlayerPrefs.GetInt(VoiceKey, VolumeSteps);
        set => Store(VoiceKey, Mathf.Clamp(value, 0, VolumeSteps));
    }

    public static bool Sync
    {
        get => PlayerPrefs.GetInt(SyncKey, 1) == 1;
        set => Store(SyncKey, value ? 1 : 0);
    }

    public static bool LowQuality
    {
        get => PlayerPrefs.GetInt(QualityKey, 0) == 1;
        set => Store(QualityKey, value ? 1 : 0);
    }

    // 分辨率和全屏由 Unity 自己记住
    public static bool FullScreen
    {
        get => Screen.fullScreenMode != FullScreenMode.Windowed;
        set => Screen.SetResolution(size.x, size.y, value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    public static string SizeLabel => size.x + " × " + size.y;

    /// <summary>换到上一个或下一个分辨率。</summary>
    public static void StepSize(int direction)
    {
        var sizes = new List<Vector2Int>();
        foreach (Resolution resolution in Screen.resolutions)
        {
            var next = new Vector2Int(resolution.width, resolution.height);
            if (!sizes.Contains(next)) sizes.Add(next);
        }
        if (sizes.Count == 0) return;
        int index = sizes.IndexOf(size);
        index = index < 0 ? sizes.Count - 1 : Mathf.Clamp(index + direction, 0, sizes.Count - 1);
        size = sizes[index];
        Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Begin()
    {
        size = new Vector2Int(Screen.width, Screen.height);
        Apply();
    }

    private static void Store(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
        Apply();
    }

    private static void Apply()
    {
        AudioListener.volume = EffectsStep / (float)VolumeSteps;
        QualitySettings.vSyncCount = Sync ? 1 : 0;
        // 编辑器里会改到工程里的渲染设置文件，所以只在打包后的游戏里生效
        if (!Application.isEditor && UniversalRenderPipeline.asset) UniversalRenderPipeline.asset.renderScale = LowQuality ? LowScale : 1f;
    }
}
