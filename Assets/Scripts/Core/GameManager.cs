using UnityEngine;

public enum DeathCause { Spike, Caught, Burn }

public class GameManager : MonoBehaviour
{
    public static GameManager Current { get; private set; }
    public PhaseManager Phase { get; private set; }
    public PlayerController Player { get; private set; }
    public bool IsDead { get; private set; }
    public bool RestartAtCheckpoint => restartAtCheckpoint;

    [SerializeField] private float fallY = -14f;
    [SerializeField] private AudioSource speaker;
    [Header("新版关卡")]
    [SerializeField] private float respawnDelay; // 死亡到重生的秒数，旧关卡为 0
    [SerializeField] private bool restartAtCheckpoint; // R 回检查点，并自动存档
    [SerializeField] private AudioClip pause;
    [Header("Sound effects")]
    [SerializeField] private AudioClip jump, land, shift, blocked, death, openDoor, levelClear;

    // 重开和切关会重新加载场景，记下进度让音乐接着放。
    private static float musicTime;
    private AudioSource music;
    private float musicVolume;

    private Rigidbody2D playerBody;
    private Vector2 spawn;
    private WorldPhase spawnPhase;
    private Checkpoint checkpoint;
    private float lastDeathTime = -1f;
    private float respawnLeft;

    public DeathCause LastCause { get; private set; }
    public event System.Action<Vector2> OnPlayerDied; // 死亡位置
    public event System.Action OnPlayerRespawned; // 敌人和机关在这时复位

    private void Awake()
    {
        Current = this;
        music = GetComponent<AudioSource>();
        if (music)
        {
            if (music.clip && musicTime < music.clip.length) music.time = musicTime;
            musicVolume = music.volume;
            music.ignoreListenerVolume = true;
            music.volume = musicVolume * GameSettings.Music;
        }
        Player = FindAnyObjectByType<PlayerController>();
        playerBody = Player.GetComponent<Rigidbody2D>();
        Phase = FindAnyObjectByType<PhaseManager>();
        spawn = playerBody.position;
        spawnPhase = Phase.CurrentPhase;
        Phase.OnWorldSwitched += PlayShift;
        Phase.OnSwitchFailed += PlayBlocked;
    }

    private void Start()
    {
        if (!restartAtCheckpoint) return;

        // “继续游戏”从存档的检查点开始。
        SaveData.Enter(gameObject.scene.name);
        string wanted = SaveData.TakePendingCheckpoint(out WorldPhase phase);
        if (string.IsNullOrEmpty(wanted)) return;
        foreach (Checkpoint point in FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
        {
            if (point.name != wanted) continue;
            Phase.SetWorld(phase);
            SaveCheckpoint(point);
            MoveToSpawn();
            break;
        }
    }

    private void Update()
    {
        if (!music || !music.isPlaying) return;
        musicTime = music.time;
        music.volume = musicVolume * GameSettings.Music;
    }

    private void FixedUpdate()
    {
        if (IsDead)
        {
            respawnLeft -= Time.fixedDeltaTime;
            if (respawnLeft <= 0f) FinishRespawn();
        }
        else if (playerBody.position.y < fallY)
        {
            Respawn();
        }
    }

    private void OnDestroy()
    {
        if (Phase)
        {
            Phase.OnWorldSwitched -= PlayShift;
            Phase.OnSwitchFailed -= PlayBlocked;
        }
        if (Current == this) Current = null;
    }

    // 同时记录重生落点和当前世界。
    public void SaveCheckpoint(Checkpoint next)
    {
        if (checkpoint) checkpoint.ShowActive(false);
        checkpoint = next;
        checkpoint.ShowActive(true);
        spawn = next.RespawnPosition;
        spawnPhase = Phase.CurrentPhase;
        if (restartAtCheckpoint) SaveData.Store(gameObject.scene.name, next.name, spawnPhase);
    }

    public void Respawn() => Kill(DeathCause.Spike);

    // 恢复落点和世界，并清除死亡前的速度。
    public void Kill(DeathCause cause)
    {
        // 同一物理帧可能碰到多个尖刺，只算一次死亡。
        if (IsDead || Time.fixedTime == lastDeathTime) return;
        lastDeathTime = Time.fixedTime;
        LastCause = cause;
        OnPlayerDied?.Invoke(playerBody.position);
        Play(death);

        if (respawnDelay <= 0f)
        {
            FinishRespawn();
            return;
        }
        IsDead = true;
        respawnLeft = respawnDelay;
        playerBody.linearVelocity = Vector2.zero;
        playerBody.simulated = false;
    }

    private void FinishRespawn()
    {
        IsDead = false;
        playerBody.simulated = true;
        MoveToSpawn();
        Phase.SetWorld(spawnPhase);
        OnPlayerRespawned?.Invoke();
    }

    private void MoveToSpawn()
    {
        playerBody.position = spawn;
        playerBody.transform.position = spawn;
        playerBody.linearVelocity = Vector2.zero;
        Player.ResetMotion(spawn);
    }

    private void Play(AudioClip clip)
    {
        if (clip) speaker.PlayOneShot(clip);
    }

    public void PlayJump() => Play(jump);
    public void PlayLand() => Play(land);
    public void PlayDoor() => Play(openDoor);
    public void PlayPause() => Play(pause);
    public void PlayClip(AudioClip clip) => Play(clip);
    private void PlayShift(WorldPhase phase) => Play(shift);
    private void PlayBlocked() => Play(blocked);

    public void PlayLevelClear()
    {
        if (!levelClear) return;
        // 保留音源，让通关音效在切场后播完。
        var tail = new GameObject("Level Clear Sound").AddComponent<AudioSource>();
        DontDestroyOnLoad(tail.gameObject);
        tail.outputAudioMixerGroup = speaker.outputAudioMixerGroup;
        tail.volume = speaker.volume;
        tail.clip = levelClear;
        tail.Play();
        Destroy(tail.gameObject, levelClear.length);
    }
}
