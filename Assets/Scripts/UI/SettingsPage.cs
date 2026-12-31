using UnityEngine;
using UnityEngine.Events;

/// <summary>设置页，标题菜单和暂停菜单共用。</summary>
public static class SettingsPage
{
    /// <summary>生成这一页，first 是打开时选中的一行。</summary>
    public static RectTransform Build(MenuUi ui, UnityAction back, out GameObject first)
    {
        RectTransform page = ui.Page("设置");
        ui.Text(page, "设置", 64, new Vector2(0f, 420f), new Vector2(800f, 100f));

        float y = 310f;
        GameObject Row(string label, System.Func<string> value, System.Action<int> change)
        {
            GameObject row = ui.Option(page, label, new Vector2(0f, y), new Vector2(760f, 60f), value, change).gameObject;
            y -= 72f;
            return row;
        }

        first = Row("音乐音量", () => Percent(GameSettings.MusicStep), step => GameSettings.MusicStep += step);
        Row("音效音量", () => Percent(GameSettings.EffectsStep), step => GameSettings.EffectsStep += step);
        Row("配音音量", () => Percent(GameSettings.VoiceStep), step => GameSettings.VoiceStep += step);
        bool full = GameSettings.FullScreen; // 切换要等到下一帧才生效，所以自己记着
        Row("显示方式", () => full ? "全屏" : "窗口", _ => GameSettings.FullScreen = full = !full);
        Row("分辨率", () => GameSettings.SizeLabel, GameSettings.StepSize);
        Row("垂直同步", () => GameSettings.Sync ? "开" : "关", _ => GameSettings.Sync = !GameSettings.Sync);
        Row("画质", () => GameSettings.LowQuality ? "低" : "高", _ => GameSettings.LowQuality = !GameSettings.LowQuality);
        Row("辅助模式", () => SaveData.Assist ? "开" : "关", _ => SaveData.Assist = !SaveData.Assist);
        ui.Text(page, "辅助模式：伪人更慢，现形前的预警更长。在关卡里改动，下次重生后生效。", 24, new Vector2(0f, y + 6f), new Vector2(1200f, 40f)).color = MenuUi.Dim;
        ui.Button(page, "返回", new Vector2(0f, y - 70f), new Vector2(400f, 60f), 30, back);
        return page;
    }

    private static string Percent(int step) => step * 100 / GameSettings.VolumeSteps + "%";
}
