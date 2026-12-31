using System.Collections;
using UnityEngine;

/// <summary>2-3 结尾：抓住电缆自动滑到医院门口，然后进入下一关。</summary>
public class Zipline : MonoBehaviour
{
    [SerializeField] private Transform end;
    [SerializeField] private float speed = 9f;
    [SerializeField] private LevelExit exit;

    private bool riding;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (riding || !other.TryGetComponent(out PlayerController player)) return;
        riding = true;
        StartCoroutine(Ride(player));
    }

    private IEnumerator Ride(PlayerController player)
    {
        player.ControlLocked = true;
        player.Body.simulated = false;
        Vector3 from = player.transform.position, to = end.position;
        float length = Vector3.Distance(from, to);
        for (float done = 0f; done < length; done += speed * Time.deltaTime)
        {
            player.transform.position = Vector3.Lerp(from, to, done / length);
            yield return null;
        }
        exit.Leave();
    }
}
