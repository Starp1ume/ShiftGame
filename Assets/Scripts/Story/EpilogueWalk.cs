using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 尾声：只能向前走，步子越来越慢。每按一次 Shift，暖色世界就更淡一些，最后一次什么也没有发生。
/// 走到 endX 停下，画面慢慢变白，回到结束页。
/// </summary>
public class EpilogueWalk : MonoBehaviour
{
    [SerializeField] private float startX = 10f, endX = 98f;
    [SerializeField] private float slowest = 0.4f;
    [SerializeField] private LevelExit exit;

    private static readonly float[] Memories = { 0.6f, 0.4f, 0.25f, 0.12f, 0f };
    private PlayerController player;
    private int shifts;
    private bool ending;

    private void Start()
    {
        player = GameManager.Current.Player;
        player.ShiftEnabled = false;
        player.JumpEnabled = false;
    }

    private void Update()
    {
        float x = player.transform.position.x;
        player.SpeedScale = Mathf.Lerp(0.7f, slowest, Mathf.InverseLerp(startX, endX, x));

        if (!ending && Time.timeScale > 0f && Keyboard.current != null && Keyboard.current.shiftKey.wasPressedThisFrame)
        {
            float strength = Memories[Mathf.Min(shifts++, Memories.Length - 1)];
            if (strength > 0f) StoryUI.Current.Flash(new Color(1f, 0.85f, 0.6f, strength), 0.5f);
        }
        if (!ending && x >= endX) StartCoroutine(End());
    }

    private IEnumerator End()
    {
        ending = true;
        player.ControlLocked = true;
        if (player.TryGetComponent(out PlayerAnimatorV2 view)) view.PlayOnce("CheckWrist", false);
        yield return new WaitForSeconds(2.5f);
        StoryUI.Current.Cover(Color.white, 0.4f);
        yield return new WaitForSeconds(3.5f);
        exit.Leave();
    }
}
