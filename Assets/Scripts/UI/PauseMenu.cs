using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>游戏中按 ESC 打开的菜单，第一次打开时才生成。</summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private Font font;
    [SerializeField] private AudioClip selectSound, confirmSound;

    private const string MenuScene = "V2_Title";
    private const int Order = 10; // 盖住字幕和提示

    private PlayerController player;
    private MenuUi ui;
    private GameObject shade, main, settings, resume, openSettings, firstSetting;
    private bool paused;

    private void Awake()
    {
        player = FindAnyObjectByType<PlayerController>();
    }

    private void Update()
    {
        if (paused) ui.Tick();
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.rKey.wasPressedThisFrame && !CutscenePlayer.Current) RestartLevel();
        else if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (paused && settings.activeSelf) CloseSettings();
            else SetPaused(!paused);
        }
    }

    private void OnDisable()
    {
        if (paused) SetPaused(false);
    }

    // 同步切换暂停面板、游戏时间和玩家控制。
    private void SetPaused(bool value)
    {
        if (value && ui == null) Build();
        if (value) GameManager.Current?.PlayPause();
        paused = value;
        if (ui != null)
        {
            shade.SetActive(value);
            main.SetActive(value);
            settings.SetActive(false);
        }
        Time.timeScale = value ? 0f : 1f;
        if (player) player.enabled = !value;
        if (StoryUI.Current) StoryUI.Current.SetVisible(!value);
        if (value) ui.Select(resume);
    }

    private void Build()
    {
        ui = new MenuUi(gameObject, font, selectSound, confirmSound, Order);
        shade = ui.Page("Shade").gameObject;
        MenuUi.Stretch(ui.Image(shade.transform, null, new Color(0.03f, 0.04f, 0.05f, 0.95f)).rectTransform);

        RectTransform page = ui.Page("暂停");
        main = page.gameObject;
        ui.Text(page, "暂停", 64, new Vector2(0f, 300f), new Vector2(800f, 100f));
        bool atCheckpoint = GameManager.Current && GameManager.Current.RestartAtCheckpoint;
        float y = 160f;
        GameObject Item(string label, UnityEngine.Events.UnityAction action)
        {
            GameObject item = ui.Button(page, label, new Vector2(0f, y), new Vector2(520f, 66f), 34, action).gameObject;
            y -= 84f;
            return item;
        }
        resume = Item("继续", () => SetPaused(false));
        if (CutscenePlayer.Current) Item("跳过动画", SkipCutscene);
        else Item(atCheckpoint ? "回到检查点" : "重新开始本关", RestartLevel);
        openSettings = Item("设置", OpenSettings);
        Item("回到主菜单", ReturnToMenu);
        if (Application.platform != RuntimePlatform.WebGLPlayer) Item("退出游戏", Application.Quit);

        settings = SettingsPage.Build(ui, CloseSettings, out firstSetting).gameObject;
    }

    private void OpenSettings()
    {
        main.SetActive(false);
        settings.SetActive(true);
        ui.Select(firstSetting);
    }

    private void CloseSettings()
    {
        settings.SetActive(false);
        main.SetActive(true);
        ui.Select(openSettings);
    }

    private void RestartLevel()
    {
        SetPaused(false);
        if (GameManager.Current && GameManager.Current.RestartAtCheckpoint)
            GameManager.Current.Respawn();
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void SkipCutscene()
    {
        SetPaused(false);
        CutscenePlayer.Current.Skip();
    }

    // 每个检查点都已自动存档，回到主菜单后可以继续游戏。
    private void ReturnToMenu()
    {
        SetPaused(false);
        SceneManager.LoadScene(MenuScene);
    }
}
