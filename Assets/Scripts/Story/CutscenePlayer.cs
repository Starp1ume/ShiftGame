using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 过场动画：按分镜表依次播放分层画面，镜头平移和推拉，配上字幕、音效和音乐，播完进入下一个场景。
/// 随时可以长按 E 跳过，按 ESC 暂停。
/// </summary>
public class CutscenePlayer : MonoBehaviour
{
    /// <summary>镜头里的一层画面，或者一个逐帧的角色。</summary>
    [Serializable]
    public struct Piece
    {
        public string name;
        public Sprite[] frames;
        public float fps;
        public bool loop;
        public bool full; // 分层图：不管图片实际多大，都放大到铺满画面；角色按原尺寸乘 scale
        public float depth; // 跟随镜头移动的程度，越近的层越大
        public Vector2 from, to;
        public float scaleFrom, scaleTo;
        public Color colorFrom, colorTo;
        public float begin, end; // 位移、缩放、变色和逐帧动作发生的时间段（秒）
        public int repeats; // 在时间段里重复几遍，用于一盏盏掠过的灯
        public bool flip;
        public float showFrom, showTo; // 只在这段时间出现；showTo 为 0 表示一直到镜头结束
    }

    [Serializable]
    public struct Cue
    {
        public AudioClip clip;
        public float at, volume;
        public bool alone; // 先让其他声音停下
    }

    [Serializable]
    public struct Line
    {
        [TextArea] public string text;
        public float at, seconds;
        public AudioClip voice;
    }

    [Serializable]
    public struct Shot
    {
        public string name; // 和分镜表、Cutscenes 文件夹里的镜头号一致
        public float seconds;
        public Vector2 panFrom, panTo;
        public float zoomFrom, zoomTo;
        public float shake;
        public float fadeIn, fadeOut;
        public Color fadeColor;
        public Piece[] pieces;
        public Cue[] cues;
        public Line[] lines;
    }

    private const float HalfHeight = 5f, LayerHeight = 11.25f; // 分层图比画面高八分之一，给镜头移动留余量
    private const float Widest = 16f / 9f;
    private const float SkipSeconds = 1f, LeaveSeconds = 0.4f, HintSeconds = 4f;

    public static CutscenePlayer Current { get; private set; }

    [SerializeField] private Shot[] shots;
    [SerializeField] private string nextScene;
    [SerializeField] private bool saves = true; // 继续游戏时从这段动画开始；通关后的最后一段不存
    [SerializeField] private bool wakesPlayer; // 开场动画结束后，下一关从起身开始
    [SerializeField] private SpriteRenderer cover; // 盖在最前面，用来淡入淡出
    [SerializeField] private AudioClip music;
    [SerializeField] private float musicVolume = 0.7f;
    [SerializeField] private int musicFrom, musicTo; // 从第几个镜头开始放音乐，到第几个镜头淡出（从 0 数）

    private Camera view;
    private AudioSource effects, melody;
    private SpriteRenderer[] layers = new SpriteRenderer[0];
    private int index = -1, nextCue, nextLine;
    private float time, held, leaving, played;
    private bool paused;

    public string ShotName => index >= 0 && index < shots.Length ? shots[index].name : "";

    private void Awake()
    {
        Current = this;
        view = Camera.main;
        effects = Sound.Add(gameObject, null, false, 1f);
        melody = Sound.Add(gameObject, music, true, 0f);
        melody.ignoreListenerVolume = true; // 音乐有自己的音量
    }

    private void Start()
    {
        string scene = gameObject.scene.name;
        if (saves) SaveData.Enter(scene);
        else SaveData.Visit(scene);
        Open(0);
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void Update()
    {
        if (played == 0f) StoryUI.Current.Flash(Color.clear, 1f); // 淡入淡出由这里控制，去掉它自己的黑场
        SetPaused(Time.timeScale == 0f);
        if (paused) return;

        if (leaving > 0f)
        {
            Leave();
            return;
        }
        time += Time.deltaTime;
        played += Time.deltaTime;
        if (time >= shots[index].seconds)
        {
            if (index + 1 == shots.Length)
            {
                GoOn();
                return;
            }
            Open(index + 1);
        }
        Play(shots[index]);
        melody.volume = Mathf.MoveTowards(melody.volume, index >= musicFrom && index < musicTo ? musicVolume * GameSettings.Music : 0f, Time.deltaTime * 0.5f);
        UpdateSkip();
    }

    /// <summary>淡出，然后进入下一个场景。</summary>
    public void Skip()
    {
        if (leaving <= 0f) leaving = LeaveSeconds;
    }

    private void Leave()
    {
        leaving -= Time.deltaTime;
        float left = Mathf.Clamp01(leaving / LeaveSeconds);
        cover.color = new Color(0f, 0f, 0f, Mathf.Max(cover.color.a, 1f - left));
        effects.volume = Mathf.Min(effects.volume, left);
        melody.volume = Mathf.Min(melody.volume, left);
        if (leaving <= 0f) GoOn();
    }

    private void GoOn()
    {
        enabled = false;
        WakeUp.Wanted = wakesPlayer;
        SceneManager.LoadScene(nextScene);
    }

    private void UpdateSkip()
    {
        bool pressing = Keyboard.current != null && Keyboard.current.eKey.isPressed;
        held = pressing ? held + Time.deltaTime : 0f;
        if (held >= SkipSeconds) Skip();
        else if (pressing) StoryUI.Current.ShowNote("跳过 " + (int)(held / SkipSeconds * 100f) + "%", 0.1f);
        else if (played < HintSeconds) StoryUI.Current.ShowNote("长按 E 跳过", 0.1f);
    }

    private void SetPaused(bool value)
    {
        if (value == paused) return;
        paused = value;
        if (value)
        {
            effects.Pause();
            melody.Pause();
        }
        else
        {
            effects.UnPause();
            melody.UnPause();
        }
    }

    private void Open(int shot)
    {
        foreach (SpriteRenderer layer in layers) Destroy(layer.gameObject);
        index = shot;
        time = 0f;
        nextCue = nextLine = 0;

        Piece[] pieces = shots[shot].pieces;
        layers = new SpriteRenderer[pieces.Length];
        for (int i = 0; i < pieces.Length; i++)
        {
            var layer = new GameObject(pieces[i].name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(transform, false);
            layer.sharedMaterial = cover.sharedMaterial;
            layer.sortingOrder = i;
            layer.flipX = pieces[i].flip;
            layers[i] = layer;
        }
        if (music && shot >= musicFrom && !melody.isPlaying) melody.Play();
        Play(shots[shot]);
    }

    private void Play(Shot shot)
    {
        float progress = Mathf.SmoothStep(0f, 1f, time / shot.seconds);
        Vector2 pan = Vector2.Lerp(shot.panFrom, shot.panTo, progress);
        if (shot.shake > 0f) pan += shot.shake * new Vector2(Mathf.PerlinNoise(time * 7f, 0f) - 0.5f, Mathf.PerlinNoise(0f, time * 9f) - 0.5f);
        view.orthographicSize = HalfHeight / Mathf.Lerp(shot.zoomFrom, shot.zoomTo, progress) * Mathf.Min(1f, Widest / view.aspect);

        for (int i = 0; i < layers.Length; i++) Move(layers[i], shot.pieces[i], pan);

        float shade = 0f;
        if (shot.fadeIn > 0f) shade = 1f - time / shot.fadeIn;
        if (shot.fadeOut > 0f) shade = Mathf.Max(shade, 1f - (shot.seconds - time) / shot.fadeOut);
        cover.color = new Color(shot.fadeColor.r, shot.fadeColor.g, shot.fadeColor.b, Mathf.Clamp01(shade));

        for (; nextCue < shot.cues.Length && time >= shot.cues[nextCue].at; nextCue++)
        {
            if (shot.cues[nextCue].alone) effects.Stop();
            if (shot.cues[nextCue].clip) effects.PlayOneShot(shot.cues[nextCue].clip, shot.cues[nextCue].volume);
        }
        for (; nextLine < shot.lines.Length && time >= shot.lines[nextLine].at; nextLine++)
            StoryUI.Current.Say(shot.lines[nextLine].text, shot.lines[nextLine].seconds, shot.lines[nextLine].voice);
    }

    private void Move(SpriteRenderer layer, Piece piece, Vector2 pan)
    {
        layer.enabled = time >= piece.showFrom && (piece.showTo <= 0f || time < piece.showTo);
        float span = Mathf.Max(0.01f, piece.end - piece.begin), local = time - piece.begin;
        float progress = Mathf.Clamp01(local / span);
        if (piece.repeats > 1) progress = progress * piece.repeats % 1f; // 匀速，不缓动
        else progress = Mathf.SmoothStep(0f, 1f, progress);

        int frame = Mathf.Max(0, (int)(local * piece.fps));
        layer.sprite = piece.frames[piece.loop ? frame % piece.frames.Length : Mathf.Min(frame, piece.frames.Length - 1)];
        layer.color = Color.Lerp(piece.colorFrom, piece.colorTo, progress);
        layer.transform.localPosition = Vector2.Lerp(piece.from, piece.to, progress) - pan * piece.depth;
        float size = Mathf.Lerp(piece.scaleFrom, piece.scaleTo, progress);
        if (piece.full) size *= LayerHeight / layer.sprite.bounds.size.y;
        layer.transform.localScale = new Vector3(size, size, 1f);
    }
}
