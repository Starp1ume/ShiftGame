using UnityEngine;

/// <summary>1-1：雾里站着的人，主角走近就不见了，再也不出现。</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class VanishingFigure : MonoBehaviour
{
    [SerializeField] private float distance = 9f;
    [SerializeField] private float fadeSeconds = 0.8f;

    private SpriteRenderer view;
    private bool leaving;

    private void Awake() => view = GetComponent<SpriteRenderer>();

    private void Update()
    {
        if (!leaving && Mathf.Abs(GameManager.Current.Player.Body.position.x - transform.position.x) < distance) leaving = true;
        if (!leaving) return;

        Color color = view.color;
        color.a -= Time.deltaTime / fadeSeconds;
        view.color = color;
        if (color.a <= 0f) gameObject.SetActive(false);
    }
}
