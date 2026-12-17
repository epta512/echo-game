using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PrototypeGame : MonoBehaviour
{
    [Header("Air")]
    public float timeLimit = 24f;

    [Header("Speed, px/s: sneak / walk / run")]
    public float speedSneak = 55f;
    public float speedWalk = 105f;
    public float speedRun = 190f;

    [Header("Noise per second: sneak / walk / run")]
    public float noiseUpSneak = 0f;
    public float noiseUpWalk = 14f;
    public float noiseUpRun = 34f;
    public float noiseDecay = 8f;

    [Header("Door noise spike")]
    public float doorSpikeSneak = 5f;
    public float doorSpikeWalk = 15f;
    public float doorSpikeRun = 25f;

    [Header("Hearing and creature")]
    public float hearFactor = 4.5f;
    public float hearMin = 15f;
    public float enemyHuntSpeed = 200f;
    public float enemyBackSpeed = 90f;
    public float giveUpAfter = 3f;
    public float playerR = 11f;
    public float enemyR = 14f;

    const float W = 1280f, H = 640f;
    readonly List<Rect> walls = new List<Rect>();
    Vector2[] doors = { new Vector2(410, 320), new Vector2(890, 320) };
    Rect exitRect = new Rect(1200, 260, 60, 120);
    Vector2 enemyPost = new Vector2(650, 320);
    Vector2 playerStart = new Vector2(70, 320);

    enum Phase { Ready, Play, End }
    enum Mode { Idle, Sneak, Walk, Run }
    enum EState { Sleep, Hunt, Back }
    enum Result { None, Win, Caught, Timeout }

    Phase phase;
    float t, left, noise, lost;
    Vector2 p, prevP, e;
    Mode mode;
    EState es;
    bool[] doorsDone = new bool[2];
    float tSneak, tWalk, tRun, maxNoise;
    int wakeups;
    Result result;
    int runs, wins;
    float firstStart = -1f;

    float inX, inY;
    bool inRun, inSneak, inStart, inRestart, inAnyMove, inBack;

    Transform playerT, enemyT, ringT;
    SpriteRenderer playerR_, enemyR_, ringR_;
    Camera cam;
    GUIStyle sLabel, sBig, sSmall;
    Texture2D white;

    void Start()
    {
        white = new Texture2D(1, 1);
        white.SetPixel(0, 0, Color.white);
        white.Apply();
        SetupCamera();
        BindScene();
        NewRun();
    }

    void SetupCamera()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.067f, 0.07f, 0.078f);
        cam.transform.position = new Vector3(6.4f, 3.2f, -10f);
        cam.transform.rotation = Quaternion.identity;
    }

    static Vector3 ToWorld(float x, float y, float z = 0f)
    {
        return new Vector3(x / 100f, (H - y) / 100f, z);
    }

    static Vector2 ToPx(Vector3 w) { return new Vector2(w.x * 100f, H - w.y * 100f); }

    static Rect RectPx(Renderer r)
    {
        var b = r.bounds;
        return new Rect(b.min.x * 100f, H - b.max.y * 100f, b.size.x * 100f, b.size.y * 100f);
    }

    void BindScene()
    {
        walls.Clear();
        var wl = transform.Find("Walls");
        if (wl != null) foreach (var r in wl.GetComponentsInChildren<SpriteRenderer>()) walls.Add(RectPx(r));

        var dr = transform.Find("Doors");
        if (dr != null && dr.childCount >= 2)
        {
            var list = new List<Vector2>();
            foreach (Transform d in dr) list.Add(ToPx(d.position));
            list.Sort((x, y) => x.x.CompareTo(y.x));
            doors = new[] { list[0], list[1] };
        }

        var ex = transform.Find("Exit");
        if (ex != null && ex.GetComponent<SpriteRenderer>() != null) exitRect = RectPx(ex.GetComponent<SpriteRenderer>());

        enemyT = transform.Find("Creature");
        playerT = transform.Find("Player");
        ringT = transform.Find("NoiseRing");
        enemyR_ = enemyT.GetComponent<SpriteRenderer>();
        playerR_ = playerT.GetComponent<SpriteRenderer>();
        ringR_ = ringT.GetComponent<SpriteRenderer>();
        enemyPost = ToPx(enemyT.position);
        playerStart = ToPx(playerT.position);
        enemyT.localScale = Vector3.one * (enemyR * 2f / 100f);
        playerT.localScale = Vector3.one * (playerR * 2f / 100f);
    }

    void NewRun()
    {
        phase = Phase.Ready;
        t = 0f;
        left = timeLimit;
        p = playerStart;
        prevP = p;
        noise = 0f;
        mode = Mode.Idle;
        e = enemyPost;
        es = EState.Sleep;
        lost = 0f;
        doorsDone[0] = doorsDone[1] = false;
        tSneak = tWalk = tRun = maxNoise = 0f;
        wakeups = 0;
        result = Result.None;
    }

    void StartRun()
    {
        if (phase != Phase.Ready) return;
        phase = Phase.Play;
        if (firstStart < 0f) firstStart = Time.realtimeSinceStartup;
    }

    void Restart()
    {
        NewRun();
        phase = Phase.Play;
        if (firstStart < 0f) firstStart = Time.realtimeSinceStartup;
    }

    void Finish(Result r)
    {
        phase = Phase.End;
        result = r;
        runs++;
        if (r == Result.Win) wins++;
    }

    void ReadInput()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) { inX = inY = 0f; inRun = inSneak = inStart = inRestart = inAnyMove = false; return; }
        inX = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
        inY = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
        inRun = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
        inSneak = k.cKey.isPressed || k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed;
        inStart = k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame;
        inRestart = k.rKey.wasPressedThisFrame;
        inBack = k.escapeKey.wasPressedThisFrame;
#else
        inX = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        inY = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        inRun = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        inSneak = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        inStart = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
        inRestart = Input.GetKeyDown(KeyCode.R);
        inBack = Input.GetKeyDown(KeyCode.Escape);
#endif
        inAnyMove = Mathf.Abs(inX) > 0.01f || Mathf.Abs(inY) > 0.01f;
    }

    void Update()
    {
        ReadInput();
        float dt = Mathf.Min(0.05f, Time.deltaTime);

        if (phase == Phase.Ready && (inStart || inAnyMove)) StartRun();
        else if (phase == Phase.End && inStart) Restart();
        if (inRestart) Restart();
        if (inBack)
        {
            if (Application.CanStreamedLevelBeLoaded("Demo")) UnityEngine.SceneManagement.SceneManager.LoadScene("Demo");
            else Application.Quit();
            return;
        }

        Step(dt);
        UpdateVisuals();
    }

    void Step(float dt)
    {
        if (phase != Phase.Play) return;
        t += dt;
        left -= dt;

        bool moving = inAnyMove;
        Mode m = !moving ? Mode.Idle : inSneak ? Mode.Sneak : inRun ? Mode.Run : Mode.Walk;
        mode = m;
        prevP = p;
        if (moving)
        {
            var dir = new Vector2(inX, inY).normalized;
            float v = m == Mode.Sneak ? speedSneak : m == Mode.Run ? speedRun : speedWalk;
            p += new Vector2(dir.x, -dir.y) * v * dt;
            PushOut(ref p, playerR);
            float up;
            if (m == Mode.Sneak) { tSneak += dt; up = noiseUpSneak; }
            else if (m == Mode.Run) { tRun += dt; up = noiseUpRun; }
            else { tWalk += dt; up = noiseUpWalk; }
            noise += up * dt;
        }
        noise = Mathf.Clamp(noise - noiseDecay * dt, 0f, 100f);
        maxNoise = Mathf.Max(maxNoise, noise);

        for (int i = 0; i < doors.Length; i++)
        {
            var d = doors[i];
            if (!doorsDone[i] && (prevP.x - d.x) * (p.x - d.x) <= 0f && Mathf.Abs(p.y - d.y) < 60f && moving)
            {
                doorsDone[i] = true;
                float spike = m == Mode.Sneak ? doorSpikeSneak : m == Mode.Run ? doorSpikeRun : doorSpikeWalk;
                noise = Mathf.Min(100f, noise + spike);
            }
        }

        float dist = Vector2.Distance(e, p);
        bool hearing = noise >= hearMin && dist < noise * hearFactor;
        if (es == EState.Sleep || es == EState.Back)
        {
            if (hearing) { es = EState.Hunt; lost = 0f; wakeups++; }
        }
        else if (es == EState.Hunt)
        {
            if (hearing) lost = 0f; else lost += dt;
            if (lost > giveUpAfter) es = EState.Back;
        }
        if (es == EState.Hunt) MoveEnemy(p, enemyHuntSpeed, dt);
        else if (es == EState.Back)
        {
            MoveEnemy(enemyPost, enemyBackSpeed, dt);
            if (Vector2.Distance(e, enemyPost) < 4f) es = EState.Sleep;
        }

        if (dist < playerR + enemyR) { Finish(Result.Caught); return; }
        if (p.x > exitRect.x && p.y > exitRect.y && p.y < exitRect.y + exitRect.height) { Finish(Result.Win); return; }
        if (left <= 0f) { left = 0f; Finish(Result.Timeout); }
    }

    int RoomOf(float x) { return x < doors[0].x ? 0 : (x < doors[1].x ? 1 : 2); }

    void MoveEnemy(Vector2 target, float speed, float dt)
    {
        Vector2 goal = target;
        int ra = RoomOf(e.x), rb = RoomOf(target.x);
        if (ra != rb) goal = doors[ra < rb ? ra : ra - 1];
        Vector2 diff = goal - e;
        float d = diff.magnitude;
        if (d > 1f)
        {
            float step = Mathf.Min(speed * dt, d);
            e += diff / d * step;
        }
    }

    void PushOut(ref Vector2 o, float r)
    {
        foreach (var w in walls)
        {
            float cx = Mathf.Clamp(o.x, w.x, w.x + w.width);
            float cy = Mathf.Clamp(o.y, w.y, w.y + w.height);
            float dx = o.x - cx, dy = o.y - cy;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d < r)
            {
                if (d <= 0.0001f) { o.x += r; continue; }
                o.x = cx + dx / d * r;
                o.y = cy + dy / d * r;
            }
        }
    }

    void UpdateVisuals()
    {
        cam.orthographicSize = Mathf.Max(3.2f, 6.4f / Mathf.Max(0.1f, cam.aspect));

        playerT.position = ToWorld(p.x, p.y, 0f);
        enemyT.position = ToWorld(e.x, e.y, 0f);
        enemyR_.color = es == EState.Hunt ? new Color(0.9f, 0.22f, 0.18f)
                      : es == EState.Back ? new Color(0.66f, 0.28f, 0.25f)
                      : new Color(0.42f, 0.16f, 0.15f);

        float radius = noise * hearFactor;
        bool showRing = noise >= hearMin;
        ringR_.enabled = showRing;
        if (showRing)
        {
            ringT.position = ToWorld(p.x, p.y, 0f);
            ringT.localScale = Vector3.one * (radius * 2f / 100f);
        }
    }

    void EnsureStyles()
    {
        if (sLabel != null) return;
        sLabel = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleLeft };
        sBig = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        sSmall = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
    }

    void Bar(float x, float y, float w, float h, float frac, Color c)
    {
        GUI.color = new Color(0.16f, 0.17f, 0.19f);
        GUI.DrawTexture(new Rect(x, y, w, h), white);
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(frac), h), white);
        GUI.color = Color.white;
    }

    void Text(string s, Rect r, GUIStyle st, Color c)
    {
        GUI.color = c;
        GUI.Label(r, s, st);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        if (white == null) return;
        EnsureStyles();
        float s = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float vw = Screen.width / s, vh = 720f;

        Text("ШУМ", new Rect(20, vh - 78, 100, 20), sLabel, new Color(0.54f, 0.57f, 0.6f));
        Color nc = noise < 30f ? new Color(0.44f, 0.66f, 1f) : noise < 60f ? new Color(0.94f, 0.75f, 0.35f) : new Color(0.94f, 0.36f, 0.31f);
        Bar(20, vh - 56, 220, 14, noise / 100f, nc);
        string[] names = { "стоишь", "крадёшься", "идёшь", "бежишь" };
        Text(names[(int)mode], new Rect(250, vh - 60, 160, 22), sLabel, new Color(0.54f, 0.57f, 0.6f));

        Text("ВОЗДУХ", new Rect(vw - 260, 20, 240, 20), sLabel, new Color(0.54f, 0.57f, 0.6f));
        Bar(vw - 260, 44, 220, 14, left / timeLimit, left < 6f ? new Color(0.94f, 0.36f, 0.31f) : new Color(0.5f, 0.78f, 0.6f));
        Text(left.ToString("0.0") + " с", new Rect(vw - 260, 62, 220, 22), sLabel, new Color(0.8f, 0.82f, 0.84f));

        Text("WASD / стрелки - идти    Shift - бежать (громко)    C или Ctrl - красться (тихо)",
            new Rect(0, vh - 28, vw, 22), sSmall, new Color(0.6f, 0.63f, 0.67f));

        if (phase == Phase.Ready)
        {
            Overlay(vw, vh, 0.78f);
            Text("ЭХО", new Rect(0, 180, vw, 70), sBig, new Color(0.91f, 0.93f, 0.94f));
            Text("Прототип механики «Шум»", new Rect(0, 250, vw, 26), sSmall, new Color(0.54f, 0.57f, 0.6f));
            Text("Дойди до выхода справа. В центральной комнате спит существо.", new Rect(0, 310, vw, 26), sSmall, new Color(0.8f, 0.82f, 0.84f));
            Text("Чем громче ты двигаешься, тем дальше тебя слышно (круг вокруг игрока).", new Rect(0, 340, vw, 26), sSmall, new Color(0.8f, 0.82f, 0.84f));
            Text("Воздух ограничен: слишком тихо - не успеешь.", new Rect(0, 370, vw, 26), sSmall, new Color(0.8f, 0.82f, 0.84f));
            Text("Нажми Пробел или любую клавишу движения   ·   " + (Application.CanStreamedLevelBeLoaded("Demo") ? "Esc - демо-версия игры" : "Esc - выход"), new Rect(0, 430, vw, 26), sSmall, new Color(0.94f, 0.75f, 0.35f));
        }
        else if (phase == Phase.End)
        {
            Overlay(vw, vh, 0.82f);
            string title = result == Result.Win ? "Выбрался" : result == Result.Caught ? "Тебя поймали" : "Кончился воздух";
            Text(title, new Rect(0, 130, vw, 70), sBig, result == Result.Win ? new Color(0.5f, 0.78f, 0.6f) : new Color(0.94f, 0.36f, 0.31f));
            float tot = tSneak + tWalk + tRun;
            if (tot <= 0f) tot = 1f;
            string share = Mathf.RoundToInt(tSneak / tot * 100f) + "% / " + Mathf.RoundToInt(tWalk / tot * 100f) + "% / " + Mathf.RoundToInt(tRun / tot * 100f) + "%";
            float played = firstStart < 0f ? 0f : Time.realtimeSinceStartup - firstStart;
            string[,] rows =
            {
                { "Время забега", t.ToString("0.0") + " с" },
                { "Крался / шёл / бежал", share },
                { "Пик шума", Mathf.RoundToInt(maxNoise) + " / 100" },
                { "Существо просыпалось", wakeups + " раз" },
                { "Забегов / побед", runs + " / " + wins },
                { "Время в игре", Mathf.RoundToInt(played) + " с" }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float y = 220 + i * 34;
                GUI.color = new Color(0.54f, 0.57f, 0.6f);
                GUI.Label(new Rect(vw / 2 - 320, y, 300, 28), rows[i, 0], new GUIStyle(sLabel) { alignment = TextAnchor.MiddleRight, fontSize = 17 });
                GUI.color = new Color(0.91f, 0.93f, 0.94f);
                GUI.Label(new Rect(vw / 2 + 20, y, 300, 28), rows[i, 1], new GUIStyle(sLabel) { fontSize = 17, fontStyle = FontStyle.Bold });
                GUI.color = Color.white;
            }
            Text("Пробел или R - ещё раз", new Rect(0, 460, vw, 30), sSmall, new Color(0.94f, 0.75f, 0.35f));
        }
    }

    void Overlay(float vw, float vh, float alpha)
    {
        GUI.color = new Color(0.03f, 0.035f, 0.04f, alpha);
        GUI.DrawTexture(new Rect(0, 0, vw, vh), white);
        GUI.color = Color.white;
    }
}
