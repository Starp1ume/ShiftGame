using System;
using UnityEngine;

/// <summary>
/// 主角走进来就依次播放字幕（有配音时一起播放），每次进关卡只触发一次。
/// </summary>
public class StoryTrigger : MonoBehaviour
{
    [Serializable]
    public struct Line
    {
        [TextArea] public string text;
        public float seconds;
        public AudioClip voice; // Assets/Audio/V2/Voice，没有就只显示字幕
    }

    private enum World { Any, WarmOnly, ColdOnly }

    [SerializeField] private Line[] lines;
    [SerializeField] private bool asHint; // 显示在画面上方，用于操作提示
    [SerializeField] private World world;

    private int next = -1;
    private float wait;

    private void OnTriggerStay2D(Collider2D other)
    {
        if (next >= 0 || !other.TryGetComponent(out PlayerController player)) return;
        if (asHint && player.ControlLocked) return; // 剧情动作结束、能操作了再提示
        WorldPhase phase = GameManager.Current.Phase.CurrentPhase;
        if (world == World.WarmOnly && phase != WorldPhase.Warm || world == World.ColdOnly && phase != WorldPhase.Cold) return;
        next = 0;
    }

    private void Update()
    {
        if (next < 0 || next >= lines.Length) return;
        wait -= Time.deltaTime;
        if (wait > 0f) return;

        Line line = lines[next++];
        wait = line.seconds;
        if (asHint) StoryUI.Current.ShowHint(line.text, line.seconds);
        else StoryUI.Current.Say(line.text, line.seconds, line.voice);
    }
}
