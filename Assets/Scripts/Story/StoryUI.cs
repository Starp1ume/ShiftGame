using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 新版关卡的文字界面：互动提示、操作提示、字幕、线索纸和黑场。运行时搭出来，不用在每关里摆。
/// </summary>
public class StoryUI : MonoBehaviour
{
    public static StoryUI Current { get; private set; }

    [SerializeField] private Font font;
    [SerializeField] private Sprite paper; // UI/Clue_Paper
    [SerializeField] private AudioSource voice;
    [SerializeField] private AudioClip pageSound;

    private Text subtitle, prompt, hint, note, clueText;
    private Image promptBack, subtitleBack, noteBack;
    private GameObject cluePanel;
    private Image fade;
    private RectTransform canvasRect;
    private Transform promptTarget;
    private float subtitleLeft, hintLeft, noteLeft;
    private Color fadeGoal = Color.clear;
    private float fadeSpeed = 4f;
    private GameManager manager;

    public bool ReadingClue => cluePanel.activeSelf;

    private void Awake()
    {
        Current = this;
        Build();
    }

    private void Start()
    {
        manager = GameManager.Current;
        fade.color = Color.black;
        if (!manager) return;
        manager.OnPlayerDied += OnDied;
        manager.OnPlayerRespawned += OnRespawned;
        manager.Phase.OnWorldSwitched += OnShift;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (!manager) return;
        manager.OnPlayerDied -= OnDied;
        manager.OnPlayerRespawned -= OnRespawned;
        if (manager.Phase) manager.Phase.OnWorldSwitched -= OnShift;
    }

    /// <summary>打开菜单时把字幕和提示都藏起来。</summary>
    public void SetVisible(bool visible) => GetComponent<Canvas>().enabled = visible;

    /// <summary>显示一句字幕；有配音就同时播放。</summary>
    public void Say(string line, float seconds, AudioClip clip = null)
    {
        subtitle.text = line;
        subtitleBack.rectTransform.sizeDelta = new Vector2(Mathf.Min(subtitle.preferredWidth, 1500f) + 60f, 68f);
        subtitleLeft = seconds;
        if (!clip || !voice) return;
        voice.clip = clip;
        voice.volume = GameSettings.Voice;
        voice.ignoreListenerVolume = true; // 配音有自己的音量
        voice.Play();
    }

    public void ShowHint(string text, float seconds)
    {
        hint.text = text;
        hintLeft = seconds;
    }

    /// <summary>右上角的小提示，不打断操作提示。</summary>
    public void ShowNote(string text, float seconds)
    {
        note.text = text;
        noteBack.rectTransform.sizeDelta = new Vector2(note.preferredWidth + 40f, 48f);
        noteLeft = seconds;
    }

    public void ShowPrompt(string text, Transform target)
    {
        prompt.text = text;
        promptBack.rectTransform.sizeDelta = new Vector2(prompt.preferredWidth + 48f, 56f);
        promptTarget = target;
    }

    public void HidePrompt(Transform target)
    {
        if (promptTarget == target) promptTarget = null;
    }

    public void ShowClue(string text)
    {
        clueText.text = text;
        cluePanel.SetActive(true);
        if (manager) manager.PlayClip(pageSound);
    }

    public void HideClue() => cluePanel.SetActive(false);

    private void OnDied(Vector2 position) => FadeTo(Color.black, 3f);
    private void OnRespawned() => FadeTo(Color.clear, 4f);

    // 切换世界时画面闪一下目标世界的颜色，之后换成“擦出”效果。
    private void OnShift(WorldPhase phase)
    {
        fade.color = phase == WorldPhase.Warm ? new Color(1f, 0.85f, 0.6f, 0.35f) : new Color(0.55f, 0.68f, 0.75f, 0.35f);
        FadeTo(Color.clear, 1.5f);
    }

    /// <summary>画面闪一下颜色再慢慢退去。</summary>
    public void Flash(Color color, float fadeOutSpeed)
    {
        fade.color = color;
        FadeTo(Color.clear, fadeOutSpeed);
    }

    /// <summary>慢慢盖上一层颜色，不再退去。</summary>
    public void Cover(Color color, float speed) => FadeTo(color, speed);

    private void FadeTo(Color goal, float speed)
    {
        if (goal.a == 0f) goal = new Color(fade.color.r, fade.color.g, fade.color.b, 0f);
        else fade.color = new Color(goal.r, goal.g, goal.b, fade.color.a);
        fadeGoal = goal;
        fadeSpeed = speed;
    }

    private void Update()
    {
        Color color = fade.color;
        color.a = Mathf.MoveTowards(color.a, fadeGoal.a, fadeSpeed * Time.unscaledDeltaTime);
        fade.color = color;

        subtitleLeft -= Time.deltaTime;
        hintLeft -= Time.deltaTime;
        subtitle.enabled = subtitleBack.enabled = subtitleLeft > 0f;
        hint.enabled = hintLeft > 0f;
        noteLeft -= Time.unscaledDeltaTime;
        note.enabled = noteBack.enabled = noteLeft > 0f;
    }

    private void LateUpdate()
    {
        prompt.enabled = promptBack.enabled = promptTarget && !ReadingClue;
        if (!prompt.enabled || !Camera.main) return;
        Vector2 view = Camera.main.WorldToViewportPoint(promptTarget.position + Vector3.up * 2.4f);
        prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = view;
        promptBack.rectTransform.anchorMin = promptBack.rectTransform.anchorMax = view;
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5; // 在暂停菜单下面
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        canvasRect = (RectTransform)transform;

        fade = MakeImage("Fade", canvasRect, Color.black);
        Stretch(fade.rectTransform);

        subtitleBack = MakeImage("SubtitleBack", canvasRect, new Color(0.05f, 0.05f, 0.06f, 0.6f)); // 浅色画面上也看得清
        subtitleBack.rectTransform.anchorMin = subtitleBack.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        subtitleBack.rectTransform.anchoredPosition = new Vector2(0f, 110f);
        subtitle = MakeText("Subtitle", canvasRect, 40, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(1500f, 120f));
        hint = MakeText("Hint", canvasRect, 38, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1500f, 120f));
        noteBack = MakeImage("NoteBack", canvasRect, new Color(0.05f, 0.05f, 0.06f, 0.6f));
        noteBack.rectTransform.anchorMin = noteBack.rectTransform.anchorMax = Vector2.one;
        noteBack.rectTransform.anchoredPosition = new Vector2(-190f, -60f);
        note = MakeText("Note", canvasRect, 28, new Vector2(1f, 1f), new Vector2(-190f, -60f), new Vector2(320f, 50f));
        promptBack = MakeImage("PromptBack", canvasRect, new Color(0.05f, 0.05f, 0.06f, 0.72f)); // 浅色背景上也看得清
        prompt = MakeText("Prompt", canvasRect, 32, Vector2.zero, Vector2.zero, new Vector2(500f, 60f));

        Image panel = MakeImage("Clue", canvasRect, new Color(0.88f, 0.85f, 0.78f, 1f));
        panel.sprite = paper;
        panel.rectTransform.sizeDelta = new Vector2(760f, 520f);
        cluePanel = panel.gameObject;
        clueText = MakeText("Text", panel.rectTransform, 38, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(620f, 360f));
        clueText.color = new Color(0.16f, 0.15f, 0.14f);
        Destroy(clueText.GetComponent<Outline>());
        Text close = MakeText("Close", panel.rectTransform, 26, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(620f, 40f));
        close.text = "E  收起";
        close.color = new Color(0.35f, 0.33f, 0.3f);
        Destroy(close.GetComponent<Outline>());
        cluePanel.SetActive(false);
    }

    private static Image MakeImage(string label, Transform parent, Color color)
    {
        var image = new GameObject(label, typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text MakeText(string label, Transform parent, int size, Vector2 anchor, Vector2 position, Vector2 area)
    {
        var text = new GameObject(label, typeof(Text), typeof(Outline)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.95f, 0.94f, 0.91f);
        text.raycastTarget = false;
        text.lineSpacing = 1.2f;
        var outline = text.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(2f, -2f);
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = area;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
