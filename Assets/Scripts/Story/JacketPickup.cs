using UnityEngine;

/// <summary>1-1：穿上地上的夹克。</summary>
[RequireComponent(typeof(Interactable))]
public class JacketPickup : MonoBehaviour
{
    private void Awake() => GetComponent<Interactable>().Used += PutOn;

    private void PutOn()
    {
        FindAnyObjectByType<PlayerAnimatorV2>().PutOnJacket();
        gameObject.SetActive(false);
    }
}
