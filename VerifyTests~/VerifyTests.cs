using System; using System.Collections; using System.IO; using System.Reflection; using System.Text;
using NUnit.Framework; using UnityEngine; using UnityEngine.SceneManagement; using UnityEngine.TestTools;

[DefaultExecutionOrder(-100)]
public class Driver : MonoBehaviour
{
    public string path = ""; public int tick, deaths, lead; public float lastX; public StringBuilder log = new StringBuilder();
    public MonoBehaviour pc; public Rigidbody2D rb;
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    public void Set(string f, object v) => pc.GetType().GetField(f, F).SetValue(pc, v);
    void FixedUpdate()
    {
        if (path == null) return;
        if (tick > 0 && Mathf.Abs(rb.position.x - lastX) > 2f) { deaths++; log.AppendLine("DEATH/RESPAWN at tick " + tick + " from x=" + lastX); }
        lastX = rb.position.x;
        int i = (tick + lead) / 5, a = i < path.Length ? path[i] - 'a' : 2;
        Set("moveInput", a % 3 - 1f);
        if ((a / 3 & 1) == 1 && rb.linearVelocityY < 5f) Set("jumpRequested", true);
        if ((a / 6 & 1) == 1 && (tick + lead) % 5 == 0) Set("shiftRequested", true);
        if (tick % 5 == 0) log.AppendLine(tick + " " + rb.position.x.ToString("F3") + " " + rb.position.y.ToString("F3") + " " + (char)('a' + a));
        tick++;
    }
}

public class VerifyTests
{
    static readonly string[] Paths = { "cccccccccccccccccfcccccccccccccccfccccccccfcccccccccccccfcccccccccccccccccccfcccccccccccfcccccccfcccccccccfcccccccccccc", "ccccccccccccccccicccccccccccccccccccccccccccicccccccccfccccifcccccccccccccccccccccccccccccccciccccccccccccccccccccccccc", "cccccccccccfcccccccccfccccccciccfcccccccicfccccccccccccclccccifcccciccfcccciccfcccccccccccccccccccccccccfcccccccicccccfcccccccccccccc", "cccccccccccccfcccccciccccccccccccccciccccccfccccccicccccccccccccccccfcccccccccccccccccfcccccccccccicccccccfcccccciccccccccccccccccc", "cccccccccccccfcccccciccccccficcccccccccccccfcccccccccfcccccciccccfccccccicccfcccccciccccfccccccccccccccccccccficccccicccccccccccccccccc", "cccccccccccccccicccccccccciccccfciccidaaaacccccccccccccccciccccccccccccccccccccccccccccclccccifcccciccccfcccccccccccicccccccccccicccccccccccccccc", "cccccccccfccccccicccccccclcccccciccccccccccccccccccccccccccfcccccccccccfccccccicccfcccccciccfccccccccccccciccccccciccccccccccficccccccccccccc", "cccccccccccciccccccccccccccccccccccccccccccccccciccccccccccfccccccccccccccifcccccccccfccccccciccccfcccccccccccfccccifcccccccccccccccccccccccccccccccccccccccc", "cccccccccccccfcccccccccccccccfcccccccccccccciccccccccccccfccccccicccfcccccicccccfcccciccccfcccccciccccccccccccccccccccccccccfccccccccccccccciccccccccccccfcccccccccccccccccccciccccccccccficccccccc", "ccccccccfcccccccaaaaccicccccciccccccccccfcccccccaaaaagaaaaagccccicccccccccccccccfcccccccaaaaagacccciccccccccccciccccccccccccccciccccccccccficccccccccccccfcccccccccfcccccccicfcccccccccccicccccccccccccc" };
    static string Out => Environment.GetEnvironmentVariable("SHIFT_VERIFY_OUT");
    static readonly int[] Levels = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
    const BindingFlags P = BindingFlags.Public | BindingFlags.Instance;
    static MonoBehaviour Find(string t) => (MonoBehaviour)UnityEngine.Object.FindAnyObjectByType(Type.GetType(t + ", Assembly-CSharp"));
    static string Phase() => Find("PhaseManager").GetType().GetProperty("CurrentPhase", P).GetValue(Find("PhaseManager")).ToString();
    static void SetPhase(int p) { var m = Find("PhaseManager"); m.GetType().GetMethod("SetWorld").Invoke(m, new[] { Enum.ToObject(Type.GetType("WorldPhase, Assembly-CSharp"), p) }); }
    static Driver Drive(string path)
    {
        var d = new GameObject("Driver").AddComponent<Driver>(); d.pc = Find("PlayerController"); d.rb = d.pc.GetComponent<Rigidbody2D>(); d.path = path; return d;
    }
    static IEnumerator Shot(string name, int w, int h)
    {
        var c = Camera.main; var rt = new RenderTexture(w, h, 24); c.targetTexture = rt; yield return null; yield return null; yield return null;
        var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old;
        File.WriteAllBytes(Path.Combine(Out, name + ".png"), t.EncodeToPNG()); c.targetTexture = null;
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator A_Playthrough([ValueSource(nameof(Levels))] int n)
    {
        string scene = "Level" + n.ToString("00"), next = n < 10 ? "Level" + (n + 1).ToString("00") : "Complete"; string all = ""; bool won = false;
        foreach (int lead in new[] { 2, 1, 3, 0 })
        {
            Time.timeScale = 1; SceneManager.LoadScene(scene); yield return null; yield return null;
            var d = Drive(Paths[n - 1]); d.lead = lead; var log = d.log; int limit = Paths[n - 1].Length * 5 + 300, deaths = 0, shot = Paths[n - 1].Length * 5 / 4, k = 0; Time.timeScale = 4;
            while (d && d.tick < limit)
            {
                deaths = d.deaths;
                if (lead == 2 && d.tick > shot * (k + 1) && k < 3) { k++; Time.timeScale = 0; yield return Shot(scene + "_play" + k, 960, 540); Time.timeScale = 4; }
                yield return null;
            }
            Time.timeScale = 1; won = SceneManager.GetActiveScene().name == next && deaths == 0; all += "lead " + lead + " won=" + won + " deaths=" + deaths + "\n" + log; if (won) break;
        }
        File.WriteAllText(Path.Combine(Out, scene + "_path.txt"), all); Assert.IsTrue(won, "no lead reached " + next + " without dying, see " + scene + "_path.txt");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator B_Screens([ValueSource(nameof(Levels))] int n)
    {
        string scene = "Level" + n.ToString("00"); SceneManager.LoadScene(scene); yield return null; yield return null;
        yield return Shot(scene + "_view_cold", 960, 540); SetPhase(1); yield return Shot(scene + "_view_warm", 960, 540);
        var f = Find("CameraFollow"); var T = f.GetType(); var N = BindingFlags.NonPublic | BindingFlags.Instance;
        var a = (Vector2)T.GetField("boundsMin", N).GetValue(f); var b = (Vector2)T.GetField("boundsMax", N).GetValue(f); f.enabled = false;
        var c = Camera.main; c.orthographicSize = (b.y - a.y) / 2; c.transform.position = new Vector3((a.x + b.x) / 2, (a.y + b.y) / 2, -10);
        int w = (int)(b.x - a.x) * 16, h = (int)(b.y - a.y) * 16;
        yield return Shot(scene + "_all_warm", w, h); SetPhase(0); yield return Shot(scene + "_all_cold", w, h);
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator C_SpikesAndPitsRespawn()
    {
        foreach (string scene in new[] { "Level04", "Level02" })
        {
            SceneManager.LoadScene(scene); yield return null; yield return null; var d = Drive(new string('c', 80)); float end = Time.fixedTime + 15;
            while (d.deaths == 0 && Time.fixedTime < end) yield return null;
            Assert.AreEqual(1, d.deaths, d.log.ToString()); Assert.Less(d.rb.position.x, 5f); Assert.IsNotNull(GameObject.Find("Death Effect"), "no death effect");
            for (int i = 0; i < 60; i++) yield return new WaitForFixedUpdate(); Assert.IsNull(GameObject.Find("Death Effect"), "death effect not removed");
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator D_BlockedShift()
    {
        SceneManager.LoadScene("Level02"); yield return null; yield return null; var d = Drive(null);
        d.rb.position = new Vector2(25.2f, 0.6f); for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual("Cold", Phase()); d.Set("shiftRequested", true); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
        Assert.AreEqual("Cold", Phase(), "shifted into a wall"); yield return Shot("blocked_shift", 960, 540);
        SceneManager.LoadScene("Level08"); yield return null; yield return null; d = Drive(null);
        d.rb.position = new Vector2(9.2f, 0.6f); for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
        d.Set("shiftRequested", true); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); Assert.AreEqual("Cold", Phase(), "shifted inside a no-shift zone");
        d.rb.position = new Vector2(5f, 0.6f); for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
        d.Set("shiftRequested", true); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); Assert.AreEqual("Warm", Phase(), "lock not released after leaving the zone");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator E_MusicAndMenus()
    {
        SceneManager.LoadScene("Level01"); yield return null; yield return null; yield return new WaitForSecondsRealtime(3f);
        float t = Find("GameManager").GetComponent<AudioSource>().time; SceneManager.LoadScene("Level01"); yield return null; yield return null;
        float u = Find("GameManager").GetComponent<AudioSource>().time; TestContext.WriteLine("music " + t + " -> " + u);
        SceneManager.LoadScene("Title"); yield return null; yield return null; var m = Find("TitleMenu"); m.GetType().GetMethod("StartGame").Invoke(m, null); yield return null; yield return null;
        Assert.AreEqual("Level01", SceneManager.GetActiveScene().name);
        if (t > 0.5f) Assert.GreaterOrEqual(u, t - 0.5f, "music restarted");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator F_UiScreens()
    {
        foreach (string scene in new[] { "Title", "Complete", "Level01" })
        {
            SceneManager.LoadScene(scene); yield return null; yield return null;
            if (scene == "Level01") { var p = Find("PauseMenu"); p.GetType().GetMethod("SetPaused", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, new object[] { true }); }
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = Camera.main; c.planeDistance = 1; c.sortingOrder = 100; }
            yield return Shot("ui_" + scene, 960, 540); Time.timeScale = 1;
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator G_AudioAndArtBound()
    {
        SceneManager.LoadScene("Level06"); yield return null; yield return null; var g = Find("GameManager"); var N = BindingFlags.NonPublic | BindingFlags.Instance;
        foreach (string f in new[] { "jump", "land", "shift", "blocked", "death", "openDoor", "levelClear" }) Assert.IsNotNull(g.GetType().GetField(f, N).GetValue(g) as AudioClip, f);
        Assert.AreEqual("Afterglow", g.GetComponent<AudioSource>().clip.name);
        foreach (var r in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!r.transform.root.name.StartsWith("PhaseSystem")) Assert.IsTrue(r.sprite, r.name + " has no sprite");
    }
}
