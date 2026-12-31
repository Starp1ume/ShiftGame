using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 紫外灯。光锥会被墙和门挡住，转动的节奏从主角第一次走近时开始，重生后重新计。
/// </summary>
[DefaultExecutionOrder(-5)] // 先转好角度，再判断谁被照到
public class UVLamp : MonoBehaviour
{
    private static readonly List<UVLamp> All = new List<UVLamp>();
    private const int Rays = 24;

    [SerializeField] private bool startsOn = true;
    [SerializeField] private float startAngle = -90f; // 0 朝右，90 朝上
    [SerializeField] private float halfAngle = 25f, range = 7f;
    [SerializeField] private float swing, period; // 见 MechanismMath.LampAngle
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private SpriteRenderer view;
    [SerializeField] private Sprite off, on;
    [SerializeField] private AudioClip hum;
    [SerializeField] private Material beamMaterial;
    [SerializeField] private Color beam = new Color(0.56f, 0.42f, 1f, 0.32f);

    private bool isOn;
    private int ticks = -1;
    private float angle;
    private GameManager manager;
    private Mesh mesh;
    private AudioSource humSource;
    private MeshRenderer beamView;
    private readonly Vector3[] points = new Vector3[Rays + 2];
    private readonly Color[] colors = new Color[Rays + 2];

    private void OnEnable()
    {
        All.Add(this);
        if (isOn && hum) humSource.Play(); // 切换世界后重新出声
    }

    private void OnDisable() => All.Remove(this);

    private void Awake()
    {
        humSource = Sound.Add(gameObject, hum, true, 0.7f, true);
        BuildBeam();
        ResetState();
    }

    private void Start()
    {
        manager = GameManager.Current;
        manager.OnPlayerRespawned += ResetState;
    }

    private void OnDestroy()
    {
        if (manager) manager.OnPlayerRespawned -= ResetState;
        Destroy(mesh);
    }

    public void Toggle() => SetOn(!isOn);

    /// <summary>这个点是否被任何一盏灯照着。</summary>
    public static bool AnyLights(Vector2 point)
    {
        foreach (UVLamp lamp in All)
        {
            if (lamp.Lights(point)) return true;
        }
        return false;
    }

    private bool Lights(Vector2 point)
    {
        if (!isOn) return false;
        Vector2 origin = transform.position, offset = point - origin;
        if (!MechanismMath.InCone(offset.x, offset.y, angle, halfAngle, range)) return false;
        return offset.magnitude <= MechanismMath.LampRecess
            || !Physics2D.Linecast(origin + offset.normalized * MechanismMath.LampRecess, point, groundLayer);
    }

    private void FixedUpdate()
    {
        if (manager.IsDead) return;
        if (ticks >= 0) ticks++;
        else if (Mathf.Abs(manager.Player.Body.position.x - transform.position.x) < MechanismMath.WakeDistance) ticks = 0;
        angle = MechanismMath.LampAngle(startAngle, swing, period, Mathf.Max(0, ticks) * Time.fixedDeltaTime);
    }

    private void LateUpdate()
    {
        beamView.enabled = isOn && Mathf.Abs(manager.Player.transform.position.x - transform.position.x) < 30f;
        if (!beamView.enabled) return;
        view.transform.rotation = Quaternion.Euler(0f, 0f, angle + 90f);

        Vector2 origin = transform.position;
        points[0] = Vector3.zero;
        for (int i = 0; i <= Rays; i++)
        {
            float a = (angle - halfAngle + 2f * halfAngle * i / Rays) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            RaycastHit2D hit = Physics2D.Raycast(origin + direction * MechanismMath.LampRecess, direction, range - MechanismMath.LampRecess, groundLayer);
            points[i + 1] = direction * (hit ? hit.distance + MechanismMath.LampRecess : range);
        }
        mesh.vertices = points;
        mesh.RecalculateBounds();
    }

    private void SetOn(bool value)
    {
        isOn = value;
        view.sprite = value ? on : off;
        if (!value) humSource.Stop();
        else if (hum && isActiveAndEnabled) humSource.Play();
    }

    private void ResetState()
    {
        ticks = -1;
        angle = startAngle;
        SetOn(startsOn);
    }

    private void BuildBeam()
    {
        mesh = new Mesh { name = "UV Beam" };
        var triangles = new int[Rays * 3];
        for (int i = 0; i < Rays; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 2;
            triangles[i * 3 + 2] = i + 1;
        }
        for (int i = 0; i < colors.Length; i++) colors[i] = beam;
        colors[0].a = Mathf.Min(1f, beam.a * 1.7f);
        mesh.vertices = points;
        mesh.triangles = triangles;
        mesh.colors = colors;

        var beamObject = new GameObject("Beam", typeof(MeshFilter), typeof(MeshRenderer));
        beamObject.transform.SetParent(transform, false);
        beamObject.GetComponent<MeshFilter>().sharedMesh = mesh;
        beamView = beamObject.GetComponent<MeshRenderer>();
        beamView.sharedMaterial = beamMaterial;
        beamView.sortingOrder = 5;
    }
}
