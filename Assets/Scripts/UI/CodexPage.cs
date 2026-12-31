using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>图鉴里的一张图，由一个或几个关卡里用的精灵拼成。</summary>
[Serializable]
public struct CodexFigure
{
    [Serializable]
    public struct Part
    {
        public Sprite sprite;
        public Vector2 at; // 相对脚底，单位是格
        public float turn;
    }

    public Part[] parts;
    public float zoom; // 一格画多少像素
}

[Serializable]
public struct CodexEntry
{
    public string title;
    public MimicKind kind;
    public string hiddenUntil; // 填了场景名就不看 kind：到过那个场景之前，整页都不出现
    [TextArea] public string disguise, flaw, trueForm, habit, counter;
    [TextArea] public string extra; // 到过 extraScene 以后多出来的一行
    public string extraScene;
    public CodexFigure mask, truth; // 伪装，原形
}

/// <summary>伪人图鉴：左边选一种，中间看伪装和原形，右边是文字。没遇到过的只有黑色剪影。</summary>
public class CodexPage : MonoBehaviour
{
    private static readonly Color Ink = new Color(0.17f, 0.15f, 0.14f), Unknown = new Color(0.08f, 0.08f, 0.09f);
    private static readonly Vector2 PaperSize = new Vector2(1600f, 900f), Feet = new Vector2(-235f, -210f);
    private const string Heading = "<color=#A81E32>{0}</color>：{1}\n"; // 不能有空格，否则整句会被挪到下一行;

    private MenuUi ui;
    private CodexEntry[] entries;
    private GameObject[] buttons;
    private RectTransform figure;
    private Text body, caption, number;
    private int shown = -1;
    private bool showTruth;

    public GameObject First => buttons[0];

    public void Build(MenuUi menu, CodexEntry[] all, Sprite paper, UnityEngine.Events.UnityAction back)
    {
        ui = menu;
        entries = Array.FindAll(all, entry => entry.hiddenUntil == "" || SaveData.HasVisited(entry.hiddenUntil));
        int total = Array.FindAll(all, entry => entry.hiddenUntil == "").Length;
        int met = Array.FindAll(all, entry => entry.hiddenUntil == "" && SaveData.HasMet(entry.kind)).Length;

        ui.Image(transform, paper, Color.white).rectTransform.sizeDelta = PaperSize;
        Inked(ui.Text(transform, "伪人图鉴", 48, new Vector2(-600f, 385f), new Vector2(320f, 70f)));
        Inked(ui.Text(transform, "已记录 " + met + " 种，共 " + total + " 种", 26, new Vector2(590f, 385f), new Vector2(360f, 50f)));

        buttons = new GameObject[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            int index = i;
            string label = Known(entries[i]) ? entries[i].title : "？？？";
            buttons[i] = ui.Button(transform, label, new Vector2(-620f, 310f - i * 58f), new Vector2(250f, 52f), 26, () => Click(index)).gameObject;
        }

        figure = new GameObject("Figure", typeof(RectTransform)).GetComponent<RectTransform>();
        figure.SetParent(transform, false);
        figure.anchoredPosition = Feet;
        number = Inked(ui.Text(transform, "", 40, new Vector2(410f, 290f), new Vector2(720f, 60f)));
        number.alignment = TextAnchor.MiddleLeft;
        caption = Inked(ui.Text(transform, "", 28, new Vector2(-235f, -298f), new Vector2(460f, 40f)));
        body = Inked(ui.Text(transform, "", 27, new Vector2(410f, -30f), new Vector2(720f, 560f)));
        body.alignment = TextAnchor.UpperLeft;
        body.lineSpacing = 1.25f;
        body.supportRichText = true;
        ui.Button(transform, "返回", new Vector2(600f, -385f), new Vector2(260f, 54f), 26, back);
        Inked(ui.Text(transform, "上下键选择    回车切换伪装和原形    ESC 返回", 24, new Vector2(60f, -385f), new Vector2(720f, 40f)));
        Show(0, false);
    }

    private void Update()
    {
        GameObject selected = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
        int index = Array.IndexOf(buttons, selected);
        if (index >= 0 && index != shown) Show(index, false);
    }

    private static bool Known(in CodexEntry entry) => entry.hiddenUntil != "" || SaveData.HasMet(entry.kind);

    // 点别的页就翻过去，点当前页就在伪装和原形之间切换。
    private void Click(int index) => Show(index, index == shown && !showTruth);

    private void Show(int index, bool truth)
    {
        shown = index;
        showTruth = truth;
        CodexEntry entry = entries[index];
        bool known = Known(entry);
        bool hasMask = entry.mask.parts.Length > 0;

        number.text = (index + 1).ToString("00") + "  " + (known ? entry.title : "？？？");
        caption.text = !known ? "" : truth || !hasMask ? "原形" : "伪装";
        Draw((truth && known || !hasMask) ? entry.truth : entry.mask, known ? Color.white : Unknown);

        body.text = !known ? "还没有遇到过。" :
            string.Format(Heading, "伪装", entry.disguise) + string.Format(Heading, "破绽", entry.flaw) + string.Format(Heading, "原形", entry.trueForm)
            + string.Format(Heading, "习性", entry.habit) + string.Format(Heading, "应对", entry.counter)
            + (entry.extra != "" && SaveData.HasVisited(entry.extraScene) ? "\n" + entry.extra : "");
    }

    private void Draw(in CodexFigure drawn, Color tint)
    {
        for (int i = figure.childCount - 1; i >= 0; i--) Destroy(figure.GetChild(i).gameObject);
        foreach (CodexFigure.Part part in drawn.parts)
        {
            RectTransform rect = ui.Image(figure, part.sprite, tint).rectTransform;
            Vector2 size = part.sprite.rect.size;
            rect.pivot = part.sprite.pivot / size;
            rect.sizeDelta = size / part.sprite.pixelsPerUnit * drawn.zoom;
            rect.anchoredPosition = part.at * drawn.zoom;
            rect.localRotation = Quaternion.Euler(0f, 0f, part.turn);
        }
    }

    private static Text Inked(Text text)
    {
        text.color = Ink;
        return text;
    }
}
