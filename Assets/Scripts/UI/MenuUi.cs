using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>标题菜单和暂停菜单共用的控件，都在运行时生成。</summary>
public class MenuUi
{
    public static readonly Color Light = new Color(0.94f, 0.93f, 0.9f), Dim = new Color(0.62f, 0.64f, 0.64f);

    private readonly Transform root;
    private readonly Font font;
    private readonly AudioSource speaker;
    private readonly AudioClip selectSound, confirmSound;
    private GameObject selected;

    public MenuUi(GameObject host, Font font, AudioClip selectSound, AudioClip confirmSound, int order)
    {
        this.font = font;
        this.selectSound = selectSound;
        this.confirmSound = confirmSound;
        speaker = Sound.Add(host, null, false, 0.8f);

        var canvas = GetOrAdd<Canvas>(host);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = false;
        canvas.sortingOrder = order;
        var scaler = GetOrAdd<CanvasScaler>(host);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        GetOrAdd<GraphicRaycaster>(host);
        root = host.transform; // 加画布时 Transform 会被换成 RectTransform，所以最后再取
    }

    /// <summary>铺满屏幕的一页，先隐藏。</summary>
    public RectTransform Page(string name)
    {
        var page = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        page.SetParent(root, false);
        Stretch(page);
        page.gameObject.SetActive(false);
        return page;
    }

    public Button Button(Transform parent, string label, Vector2 position, Vector2 size, int fontSize, UnityAction action)
    {
        var button = Control<Button>(parent, label, position, size);
        button.onClick.AddListener(PlayConfirm);
        button.onClick.AddListener(action);
        Text(button.transform, label, fontSize, Vector2.zero, size - new Vector2(20f, 6f));
        return button;
    }

    public OptionRow Option(Transform parent, string label, Vector2 position, Vector2 size, Func<string> value, Action<int> change)
    {
        var row = Control<OptionRow>(parent, label, position, size);
        row.Set(Text(row.transform, "", 30, Vector2.zero, size - new Vector2(20f, 6f)), label, value, step =>
        {
            change(step);
            speaker.PlayOneShot(selectSound);
        });
        return row;
    }

    public Text Text(Transform parent, string content, int size, Vector2 position, Vector2 area)
    {
        var text = new GameObject("Text", typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.fontSize = size;
        text.text = content;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Light;
        text.raycastTarget = false;
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = area;
        return text;
    }

    public Image Image(Transform parent, Sprite sprite, Color color)
    {
        var image = new GameObject("Image", typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    /// <summary>每帧调用：键盘换选项时响一声；点到空白处丢了选中项时找回来。</summary>
    public void Tick()
    {
        if (!EventSystem.current) return;
        GameObject now = EventSystem.current.currentSelectedGameObject;
        if (!now && selected && selected.activeInHierarchy)
        {
            Select(selected);
            return;
        }
        if (now && selected && now != selected && selected.activeInHierarchy) speaker.PlayOneShot(selectSound);
        selected = now;
    }

    public void Select(GameObject target)
    {
        selected = target;
        EventSystem.current.SetSelectedGameObject(target);
    }

    private static T Control<T>(Transform parent, string name, Vector2 position, Vector2 size) where T : Selectable
    {
        var control = new GameObject(name, typeof(Image), typeof(T)).GetComponent<T>();
        control.transform.SetParent(parent, false);
        control.targetGraphic = control.GetComponent<Image>();
        var rect = (RectTransform)control.transform;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        ColorBlock colors = control.colors;
        colors.normalColor = new Color(0.16f, 0.2f, 0.21f);
        colors.highlightedColor = new Color(0.26f, 0.28f, 0.27f); // 鼠标停在上面只稍微变亮，不和选中的混在一起
        colors.selectedColor = new Color(0.58f, 0.46f, 0.26f);
        colors.pressedColor = new Color(0.7f, 0.57f, 0.34f);
        colors.disabledColor = new Color(0.11f, 0.12f, 0.12f);
        control.colors = colors;
        return control;
    }

    // 按下后可能马上换场景，所以这一声要留到新场景里播完
    private void PlayConfirm()
    {
        AudioSource tail = Sound.Add(new GameObject("Confirm Sound"), confirmSound, false, 0.8f);
        UnityEngine.Object.DontDestroyOnLoad(tail.gameObject);
        tail.Play();
        UnityEngine.Object.Destroy(tail.gameObject, 1f);
    }

    private static T GetOrAdd<T>(GameObject host) where T : Component =>
        host.TryGetComponent(out T found) ? found : host.AddComponent<T>();
}
