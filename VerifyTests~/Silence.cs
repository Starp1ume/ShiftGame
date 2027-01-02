using UnityEngine; using UnityEngine.SceneManagement;

/// <summary>
/// 跑测试时静音：只要测试脚本在工程里，进入播放模式就把所有声源设成 mute。
/// 只改声源的 mute 和 AudioListener.volume，不碰游戏的音量设置、存档和系统音量，所以检查音乐音量的测试照样有效。
/// 音乐和配音不受 AudioListener.volume 影响（ignoreListenerVolume），只调 AudioListener 不够。
/// </summary>
[DefaultExecutionOrder(32000)]
public class Silence : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Begin()
    {
        DontDestroyOnLoad(new GameObject("TestSilence", typeof(Silence)));
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        Mute();
    }

    private static void OnScene(Scene scene, LoadSceneMode mode) => Mute();
    private void Update() => Mute();
    private void LateUpdate() => Mute();

    private static void Mute()
    {
        AudioListener.volume = 0f;
        foreach (AudioSource source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)) source.mute = true;
    }

    /// <summary>此刻实际输出的最大音量，静音时是 0。</summary>
    public static float Peak()
    {
        float peak = 0f; var data = new float[1024];
        for (int channel = 0; channel < 2; channel++)
        {
            AudioListener.GetOutputData(data, channel);
            foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
        }
        return peak;
    }
}
