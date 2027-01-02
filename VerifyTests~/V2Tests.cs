// 新版灰盒原型的自动实跑。和 VerifyTests.cs、VerifyTests.asmdef 一起放进独立副本的 Assets/VerifyTests/。
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text;
using NUnit.Framework; using UnityEngine; using UnityEngine.SceneManagement; using UnityEngine.TestTools;

static class R
{
    public const BindingFlags A = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    public static MonoBehaviour Find(string t) => (MonoBehaviour)UnityEngine.Object.FindAnyObjectByType(Type.GetType(t + ", Assembly-CSharp"));
    public static MonoBehaviour[] All(string t) => UnityEngine.Object.FindObjectsByType(Type.GetType(t + ", Assembly-CSharp"), FindObjectsSortMode.None).Cast<MonoBehaviour>().ToArray();
    public static object Get(object o, string n) { var t = o.GetType(); var f = t.GetField(n, A); return f != null ? f.GetValue(o) : t.GetProperty(n, A).GetValue(o); }
    public static void Set(object o, string n, object v) => o.GetType().GetField(n, A).SetValue(o, v);
    public static object Call(object o, string n, params object[] a) => o.GetType().GetMethods(A).First(m => m.Name == n && m.GetParameters().Length == a.Length).Invoke(o, a);
    public static string Phase => Get(Find("PhaseManager"), "CurrentPhase").ToString();
    public static bool Dead => (bool)Get(Find("GameManager"), "IsDead");
    public static string Cause => Get(Find("GameManager"), "LastCause").ToString();
}

[DefaultExecutionOrder(-100)]
public class Pilot : MonoBehaviour
{
    public string path; public float[] track; public float hold; public bool shaft; public bool jump; public int tick, lead, deaths; public StringBuilder log = new StringBuilder(); public MonoBehaviour pc, gm; public Rigidbody2D rb; bool was;
    void Awake() { pc = R.Find("PlayerController"); gm = R.Find("GameManager"); rb = pc.GetComponent<Rigidbody2D>(); }
    void FixedUpdate()
    {
        if (tick == 0 && !shaft) foreach (var m in R.All("Mimic")) R.Call(m, "ResetState"); // 场景加载耗时不定，从同一时刻开始才能和求解器对上
        bool dead = (bool)R.Get(gm, "IsDead"); if (dead && !was) { deaths++; log.AppendLine("DEATH " + R.Cause + " tick " + tick + " at " + rb.position + " " + R.Phase + " " + Mimics()); } was = dead;
        if ((bool)R.Get(pc, "ControlLocked")) return;
        if (path == null && !shaft) { R.Set(pc, "moveInput", hold); if (jump) { jump = false; R.Set(pc, "jumpRequested", true); } }
        if (shaft || Route != null && rb.position.y < -.1f && rb.position.x > 137.5f) Shaft(); else if (path != null)
        {
            int i = (tick + lead) / 5, a = i < path.Length ? path[i] - 'a' : 2; bool use = a == 12; R.Set(pc, "moveInput", use ? 0f : a % 3 - 1f); if (use) { if ((tick + lead) % 5 == 0) UseNearby(); a = 1; } else if (track != null && (tick + lead) / 5 + 1 < track.Length) { float at = Mathf.Lerp(track[i], track[i + 1], (tick + lead) % 5 / 5f), off = at - rb.position.x; if (Mathf.Abs(off) > .012f && Mathf.Abs(off) < 1.5f) R.Set(pc, "moveInput", a % 3 - 1f + Mathf.Clamp(off / .1f, -.25f, .25f)); }
            if ((a / 3 & 1) == 1 && rb.linearVelocityY < 5f) R.Set(pc, "jumpRequested", true);
            if ((a / 6 & 1) == 1 && (tick + lead) % 5 == 0) R.Set(pc, "shiftRequested", true);
            if (tick % 25 == 0) log.AppendLine(tick + " " + rb.position.ToString("F2") + " " + R.Phase + " " + (char)('a' + a) + (track != null && i < track.Length ? " want " + track[i].ToString("F2") : "") + " uv=" + ((float)R.Get(pc.GetComponent("UVExposure"), "time")).ToString("F2") + " " + Mimics());
        }
        tick++;
    }
    void UseNearby()
    {
        foreach (var c in R.All("Interactable"))
        {
            if (!c.isActiveAndEnabled || !(c.GetComponent("WallSwitch") || c.GetComponent("Fuse") || c.GetComponent("FuseBox")) || (bool)R.Get(c, "used") || !(R.Get(c, "player") as MonoBehaviour)) continue;
            log.AppendLine(tick + " USE " + c.name + " at " + c.transform.position); R.Call(c, "Use"); return;
        }
        log.AppendLine(tick + " USE nothing at " + rb.position);
    }
    string Mimics() => string.Join(" ", R.All("Mimic").Where(m => Mathf.Abs(m.transform.position.x - rb.position.x) < 9).Select(m => m.name + ":" + R.Get(R.Get(m, "Memory"), "state") + "@" + m.transform.position.x.ToString("F1") + "," + ((float)R.Get(R.Get(m, "Memory"), "y")).ToString("F1")));
    public static float[][] Route;
    void Shaft()
    {
        float y = rb.position.y, x = rb.position.x, depth = -y; if (depth < .1f) { R.Set(pc, "moveInput", 1f); return; }
        var next = Route.FirstOrDefault(p => p[0] > depth) ?? Route[Route.Length - 1]; float goal = next[1]; string want = next[2] > .5f ? "Warm" : "Cold";
        R.Set(pc, "moveInput", Mathf.Abs(goal - x) < .15f ? 0f : Mathf.Sign(goal - x)); if (R.Phase != want) R.Set(pc, "shiftRequested", true);
        if (tick % 25 == 0) log.AppendLine(tick + " " + rb.position.ToString("F2") + " v=" + ((float)R.Get(pc, "PlungeSpeed")).ToString("F1") + " " + R.Phase + " goal " + goal);
    }
}

public class V2Tests
{
    static readonly string[] Lines = File.ReadAllLines(Path.Combine(Application.dataPath, "VerifyTests/paths.txt")); // 求解器给出的操作，由 check_v2.py path 生成
    static string[] PathsOf(string scene) => Lines.Where(l => l.StartsWith(scene + " ")).Select(l => l.Substring(scene.Length + 1)).ToArray();
    public static readonly string[] Levels = { "V2_1_1", "V2_1_2", "V2_2_1", "V2_2_2", "V2_2_3", "V2_3_1", "V2_3_2", "V2_3_3", "V2_4_1", "V2_4_2", "V2_4_3", "V2_5_1", "V2_5_2", "V2_5_3", "V2_5_4" };
    static string Out => Environment.GetEnvironmentVariable("SHIFT_VERIFY_OUT");
    static readonly string[] Keys = new[] { "v2.scene", "v2.checkpoint", "v2.phase", "v2.assist", "v2.codex", "v2.music", "v2.effects", "v2.voice", "v2.vsync", "v2.lowQuality" }.Concat(Levels.Concat(new[] { "V2_Epilogue", "V2_Opening", "V2_Truth", "V2_Ending", "V2_Final" }).Select(l => "v2.visited." + l)).ToArray(); static readonly Dictionary<string, object> kept = new Dictionary<string, object>();
    [OneTimeSetUp] public void Keep() { foreach (var k in Keys) if (PlayerPrefs.HasKey(k)) kept[k] = k != "v2.scene" && k != "v2.checkpoint" ? (object)PlayerPrefs.GetInt(k) : PlayerPrefs.GetString(k); PlayerPrefs.DeleteKey("v2.assist"); }
    [OneTimeTearDown] public void Restore() { foreach (var k in Keys) PlayerPrefs.DeleteKey(k); foreach (var p in kept) if (p.Value is int i) PlayerPrefs.SetInt(p.Key, i); else PlayerPrefs.SetString(p.Key, (string)p.Value); PlayerPrefs.Save(); }
    [TearDown] public void Normal() => Time.timeScale = 1;

    static IEnumerator Shot(string name, int w = 1280, int h = 720)
    {
        var c = Camera.main; var ui = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(u => u.renderMode == RenderMode.ScreenSpaceOverlay && u.isRootCanvas).ToList();
        foreach (var u in ui) { u.renderMode = RenderMode.ScreenSpaceCamera; u.worldCamera = c; u.planeDistance = 1; u.sortingOrder += 100; }
        float scale = Time.timeScale; Time.timeScale = 0; var rt = new RenderTexture(w, h, 24); c.targetTexture = rt; yield return null; yield return null; yield return null;
        var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old;
        File.WriteAllBytes(Path.Combine(Out, name + ".jpg"), t.EncodeToJPG(85)); if (name.StartsWith("cut_V2_Truth_04")) File.WriteAllBytes(Path.Combine(Out, name + ".png"), t.EncodeToPNG()); c.targetTexture = null; UnityEngine.Object.Destroy(t); rt.Release(); Time.timeScale = scale;
        foreach (var u in ui) if (u) { u.renderMode = RenderMode.ScreenSpaceOverlay; u.sortingOrder -= 100; }
    }
    static string Lamps(float x) => string.Join(" ", R.All("UVLamp").Where(l => Mathf.Abs(l.transform.position.x - x) < 14).Select(l => { var b = (MeshRenderer)R.Get(l, "beamView"); return l.name + "@" + l.transform.position.x + " on=" + R.Get(l, "isOn") + " beam=" + b.enabled + " visible=" + b.isVisible + " size=" + b.bounds.size + " angle=" + R.Get(l, "angle") + ";"; }));
    static float[][] Route(int phase) => Lines.First(l => l.StartsWith("SHAFT " + phase)).Split(' ').Skip(2).Select(p => p.Split(':').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToArray();
    static IEnumerator Load(string scene) { Time.timeScale = 1; SceneManager.LoadScene(scene); yield return null; yield return null; }
    static IEnumerator Ticks(int n) { for (int i = 0; i < n; i++) yield return new WaitForFixedUpdate(); }
    static void Put(Pilot d, float x, float y) { d.rb.position = new Vector2(x, y); d.rb.linearVelocity = Vector2.zero; }

    [UnityTest, Timeout(900000)]
    public IEnumerator A_Playthrough([ValueSource(nameof(Levels))] string scene)
    {
        int at = Array.IndexOf(Levels, scene); string next = scene == "V2_5_2" ? "V2_Truth" : at + 1 < Levels.Length ? Levels[at + 1] : "V2_Ending", all = ""; string[] paths = PathsOf(scene); Pilot.Route = scene == "V2_5_4" ? Route(1) : null; bool won = false; int run = 0;
        foreach (string path in paths) foreach (int lead in new[] { 0, 1, 2 })
        {
            if (won) break;
            yield return Load(scene); var d = new GameObject("Pilot").AddComponent<Pilot>(); var parts = path.Split(' '); d.path = parts[0]; d.track = parts[1].Split(',').Select(v => int.Parse(v) / 100f).ToArray(); d.lead = lead; var log = d.log; int limit = path.IndexOf(' ') * 5 + (Pilot.Route != null ? 3000 : 300), k = 0, every = path.IndexOf(' ') * 5 / 12, deaths = 0; float until = Time.realtimeSinceStartup + 90; Time.timeScale = 3;
            while (d && d.tick < limit && d.deaths == 0 && Time.realtimeSinceStartup < until) { deaths = d.deaths; if (run == 0 && d.tick > every * k + 40 && k < 12) { log.AppendLine("SHOT " + k + " lamps " + Lamps(d.rb.position.x)); yield return Shot(scene + "_play" + k.ToString("00")); k++; } yield return null; }
            if (d) deaths = d.deaths; run++; Time.timeScale = 1; won = SceneManager.GetActiveScene().name == next && deaths == 0; all += "path " + Array.IndexOf(paths, path) + " lead " + lead + " won=" + won + " deaths=" + deaths + "\n" + log;
        }
        File.WriteAllText(Path.Combine(Out, scene + "_path.txt"), all); Assert.IsTrue(won, all.Length > 3000 ? all.Substring(all.Length - 3000) : all);
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator B_Shaft()
    {
        Pilot.Route = Route(0); yield return Load("V2_5_4"); var d = new GameObject("Pilot").AddComponent<Pilot>(); d.shaft = true; Put(d, 135.9f, .05f); var log = d.log; int k = 0, deaths = 0; float until = Time.realtimeSinceStartup + 70;
        while (d && d.deaths == 0 && Time.realtimeSinceStartup < until) { deaths = d.deaths; float y = d.rb.position.y; if (k == 0 ? y < 1 && d.rb.position.x > 136.5f : y < -4 - 45 * (k - 1)) { yield return Shot("V2_5_4_fall" + k); k++; } yield return null; }
        if (d) deaths = d.deaths; File.WriteAllText(Path.Combine(Out, "V2_5_4_shaft.txt"), log.ToString()); Assert.AreEqual(0, deaths, log.ToString()); Assert.AreEqual("V2_Ending", SceneManager.GetActiveScene().name, log.ToString()); Pilot.Route = null;
        // 什么都不按：撞上第一块隔板，在光环处带着速度重生。
        yield return Load("V2_5_4"); d = new GameObject("Pilot").AddComponent<Pilot>(); Put(d, 137f, .05f); d.path = new string('c', 8) + new string('b', 400); float end = Time.fixedTime + 20; while (d.deaths == 0 && Time.fixedTime < end) yield return null; Assert.AreEqual(1, d.deaths, d.log.ToString()); Assert.AreEqual("Spike", R.Cause);
        end = Time.fixedTime + 3; while (R.Dead && Time.fixedTime < end) yield return null; yield return Ticks(3); Assert.AreEqual("Halo 1", ((MonoBehaviour)R.Get(R.Find("GameManager"), "checkpoint")).name); Assert.Greater((float)R.Get(d.pc, "PlungeSpeed"), 5.9f); Assert.Less(d.rb.position.y, -1.5f); Assert.Greater(d.rb.position.y, -6f); yield return Shot("V2_5_4_respawn");
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator C_MimicsReveal()
    {
        foreach (var (scene, who, x, y, tag) in new[] { ("V2_1_2", "篝火旁的人", 43.7f, 1.05f, "split"), ("V2_2_1", "撑伞的人", 82f, 1.05f, "tendril") })
        {
            yield return Load(scene); var d = new GameObject("Pilot").AddComponent<Pilot>(); d.path = null; Put(d, x - 3f, .05f); yield return Ticks(40); var m = R.All("Mimic").First(o => o.name == who); yield return Shot("mimic_" + tag + "_0_far");
            Put(d, m.transform.position.x - 2.6f, 0.05f); var seen = new List<string>(); float end = Time.fixedTime + 12;
            while (d.deaths == 0 && Time.fixedTime < end) { string s = R.Get(R.Get(m, "Memory"), "state").ToString(); if (!seen.Contains(s)) { seen.Add(s); yield return Ticks(s == "Reveal" ? 18 : s == "Strike" ? 6 : 10); yield return Shot("mimic_" + tag + "_" + seen.Count + "_" + s); } yield return null; }
            Assert.AreEqual(1, d.deaths, string.Join(",", seen)); Assert.AreEqual("Caught", R.Cause); Assert.Contains("Reveal", seen); yield return Ticks(10); yield return Shot("mimic_" + tag + "_9_dead");
            yield return Ticks(40); Assert.IsFalse(R.Dead); Assert.AreEqual("Disguised", R.Get(R.Get(m, "Memory"), "state").ToString());
            // 现形后切到暖色：装回人形，不会抓人
            Put(d, m.transform.position.x + (tag == "tendril" ? 2.8f : -2.8f), 0.05f); yield return Ticks(12); Assert.AreEqual("Reveal", R.Get(R.Get(m, "Memory"), "state").ToString()); R.Set(d.pc, "shiftRequested", true); yield return Ticks(4); Assert.AreEqual("Warm", R.Phase); Assert.AreEqual("Disguise", R.Get(R.Get(m, "Memory"), "state").ToString()); yield return Shot("mimic_" + tag + "_warm");
        }
    }

    // 一直待在暖色世界：离得远没事，在它附近待久了会被认出来
    [UnityTest, Timeout(120000)]
    public IEnumerator L_WarmNotice()
    {
        yield return Load("V2_1_2"); var d = new GameObject("Pilot").AddComponent<Pilot>(); d.path = null; Put(d, 37.5f, .05f); yield return Ticks(10); R.Call(R.Find("PhaseManager"), "SetWorld", Enum.ToObject(Type.GetType("WorldPhase, Assembly-CSharp"), 1)); var m = R.All("Mimic").First(o => o.name == "篝火旁的人"); string S() => R.Get(R.Get(m, "Memory"), "state").ToString();
        yield return Ticks(300); Assert.AreEqual("Warm", R.Phase); Assert.AreEqual("Disguised", S()); yield return Shot("warm_far");
        Put(d, 45.6f, .05f); yield return Ticks(50); Assert.AreEqual("Disguised", S(), "too early"); yield return Ticks(50); yield return Shot("warm_alert"); var seen = new List<string>(); float end = Time.fixedTime + 12;
        while (d.deaths == 0 && Time.fixedTime < end) { if (!seen.Contains(S())) { seen.Add(S()); yield return Ticks(8); yield return Shot("warm_" + seen.Count + S()); } yield return null; }
        Assert.AreEqual(1, d.deaths, string.Join(",", seen)); Assert.AreEqual("Caught", R.Cause);
    }

    // 每种新伪人各看一次：站在它的弱点之外，应该现形并抓到人。act：L 背对它，J 原地跳出声音，R 往右跑
    [UnityTest, Timeout(120000)]
    public IEnumerator G_Gallery([Values("Mannequin|V2_2_2|第六个模特|55.9|0|L", "LongNeck|V2_2_3|抽烟的人|71.5|3|", "Bloater|V2_3_1|候诊的病人|44.6|0|", "Listener|V2_3_2|护士|16|0|J", "Echo|V2_4_1|走廊里的学生|12.9|0|E", "GroupPhoto|V2_4_2|拍合影的学生|56.4|0|", "Climber|V2_4_3|修灯的电工|43.2|0|", "WhiteCoat|V2_5_1|研究员|58.6|0|", "Zero|V2_3_3|零号|2.5|0|R")] string what)
    {
        var w = what.Split('|'); Pilot.Route = null; yield return Load(w[1]); var d = new GameObject("Pilot").AddComponent<Pilot>(); d.path = null; float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        var m = R.All("Mimic").Where(o => o.name == w[2]).OrderBy(o => Mathf.Abs(o.transform.position.x - F(w[3]))).First(); Put(d, F(w[3]), F(w[4]) + .05f); var seen = new List<string>(); bool jumped = false; R.Call(R.Find("CameraFollow"), "Snap"); yield return Ticks(2); float start = Time.fixedTime; int shots = 0;
        while (d.deaths == 0 && Time.fixedTime < start + 14)
        {
            float now = Time.fixedTime - start; d.hold = w[5] == "L" ? (now < .1f ? -1f : 0f) : w[5] == "R" ? (now < 4 ? 1f : 0f) : w[5] == "E" ? (now > 1 && now < 2 ? 1f : 0f) : 0f; if (w[5] == "J" && now > .5f && !jumped) d.jump = jumped = true;
            string s = R.Get(R.Get(m, "Memory"), "state").ToString(); if (!seen.Contains(s)) { seen.Add(s); yield return Ticks(s != "Reveal" ? 8 : w[0] == "Echo" ? 6 : 20); if (d.deaths == 0 && shots++ < 6) yield return Shot("g_" + w[0] + "_" + seen.Count + s); } yield return new WaitForFixedUpdate();
        }
        File.WriteAllText(Path.Combine(Out, "g_" + w[0] + ".txt"), string.Join(",", seen) + " deaths " + d.deaths + "\n" + d.log); Assert.AreEqual(1, d.deaths, string.Join(",", seen)); Assert.AreEqual("Caught", R.Cause);
    }

    static void Press(string name) { var g = GameObject.Find(name); Assert.IsTrue(g, "no button " + name); Assert.IsTrue(g.GetComponentInParent<Canvas>(), name + " is not on a canvas"); g.GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); }
    static string Focus => UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name;
    static string[] Buttons => UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Selectable>(FindObjectsSortMode.None).OrderByDescending(b => b.transform.position.y).Select(b => b.name + (b.interactable ? "" : "(灰)")).ToArray();

    // 主菜单五项、子页、图鉴解锁、设置，以及 ESC 菜单
    [UnityTest, Timeout(180000)]
    public IEnumerator I_Menus()
    {
        Pilot.Route = null; foreach (var k in Keys) PlayerPrefs.DeleteKey(k); yield return Load("V2_Title"); yield return null;
        CollectionAssert.AreEqual(new[] { "开始游戏", "继续游戏(灰)", "选择关卡", "伪人图鉴", "退出游戏" }, Buttons); Assert.AreEqual("开始游戏", Focus); yield return Shot("menu_1_first");
        Press("选择关卡"); yield return null; Assert.AreEqual(18, Buttons.Length, string.Join(",", Buttons)); yield return new WaitForSecondsRealtime(.3f); yield return Shot("menu_2_levels"); Press("返回"); yield return null; Assert.AreEqual(5, Buttons.Length);
        Press("伪人图鉴"); yield return null; yield return null; Assert.AreEqual(11, Buttons.Count(b => b == "？？？"), string.Join(",", Buttons)); yield return Shot("menu_3_codex_locked");

        // 关卡里遇到裂口：图鉴解锁一页；平时没有呼吸声，它现形后才有，走远后停
        yield return Load("V2_1_2"); var d = new GameObject("Pilot").AddComponent<Pilot>(); d.path = null; var breath = (AudioSource)R.Get(R.Find("PlayerAudio"), "breathing"); d.hold = 1; yield return Ticks(100); d.hold = 0; Assert.IsFalse(breath.isPlaying, "breathing while calm");
        var m = R.All("Mimic").First(o => o.name == "篝火旁的人"); Put(d, m.transform.position.x - 2.8f, .05f); yield return Ticks(20); Assert.IsTrue((bool)R.Get(R.Get(m, "Memory"), "Exposed")); yield return null; Assert.IsTrue(breath.isPlaying, "no breath when chased"); yield return Shot("menu_4_codex_note"); Assert.AreEqual(1, PlayerPrefs.GetInt("v2.codex"));
        Put(d, 3f, .05f); yield return Ticks(110); Assert.IsFalse(breath.isPlaying, "still breathing");

        // ESC 菜单
        var pause = R.Find("PauseMenu"); R.Call(pause, "SetPaused", true); yield return null; CollectionAssert.AreEqual(new[] { "继续", "回到检查点", "设置", "回到主菜单", "退出游戏" }, Buttons); Assert.AreEqual("继续", Focus); Assert.AreEqual(0, Time.timeScale); yield return new WaitForSecondsRealtime(.3f); yield return Shot("menu_5_pause");
        Press("设置"); yield return null; Assert.AreEqual(9, Buttons.Length); yield return Shot("menu_6_settings");
        var row = GameObject.Find("音乐音量"); var move = new UnityEngine.EventSystems.AxisEventData(UnityEngine.EventSystems.EventSystem.current) { moveDir = UnityEngine.EventSystems.MoveDirection.Left }; for (int i = 0; i < 5; i++) row.GetComponent<UnityEngine.UI.Selectable>().OnMove(move); Assert.AreEqual(5, PlayerPrefs.GetInt("v2.music")); StringAssert.Contains("50%", row.GetComponentInChildren<UnityEngine.UI.Text>().text);
        yield return null; yield return null; var music = (AudioSource[])R.Get(R.Find("WorldAudio"), "cold"); Assert.AreEqual(.35f, music[0].volume, .02f); Assert.AreEqual(.8f, music[1].volume, .02f); PlayerPrefs.SetInt("v2.music", 10);
        Press("返回"); yield return null; Assert.AreEqual("设置", Focus); Press("继续"); yield return null; Assert.AreEqual(1, Time.timeScale); Assert.IsTrue(d.pc.enabled);
        R.Call(pause, "SetPaused", true); yield return null; Press("回到主菜单"); yield return null; yield return null; yield return null; Assert.AreEqual("V2_Title", SceneManager.GetActiveScene().name); Assert.AreEqual(1, Time.timeScale);

        // 有存档：默认停在继续游戏，开始游戏要先确认
        Assert.AreEqual("继续游戏", Focus); yield return Shot("menu_7_saved"); Press("开始游戏"); yield return null; Assert.AreEqual("取消", Focus); yield return Shot("menu_8_confirm"); Press("取消"); yield return null; Assert.AreEqual(5, Buttons.Length);
        PlayerPrefs.SetInt("v2.codex", (1 << 11) - 1); PlayerPrefs.SetInt("v2.visited.V2_Truth", 1); PlayerPrefs.SetInt("v2.visited.V2_Final", 1); yield return Load("V2_Title"); yield return null; Press("伪人图鉴"); yield return null; var page = R.Find("CodexPage");
        for (int i = 0; i < 12; i++) { R.Call(page, "Show", i, false); ((GameObject[])R.Get(page, "buttons"))[i].GetComponent<UnityEngine.UI.Selectable>().Select(); yield return null; yield return Shot("codex_" + (i + 1).ToString("00") + "a"); R.Call(page, "Show", i, true); yield return null; yield return Shot("codex_" + (i + 1).ToString("00") + "b"); }
        Press("返回"); yield return null; Assert.AreEqual(5, Buttons.Length);
    }

    // 双世界音乐：两轨同拍，切换只换音量，同一章的下一关接着放，换章后停下。
    [UnityTest, Timeout(120000)]
    public IEnumerator H_Audio()
    {
        Pilot.Route = null; yield return Load("V2_1_1"); yield return new WaitForSecondsRealtime(3f); var a = R.Find("WorldAudio"); var warm = (AudioSource[])R.Get(a, "warm"); var cold = (AudioSource[])R.Get(a, "cold");
        string S() => "warm " + warm[0].volume + "/" + warm[1].volume + " playing " + warm[0].isPlaying + " at " + warm[0].timeSamples + "; cold " + cold[0].volume + "/" + cold[1].volume + " playing " + cold[0].isPlaying + " at " + cold[0].timeSamples; string all = S() + "\n";
        foreach (var s in warm.Concat(cold)) Assert.IsTrue(s.clip, "missing clip"); Assert.Greater(cold[0].volume, .5f, all); Assert.Less(warm[0].volume, .01f, all); Assert.IsTrue(warm[0].isPlaying && cold[0].isPlaying, all); float peak = Silence.Peak(); all += "test output peak " + peak + "\n"; Assert.Less(peak, .0001f, "测试时还在出声"); Assert.IsTrue(UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).All(s => s.mute)); Assert.AreEqual(warm[0].timeSamples, cold[0].timeSamples, 2048, all);
        R.Call(R.Find("PhaseManager"), "ForceWorld", Enum.ToObject(Type.GetType("WorldPhase, Assembly-CSharp"), 1)); yield return new WaitForSecondsRealtime(.6f); all += S() + "\n"; Assert.Greater(warm[0].volume, .5f, all); Assert.Less(cold[0].volume, .01f, all);
        int before = warm[0].timeSamples; yield return Load("V2_1_2"); yield return new WaitForSecondsRealtime(.6f); Assert.AreSame(a, R.Find("WorldAudio")); all += S() + "\n"; Assert.Greater(warm[0].timeSamples, before, all);
        yield return Load("V2_2_1"); yield return new WaitForSecondsRealtime(2.5f); Assert.IsFalse(a, "chapter 1 music still alive in 2-1"); File.WriteAllText(Path.Combine(Out, "audio.txt"), all);
        var p = R.Find("PlayerAudio"); foreach (var n in new[] { "toWarm", "toCold", "shiftFail", "interact", "caught", "spiked", "burned", "breath" }) Assert.IsTrue((AudioClip)R.Get(p, n), n);
    }

    // 四段过场：每个镜头截一张图，播完进入正确的场景
    [UnityTest, Timeout(180000)]
    public IEnumerator J_Cutscenes([Values("V2_Opening:V2_1_1", "V2_Truth:V2_5_3", "V2_Ending:V2_Epilogue", "V2_Final:V2_Title")] string pair)
    {
        string scene = pair.Split(':')[0], next = pair.Split(':')[1]; foreach (var k in Keys) PlayerPrefs.DeleteKey(k); Pilot.Route = null; yield return Load(scene); var c = R.Find("CutscenePlayer"); var shots = (Array)R.Get(c, "shots"); int seen = -1, taken = 0; float until = Time.realtimeSinceStartup + 120; Time.timeScale = 3; string log = "";
        while (c && c.isActiveAndEnabled && Time.realtimeSinceStartup < until)
        {
            int i = (int)R.Get(c, "index"); float t = (float)R.Get(c, "time"), length = (float)R.Get(shots.GetValue(i), "seconds"); if (i != seen) { seen = i; log += R.Get(c, "ShotName") + " " + length + "s subtitle layers " + ((Array)R.Get(c, "layers")).Length + "\n"; taken = 0; }
            if (taken == 0 && t > length * .3f || taken == 1 && t > length * .72f) { taken++; yield return Shot("cut_" + scene + "_" + (i + 1).ToString("00") + "_" + ((string)R.Get(c, "ShotName")).Replace('/', '_') + (taken == 1 ? "a" : "b")); }
            yield return null;
        }
        Time.timeScale = 1; File.WriteAllText(Path.Combine(Out, "cut_" + scene + ".txt"), log); Assert.AreEqual(shots.Length - 1, seen, log); yield return null; yield return null; Assert.AreEqual(next, SceneManager.GetActiveScene().name); Assert.AreEqual(1, PlayerPrefs.GetInt("v2.visited." + scene)); Assert.AreEqual(scene == "V2_Final" ? "" : next == "V2_Title" ? "" : next, PlayerPrefs.GetString("v2.scene"));
        if (scene != "V2_Opening") yield break;
        var pc = R.Find("PlayerController"); Assert.IsTrue((bool)R.Get(pc, "ControlLocked")); yield return Shot("cut_wake_1"); yield return new WaitForSeconds(.8f); yield return Shot("cut_wake_2"); yield return new WaitForSeconds(2f); Assert.IsFalse((bool)R.Get(pc, "ControlLocked")); yield return Shot("cut_wake_3");
        yield return Load("V2_1_1"); yield return null; Assert.IsFalse((bool)R.Get(R.Find("PlayerController"), "ControlLocked"), "wakes up again");
    }

    // 过场里按 ESC：时间和声音停下，菜单里可以跳过；主菜单的开始游戏先进开场
    [UnityTest, Timeout(60000)]
    public IEnumerator K_CutsceneMenu()
    {
        foreach (var k in Keys) PlayerPrefs.DeleteKey(k); yield return Load("V2_Title"); yield return null; Press("开始游戏"); yield return null; yield return null; Assert.AreEqual("V2_Opening", SceneManager.GetActiveScene().name); yield return new WaitForSecondsRealtime(1f);
        var c = R.Find("CutscenePlayer"); var pause = R.Find("PauseMenu"); R.Call(pause, "SetPaused", true); yield return null; CollectionAssert.AreEqual(new[] { "继续", "跳过动画", "设置", "回到主菜单", "退出游戏" }, Buttons); float t = (float)R.Get(c, "played"); yield return new WaitForSecondsRealtime(.4f); Assert.AreEqual(t, (float)R.Get(c, "played")); Assert.IsFalse(((AudioSource)R.Get(c, "effects")).isPlaying); yield return Shot("cut_pause");
        Press("继续"); yield return new WaitForSecondsRealtime(.4f); Assert.Greater((float)R.Get(c, "played"), t); R.Call(pause, "SetPaused", true); yield return null; Press("跳过动画"); yield return new WaitForSecondsRealtime(1f); Assert.AreEqual("V2_1_1", SceneManager.GetActiveScene().name); Assert.AreEqual(1, Time.timeScale);
        // 明亮画面上的菜单，以及真的长按 E
        yield return Load("V2_Truth"); c = R.Find("CutscenePlayer"); R.Call(c, "Open", 4); yield return new WaitForSecondsRealtime(1.5f); pause = R.Find("PauseMenu"); R.Call(pause, "SetPaused", true); yield return null; yield return new WaitForSecondsRealtime(.3f); yield return Shot("cut_pause_bright"); Press("继续"); yield return null;
        var keys = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>(); UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.E)); yield return null; yield return null;
        bool down = UnityEngine.InputSystem.Keyboard.current.eKey.isPressed; yield return new WaitForSecondsRealtime(.5f); if (down) { Assert.AreEqual("V2_Truth", SceneManager.GetActiveScene().name); yield return Shot("cut_skip_hold"); yield return new WaitForSecondsRealtime(1.5f); } UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState()); yield return null;
        if (!down) Assert.Inconclusive("批处理模式下键盘事件没有生效，长按 E 要手动试"); Assert.AreEqual("V2_5_3", SceneManager.GetActiveScene().name);
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator F_Epilogue()
    {
        Pilot.Route = null; yield return Load("V2_Epilogue"); var d = new GameObject("Pilot").AddComponent<Pilot>(); d.path = null; d.hold = 1; Time.timeScale = 4; float until = Time.realtimeSinceStartup + 90; int k = 0; string phase = R.Phase; bool shifted = false;
        while (d && Time.realtimeSinceStartup < until) { if (d.rb.position.x > 5 + 23 * k && k < 5) { yield return Shot("epilogue" + k); k++; } if (d && d.rb.position.x > 40 && !shifted) { shifted = true; R.Set(d.pc, "shiftRequested", true); yield return Ticks(3); Assert.AreEqual(phase, R.Phase); } yield return null; }
        Time.timeScale = 1; Assert.AreEqual("V2_Final", SceneManager.GetActiveScene().name);
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator D_StoryAndSave()
    {
        yield return Load("V2_1_1"); var d = new GameObject("Pilot").AddComponent<Pilot>(); d.path = null;
        R.Set(d.pc, "shiftRequested", true); yield return Ticks(3); Assert.AreEqual("Cold", R.Phase, "shifted before the story allows it");
        Put(d, 40.5f, .05f); yield return Ticks(15); yield return Shot("story_jacket_prompt"); R.Call(R.Find("Interactable"), "Use"); yield return Ticks(20); yield return Shot("story_jacket_on"); Assert.IsFalse((bool)R.Get(R.Find("PlayerAnimatorV2"), "noJacket"));
        Put(d, 68.5f, .05f); yield return Ticks(20); Put(d, 71f, .05f); yield return Ticks(60); Assert.AreEqual("Warm", R.Phase); yield return Shot("story_bridge_warm"); yield return Ticks(130); Assert.AreEqual("Cold", R.Phase); yield return Shot("story_bridge_cold"); Assert.IsTrue((bool)R.Get(d.pc, "ShiftEnabled"));
        Assert.AreEqual("V2_1_1", PlayerPrefs.GetString("v2.scene")); Assert.AreEqual("Checkpoint 3", PlayerPrefs.GetString("v2.checkpoint"));
        yield return Load("V2_Title"); yield return Ticks(5); yield return Shot("ui_title"); GameObject.Find("继续游戏").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return null; yield return null; yield return Ticks(10);
        Assert.AreEqual("V2_1_1", SceneManager.GetActiveScene().name); Assert.AreEqual(68.5f, R.Find("PlayerController").transform.position.x, .6f);
        yield return Load("V2_1_2"); d = new GameObject("Pilot").AddComponent<Pilot>(); d.path = null; Put(d, 35f, .05f); yield return Ticks(20); R.Call(R.Find("Interactable"), "Use"); yield return Ticks(10); yield return Shot("story_clue"); Assert.IsTrue((bool)R.Get(d.pc, "ControlLocked")); R.Call(R.Find("Interactable"), "StopReading"); Assert.IsFalse((bool)R.Get(d.pc, "ControlLocked"));
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator E_Overview([ValueSource(nameof(Levels))] string scene)
    {
        Pilot.Route = null; yield return Load(scene); foreach (var r in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!r.transform.root.name.StartsWith("PhaseSystem")) Assert.IsTrue(r.sprite, r.name + " has no sprite");
        var f = R.Find("CameraFollow"); var b = (Vector2)R.Get(f, "boundsMax"); var a = (Vector2)R.Get(f, "boundsMin"); f.enabled = false; foreach (var u in R.All("StoryUI")) u.gameObject.SetActive(false); var c = Camera.main; c.orthographicSize = (b.y - a.y) / 2;
        for (int p = 0; p < 2; p++) { R.Call(R.Find("PhaseManager"), "SetWorld", Enum.ToObject(Type.GetType("WorldPhase, Assembly-CSharp"), p)); c.transform.position = new Vector3((a.x + b.x) / 2, (a.y + b.y) / 2, -10); yield return Shot(scene + "_all_" + (p == 0 ? "cold" : "warm"), (int)(b.x - a.x) * 20, (int)(b.y - a.y) * 20); }
    }
}
