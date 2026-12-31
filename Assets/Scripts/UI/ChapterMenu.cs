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

    private Text assistLabel;
    private float nextY;

    private void Start()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        gameObject.AddComponent<GraphicRaycaster>();

        MakeText(transform, title, 88, new Vector2(0f, 380f), new Vector2(1600f, 130f));
        MakeText(transform, subtitle, 30, new Vector2(0f, 270f), new Vector2(1500f, 100f)).color = new Color(0.7f, 0.72f, 0.72f);

        nextY = 160f;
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
        foreach (Entry entry in entries)
        {
            string scene = entry.scene;
            MakeButton(entry.label, () => SceneManager.LoadScene(scene));
        }
        assistLabel = MakeButton("", ToggleAssist).GetComponentInChildren<Text>();
        ShowAssist();
        if (offerContinue && !Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer) MakeButton("退出游戏", Application.Quit);

        EventSystem.current.SetSelectedGameObject((first ? first : start).gameObject);
    }

    private void ToggleAssist()
    {
        SaveData.Assist = !SaveData.Assist;
        ShowAssist();
    }

    private void ShowAssist() => assistLabel.text = SaveData.Assist ? "辅助模式：开（伪人更慢，预警更长）" : "辅助模式：关";

    private Button MakeButton(string label, UnityEngine.Events.UnityAction action)
    {
        var button = new GameObject(label, typeof(Image), typeof(Button)).GetComponent<Button>();
        button.transform.SetParent(transform, false);
        var rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(0f, nextY);
        rect.sizeDelta = new Vector2(640f, 66f);
        nextY -= 78f;

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.16f, 0.2f, 0.21f);
        colors.highlightedColor = colors.selectedColor = new Color(0.42f, 0.36f, 0.25f);
        colors.pressedColor = new Color(0.55f, 0.46f, 0.3f);
        button.colors = colors;
        button.onClick.AddListener(action);
        MakeText(button.transform, label, 32, Vector2.zero, new Vector2(620f, 60f));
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
