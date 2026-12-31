using System.Collections;
using UnityEngine;

/// <summary>
/// 1-1 断桥：第一次切换不由玩家控制。画面自己变暖 2 秒再变回来，之后才能按 Shift。
/// </summary>
public class ForcedShift : MonoBehaviour
{
    [SerializeField] private float warmSeconds = 2f;
    [SerializeField] private string hint = "Shift  切换世界";

    private bool started;

    private void Start() => GameManager.Current.Player.ShiftEnabled = false;

    private void FixedUpdate()
    {
        PlayerController player = GameManager.Current.Player;
        // 从后面的检查点继续时，直接视为已经学会。
        if (!started && player.Body.position.x > transform.position.x + 4f)
        {
            started = true;
            player.ShiftEnabled = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (started || !other.TryGetComponent(out PlayerController player)) return;
        started = true;
        StartCoroutine(Play(player));
    }

    private IEnumerator Play(PlayerController player)
    {
        PhaseManager phase = GameManager.Current.Phase;
        player.ControlLocked = true;
        yield return new WaitForSeconds(0.6f);
        phase.ForceWorld(WorldPhase.Warm);
        yield return new WaitForSeconds(warmSeconds);
        phase.ForceWorld(WorldPhase.Cold);
        yield return new WaitForSeconds(0.4f);
        player.ControlLocked = false;
        player.ShiftEnabled = true;
        StoryUI.Current.ShowHint(hint, 6f);
    }
}
