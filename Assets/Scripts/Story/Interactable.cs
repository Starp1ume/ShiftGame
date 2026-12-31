using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 按 E 互动的东西。填了 clue 就打开线索纸，再按一次 E 收起。
/// </summary>
public class Interactable : MonoBehaviour
{
    [SerializeField] private string prompt = "E  查看";
    [SerializeField, TextArea] private string clue;
    [SerializeField] private string playerAction = "Inspect"; // 主角播放的动作
    [SerializeField] private bool once;

    private PlayerController player;
    private bool used, reading;

    public event Action Used;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (used || !other.TryGetComponent(out PlayerController entered)) return;
        player = entered;
        StoryUI.Current.ShowPrompt(prompt, transform);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.TryGetComponent<PlayerController>(out _)) return;
        Leave();
    }

    private void OnDisable() => Leave();

    private void Update()
    {
        if (!player || Time.timeScale == 0f || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
        if (reading) StopReading();
        else if (!player.ControlLocked && player.IsOnGround) Use();
    }

    private void Use()
    {
        if (player.TryGetComponent(out PlayerAnimatorV2 view)) view.PlayOnce(playerAction);
        if (player.TryGetComponent(out PlayerAudio voice)) voice.PlayInteract();
        Used?.Invoke();
        if (!string.IsNullOrEmpty(clue))
        {
            reading = true;
            player.ControlLocked = true;
            StoryUI.Current.ShowClue(clue);
        }
        if (once)
        {
            used = true;
            StoryUI.Current.HidePrompt(transform);
            if (!reading) player = null;
        }
    }

    /// <summary>重生后机关复原，可以再用一次。</summary>
    public void ResetUse() => used = false;

    private void StopReading()
    {
        reading = false;
        player.ControlLocked = false;
        if (StoryUI.Current) StoryUI.Current.HideClue();
    }

    private void Leave()
    {
        if (reading) StopReading();
        player = null;
        if (StoryUI.Current) StoryUI.Current.HidePrompt(transform);
    }
}
