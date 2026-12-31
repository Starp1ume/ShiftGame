using UnityEngine;

/// <summary>
/// 新版的存档和设置，存在 PlayerPrefs 里。每个检查点自动保存。
/// </summary>
public static class SaveData
{
    private const string SceneKey = "v2.scene", PointKey = "v2.checkpoint", PhaseKey = "v2.phase", AssistKey = "v2.assist";

    private static string pendingCheckpoint;
    private static WorldPhase pendingPhase;

    public static string Scene => PlayerPrefs.GetString(SceneKey, "");
    public static bool HasSave => Scene != "";

    /// <summary>辅助模式：伪人速度 80%，现形预警时间 1.5 倍。</summary>
    public static bool Assist
    {
        get => PlayerPrefs.GetInt(AssistKey, 0) == 1;
        set { PlayerPrefs.SetInt(AssistKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static void Store(string scene, string checkpoint, WorldPhase phase)
    {
        PlayerPrefs.SetString(SceneKey, scene);
        PlayerPrefs.SetString(PointKey, checkpoint);
        PlayerPrefs.SetInt(PhaseKey, (int)phase);
        PlayerPrefs.Save();
    }

    /// <summary>进入新关卡时更新存档；还在同一关则保留检查点。</summary>
    public static void Enter(string scene)
    {
        if (Scene != scene) Store(scene, "", WorldPhase.Cold);
    }

    public static void PrepareContinue()
    {
        pendingCheckpoint = PlayerPrefs.GetString(PointKey, "");
        pendingPhase = (WorldPhase)PlayerPrefs.GetInt(PhaseKey, 0);
    }

    public static string TakePendingCheckpoint(out WorldPhase phase)
    {
        string result = pendingCheckpoint;
        phase = pendingPhase;
        pendingCheckpoint = null;
        return result;
    }
}
