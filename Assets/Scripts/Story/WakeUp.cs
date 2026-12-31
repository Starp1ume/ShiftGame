using System.Collections;
using UnityEngine;

/// <summary>
/// 1-1 开头：接着开场动画，镜头从近处拉开，主角起身后才能操作。从选关进来或继续游戏时不播。
/// </summary>
public class WakeUp : MonoBehaviour
{
    public static bool Wanted; // 刚看完或跳过开场动画

    [SerializeField] private CameraFollow follow;
    [SerializeField] private float closeSize = 2.6f, seconds = 2f;

    private void Start()
    {
        if (Wanted) StartCoroutine(Play());
        Wanted = false;
    }

    private IEnumerator Play()
    {
        PlayerController player = GameManager.Current.Player;
        player.ControlLocked = true;
        follow.SetView(closeSize, new Vector2(0f, -0.6f));
        follow.Snap();
        player.GetComponent<PlayerAnimatorV2>().PlayOnce("WakeUp", false);
        yield return new WaitForSeconds(seconds * 0.5f);
        follow.ResetView();
        yield return new WaitForSeconds(seconds * 0.5f);
        player.ControlLocked = false;
    }
}
