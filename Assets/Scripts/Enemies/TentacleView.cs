using UnityEngine;

/// <summary>
/// 垂丝贴地伸出的触手：用一节 1 格长的图块拼到当前长度，最前面放触手尖。
/// </summary>
public class TentacleView : MonoBehaviour
{
    [SerializeField] private Mimic owner;
    [SerializeField] private Sprite[] segments;
    [SerializeField] private Sprite tip;
    [SerializeField] private SpriteRenderer template;

    private SpriteRenderer[] pieces;

    private void Awake()
    {
        pieces = new SpriteRenderer[Mathf.CeilToInt(owner.Spec.strikeRange) + 1];
        for (int i = 0; i < pieces.Length; i++)
        {
            pieces[i] = i == 0 ? template : Instantiate(template, transform);
            pieces[i].enabled = false;
        }
    }

    private void LateUpdate()
    {
        MimicMemory m = owner.Memory;
        for (int i = 0; i < pieces.Length; i++)
        {
            // 从尖端往回排，靠身体的那一节藏在身体后面。
            float front = m.reach - i;
            pieces[i].enabled = m.reach > 0f && front > 0f;
            if (!pieces[i].enabled) continue;
            pieces[i].sprite = i == 0 ? tip : segments[i % segments.Length];
            pieces[i].flipX = m.facing < 0;
            // 最后一节压短到身体为止，不从背后露出来。
            float length = Mathf.Min(1f, front);
            pieces[i].transform.localScale = new Vector3(length, 1f, 1f);
            pieces[i].transform.position = new Vector3(owner.Shown.x + m.facing * (front - 0.5f * length), owner.Shown.y, 0f);
        }
    }
}
