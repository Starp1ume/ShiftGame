using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 新版标题和原型结束页共用的菜单，按钮在运行时生成。
/// </summary>
public class ChapterMenu : MonoBehaviour
{
    [System.Serializable]
    public struct Entry
    {
        public string label;
        public string scene;
    }

    [SerializeField] private Font font;
    [SerializeField] private string title = "ShiftGame";
    [SerializeField, TextArea] private string subtitle;
    [SerializeField] private string firstScene;
    [SerializeField] private Entry[] entries;
    [SerializeField] private bool offerContinue = true;
    [SerializeField] private AudioClip selectSound, confirmSound;

    private Text assistLabel;
    private AudioSource speaker;
    private GameObject selected;
    private float nextY;

    private const int Columns = 3;

    private void Start()
    {
        speaker = Sound.Add(gameObject, null, false, 0.8f);
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        gameObject.AddComponent<GraphicRaycaster>();

        MakeText(transform, title, 88, new Vector2(0f, 380f), new Vector2(1600f, 130f));
        MakeText(transform, subtitle, 30, new Vector2(0f, 270f), new Vector2(1500f, 100f)).color = new Color(0.7f, 0.72f, 0.72f);

        nextY = 180f;
        Button first = null;
        if (offerContinue && SaveData.HasSave && Application.CanStreamedLevelBeLoaded(SaveData.Scene))
        {
            first = MakeButton("继续游戏", () =>
            {
                SaveData.PrepareContinue();
                SceneManager.LoadScene(SaveData.Scene);
            });
        }
        Button start = MakeButton("从头开始", () => SceneManager.LoadScene(firstScene));
        MakeChapterGrid();
        assistLabel = MakeButton("", ToggleAssist).GetComponentInChildren<Text>();
        ShowAssist();
        if (offerContinue && !Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer) MakeButton("退出游戏", Application.Quit);

        EventSystem.current.SetSelectedGameObject((first ? first : start).gameObject);
    }

    // 关卡按从左到右、从上到下的顺序排成几列
    private void MakeChapterGrid()
    {
        const float width = 480f, height = 54f, gapX = 20f, gapY = 10f;
        float top = nextY - 6f;
        for (int i = 0; i < entries.Length; i++)
        {
            string scene = entries[i].scene;
            float x = (i % Columns - (Columns - 1) * 0.5f) * (width + gapX);
            float y = top - i / Columns * (height + gapY);
            MakeButton(entries[i].label, () => SceneManager.LoadScene(scene), new Vector2(x, y), new Vector2(width, height), 26);
        }
        int rows = (entries.Length + Columns - 1) / Columns;
        nextY = top - rows * (height + gapY) - 16f;
    }

    // 键盘换选项时响一声
    private void Update()
    {
        GameObject now = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (now && selected && now != selected) speaker.PlayOneShot(selectSound);
        selected = now;
    }

    // 按下后马上换场景，所以这一声要留到新场景里播完
    private void PlayConfirm()
    {
        AudioSource tail = Sound.Add(new GameObject("Confirm Sound"), confirmSound, false, 0.8f);
        DontDestroyOnLoad(tail.gameObject);
        tail.Play();
        Destroy(tail.gameObject, 1f);
    }

    private void ToggleAssist()
    {
        SaveData.Assist = !SaveData.Assist;
        ShowAssist();
    }

    private void ShowAssist() => assistLabel.text = SaveData.Assist ? "辅助模式：开（伪人更慢，预警更长）" : "辅助模式：关";

    private Button MakeButton(string label, UnityEngine.Events.UnityAction action)
    {
        Button button = MakeButton(label, action, new Vector2(0f, nextY), new Vector2(640f, 60f), 32);
        nextY -= 70f;
        return button;
    }

    private Button MakeButton(string label, UnityEngine.Events.UnityAction action, Vector2 position, Vector2 size, int fontSize)
    {
        var button = new GameObject(label, typeof(Image), typeof(Button)).GetComponent<Button>();
        button.transform.SetParent(transform, false);
        var rect = (RectTransform)button.transform;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.16f, 0.2f, 0.21f);
        colors.highlightedColor = colors.selectedColor = new Color(0.42f, 0.36f, 0.25f);
        colors.pressedColor = new Color(0.55f, 0.46f, 0.3f);
        button.colors = colors;
        button.onClick.AddListener(PlayConfirm);
        button.onClick.AddListener(action);
        MakeText(button.transform, label, fontSize, Vector2.zero, size - new Vector2(20f, 6f));
        return button;
    }

    private Text MakeText(Transform parent, string content, int size, Vector2 position, Vector2 area)
    {
        var text = new GameObject("Text", typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.fontSize = size;
        text.text = content;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.94f, 0.93f, 0.9f);
        text.raycastTarget = false;
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = area;
        return text;
    }
}
