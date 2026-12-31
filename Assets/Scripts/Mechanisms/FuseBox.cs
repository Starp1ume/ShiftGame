using UnityEngine;

/// <summary>冷色世界的配电柜：抱着保险丝按 E 装上，接通这一路，打开通往下一段的门。</summary>
[RequireComponent(typeof(Interactable))]
public class FuseBox : MonoBehaviour
{
    [SerializeField] private MechDoor[] doors;
    [SerializeField] private SpriteRenderer view, indicator;
    [SerializeField] private Sprite empty, filled, red, green;
    [SerializeField] private AudioClip insertSound, circuitSound;

    private GameManager manager;
    private bool installed;

    private void Awake() => GetComponent<Interactable>().Used += Insert;

    private void Start()
    {
        manager = GameManager.Current;
        manager.OnPlayerRespawned += ResetState;
    }

    private void OnDestroy()
    {
        if (manager) manager.OnPlayerRespawned -= ResetState;
    }

    private void Insert()
    {
        if (installed) return;
        var carrier = manager.Player.GetComponent<FuseCarrier>();
        if (!carrier.IsCarrying)
        {
            StoryUI.Current.ShowHint("缺一根保险丝", 3f);
            return;
        }
        carrier.Drop();
        Show(true);
        foreach (MechDoor door in doors) door.SetOpen(true);
        manager.PlayClip(insertSound);
        manager.PlayClip(circuitSound);
    }

    private void ResetState() => Show(false);

    private void Show(bool value)
    {
        installed = value;
        view.sprite = value ? filled : empty;
        indicator.sprite = value ? green : red;
    }
}
