using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 新版的主菜单，包括确认、选择关卡、图鉴和设置几个子页。结束画面也用它，只留一个回到主菜单的按钮。
/// </summary>
public class ChapterMenu : MonoBehaviour
{
    [System.Serializable]
    public struct Entry
    {
        public string label;
        public string scene;
        public int chapter; // 从 1 开始；0 放在最下面一行
    }

    [SerializeField] private Font font;
    [SerializeField] private AudioClip selectSound, confirmSound;
    [SerializeField] private string title = "ShiftGame";
    [SerializeField, TextArea] private string subtitle;
    [SerializeField] private string menuScene; // 只有结束画面填：按下后回到哪里
    [Header("主菜单")]
    [SerializeField] private string firstScene;
    [SerializeField] private string[] chapters;
    [SerializeField] private Entry[] entries;
    [SerializeField] private bool allUnlocked = true; // 试玩版全部开放
    [SerializeField] private CodexEntry[] codex;
    [SerializeField] private Sprite codexPaper;

    private MenuUi ui;
    private GameObject main, current, returnTo;
    private GameObject settings, firstSetting;

    private void Start()
    {
        ui = new MenuUi(gameObject, font, selectSound, confirmSound, 0);
        if (menuScene != "") BuildEnd();
        else BuildMain();
    }

    private void Update()
    {
        ui.Tick();
        if (!main || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (current == main) Open(settings, firstSetting);
        else Back();
    }

    private void BuildEnd()
    {
        SaveData.Visit(SceneManager.GetActiveScene().name); // 图鉴的最后一页在通关后出现
        RectTransform page = MakeTitle(200f);
        ui.Text(page, subtitle, 32, new Vector2(0f, 60f), new Vector2(1500f, 120f)).color = MenuUi.Dim;
        Button back = ui.Button(page, "回到主菜单", new Vector2(0f, -120f), new Vector2(520f, 70f), 36, () => SceneManager.LoadScene(menuScene));
        page.gameObject.SetActive(true);
        ui.Select(back.gameObject);
    }

    private void BuildMain()
    {
        RectTransform page = MakeTitle(300f);
        main = page.gameObject;
        settings = SettingsPage.Build(ui, Back, out firstSetting).gameObject;
        GameObject confirm = BuildConfirm(out GameObject cancel);
        GameObject levels = BuildLevels(out GameObject firstLevel);
        CodexPage codexPage = BuildCodex();

        bool canContinue = SaveData.HasSave && Application.CanStreamedLevelBeLoaded(SaveData.Scene);
        float y = 110f;
        Button Item(string label, UnityEngine.Events.UnityAction action)
        {
            Button item = ui.Button(page, label, new Vector2(0f, y), new Vector2(520f, 70f), 36, action);
            y -= 90f;
            return item;
        }
        Button start = Item("开始游戏", () =>
        {
            if (canContinue) Open(confirm, cancel);
            else SceneManager.LoadScene(firstScene);
        });
        Button resume = Item("继续游戏", Continue);
        resume.interactable = canContinue;
        if (!canContinue) resume.GetComponentInChildren<Text>().color = new Color(0.4f, 0.41f, 0.41f);
        Item("选择关卡", () => Open(levels, firstLevel));
        Item("伪人图鉴", () => Open(codexPage.gameObject, codexPage.First));
        Item("退出游戏", Application.Quit);

        Text corner = ui.Text(page, "ESC  设置", 24, new Vector2(-130f, 50f), new Vector2(220f, 40f));
        corner.rectTransform.anchorMin = corner.rectTransform.anchorMax = new Vector2(1f, 0f);
        corner.color = MenuUi.Dim;

        current = main;
        main.SetActive(true);
        ui.Select((canContinue ? resume : start).gameObject);
    }

    private RectTransform MakeTitle(float y)
    {
        RectTransform page = ui.Page("主页");
        ui.Text(page, title, 96, new Vector2(0f, y), new Vector2(1600f, 140f));
        return page;
    }

    private GameObject BuildConfirm(out GameObject cancel)
    {
        RectTransform page = ui.Page("确认");
        ui.Text(page, "从头开始会覆盖现在的进度。\n到过的关卡和图鉴会保留。", 38, new Vector2(0f, 140f), new Vector2(1200f, 160f));
        cancel = ui.Button(page, "取消", new Vector2(0f, -20f), new Vector2(520f, 70f), 36, Back).gameObject;
        ui.Button(page, "从头开始", new Vector2(0f, -110f), new Vector2(520f, 70f), 36, () => SceneManager.LoadScene(firstScene));
        return page.gameObject;
    }

    private GameObject BuildLevels(out GameObject first)
    {
        const float width = 340f, height = 72f, gapX = 18f, gapY = 16f;
        RectTransform page = ui.Page("选择关卡");
        ui.Text(page, "选择关卡", 64, new Vector2(0f, 400f), new Vector2(800f, 100f));
        for (int i = 0; i < chapters.Length; i++) ui.Text(page, chapters[i], 32, new Vector2(Column(i), 250f), new Vector2(width, 50f)).color = MenuUi.Dim;

        first = null;
        var filled = new int[chapters.Length + 1];
        int extras = System.Array.FindAll(entries, entry => entry.chapter == 0).Length;
        for (int i = 0; i < entries.Length; i++)
        {
            string scene = entries[i].scene;
            int chapter = entries[i].chapter, row = filled[chapter]++;
            Vector2 position = chapter > 0
                ? new Vector2(Column(chapter - 1), 170f - row * (height + gapY))
                : new Vector2((row - (extras - 1) * 0.5f) * (width + gapX), -220f);
            bool open = allUnlocked || SaveData.HasVisited(scene);
            Button button = ui.Button(page, open ? entries[i].label : "未解锁", position, new Vector2(width, height), 28, () => SceneManager.LoadScene(scene));
            button.interactable = open;
            if (!first) first = button.gameObject;
        }
        ui.Button(page, "返回", new Vector2(0f, -350f), new Vector2(400f, 64f), 30, Back);
        return page.gameObject;

        float Column(int index) => (index - (chapters.Length - 1) * 0.5f) * (width + gapX);
    }

    private CodexPage BuildCodex()
    {
        var page = ui.Page("伪人图鉴").gameObject.AddComponent<CodexPage>();
        page.Build(ui, codex, codexPaper, Back);
        return page;
    }

    private void Continue()
    {
        SaveData.PrepareContinue();
        SceneManager.LoadScene(SaveData.Scene);
    }

    private void Open(GameObject page, GameObject select)
    {
        returnTo = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
        current.SetActive(false);
        current = page;
        page.SetActive(true);
        ui.Select(select);
    }

    private void Back()
    {
        current.SetActive(false);
        current = main;
        main.SetActive(true);
        ui.Select(returnTo ? returnTo : main);
    }
}
