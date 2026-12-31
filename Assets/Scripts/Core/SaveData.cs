using UnityEngine;

/// <summary>
/// 新版的存档和设置，存在 PlayerPrefs 里。每个检查点自动保存。
/// </summary>
public static class SaveData
{
    private const string SceneKey = "v2.scene", PointKey = "v2.checkpoint", PhaseKey = "v2.phase", AssistKey = "v2.assist", CodexKey = "v2.codex", VisitKey = "v2.visited.";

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
        Visit(scene);
        if (Scene != scene) Store(scene, "", WorldPhase.Cold);
    }

    /// <summary>到过的关卡和图鉴单独记，重新开始游戏时保留。</summary>
    public static bool HasVisited(string scene) => PlayerPrefs.GetInt(VisitKey + scene, 0) == 1;

    public static void Visit(string scene) => PlayerPrefs.SetInt(VisitKey + scene, 1);

    public static bool HasMet(MimicKind kind) => (PlayerPrefs.GetInt(CodexKey, 0) & 1 << (int)kind) != 0;

    /// <summary>记进图鉴。第一次见到时返回 true。</summary>
    public static bool Meet(MimicKind kind)
    {
        if (HasMet(kind)) return false;
        PlayerPrefs.SetInt(CodexKey, PlayerPrefs.GetInt(CodexKey, 0) | 1 << (int)kind);
        PlayerPrefs.Save();
        return true;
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
