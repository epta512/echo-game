using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public static readonly string[] Locations = { "Станция «Эхо»", "Затопленный тоннель", "Депо" };
    public static int LastLevel => Mathf.Clamp(PlayerPrefs.GetInt("echo.level", 0), 0, 2);
    public int Level { get; private set; }
    static bool autoStart;
    public bool InMenu => gameState == GameState.Start;
    public bool IsPaused => gameState == GameState.Paused;

    public float startAir = 120f;
    public int maxHealth = 3;
    public PlayerController player;
    public CameraFollow cameraFollow;

    [Header("UI")]
    public Text airText;
    public Image airFill;
    public Image[] hearts;
    public Image screenFlash;
    public Text modeText;
    public Text hintText;
    public Text messageText;
    public Image noiseFill;
    public GameObject startPanel;
    public GameObject pausePanel;
    public GameObject endPanel;
    public Text endTitle;
    public Text endStats;

    [Header("Sound")]
    public AudioClip hurtClip;
    public AudioClip winClip;

    [HideInInspector] public int wakeups;

    public bool IsPlaying { get { return gameState == GameState.Playing; } }
    public float Air { get { return air; } }
    public int Health { get { return health; } }

    enum GameState { Start, Cutscene, Playing, Reading, Paused, Ended }
    GameState gameState;
    float air;
    float playTime;
    float messageTimer;
    float flash;
    Text startHint;
    GameObject hud;
    int health;
    int damage;
    bool hasPrototype;
    AudioSource audioSource;
    StoryDirector story;
    FlareGun flareGun;
    Text flareText;
    Text notesText;

    // Последние показанные значения: текст интерфейса меняется, только когда число изменилось,
    // а не каждый кадр (каждая новая строка - это мусор для сборщика).
    int shownAir = -1;
    int shownHealth = -1;
    int shownFlares = -1;
    int shownNotes = -1;
    int shownModeKey = -1;

    void Awake()
    {
        Instance = this;
        Level = Mathf.Clamp(gameObject.scene.buildIndex, 0, 2);
        audioSource = GetComponent<AudioSource>();
        Application.targetFrameRate = 60;
        AudioListener.volume = PlayerPrefs.GetFloat("volume", 1f);

        // Новые системы подключаются кодом, поэтому сцену для них менять не нужно.
        // Если компонент уже добавлен в инспекторе, второй не создаётся.
        story = GetComponent<StoryDirector>();
        if (story == null) story = gameObject.AddComponent<StoryDirector>();
        if (GetComponent<DangerFX>() == null) gameObject.AddComponent<DangerFX>();
        flareGun = player.GetComponent<FlareGun>();
        if (flareGun == null) flareGun = player.gameObject.AddComponent<FlareGun>();
    }

    void Start()
    {
        Time.timeScale = 1;
        if (DemoRoute.Enabled) gameObject.AddComponent<DemoRoute>();
        air = startAir;
        health = maxHealth;
        gameState = GameState.Start;
        hasPrototype = Application.CanStreamedLevelBeLoaded("Prototype");
        SetPanelText(startPanel, "StartHint", hasPrototype ? "Пробел - начать     P - прототип механики     Esc - выход" : "Пробел - начать     Esc - выход");
        SetPanelText(startPanel, "Authors", "Тураев А. А. - гейм-дизайн     Егоров А. С. - программирование\nБахуринская В. В. - звук     Есютина Я. О. - графика");
        startPanel.transform.Find("Subtitle").GetComponent<Text>().text =
            "1   Станция        2   Тоннель        3   Депо        Enter   Продолжить";
        UpdatePauseHint();
        SetDeepText(startPanel.transform, "Label_E", "ящик или записка");
        SetDeepText(startPanel.transform, "Label_МЫШЬ", "фонарик, ПКМ - ракетница");
        startHint = startPanel.transform.Find("StartHint").GetComponent<Text>();
        startPanel.SetActive(true);
        pausePanel.SetActive(false);
        endPanel.SetActive(false);
        player.canMove = false;
        messageText.text = "";
        hud = airText.transform.parent.parent.gameObject;
        BuildExtraHud();
        if (Level == 0)
        {
            AmmoPickup.Place(new Vector2(16.8f, 10.4f));
            AmmoPickup.Place(new Vector2(16.8f, 3.2f));
        }
        else AmmoPickup.Place(Level == 1 ? new Vector2(12, 2.8f) : new Vector2(14.5f, 4.4f));
        if (autoStart)
        {
            autoStart = false;
            StartIntro();
        }
        endStats.rectTransform.sizeDelta = new Vector2(800, 150);
        endStats.fontSize = 20;
        endPanel.transform.Find("Card").GetComponent<RectTransform>().sizeDelta = new Vector2(660, 160);
        pausePanel.transform.Find("Hint").GetComponent<RectTransform>().sizeDelta = new Vector2(980, 100);
        UpdateUI();
    }

    void Update()
    {
        switch (gameState)
        {
            case GameState.Start:
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Alpha1)) SelectLevel(0);
                if (Input.GetKeyDown(KeyCode.Alpha2)) SelectLevel(1);
                if (Input.GetKeyDown(KeyCode.Alpha3)) SelectLevel(2);
                if (Input.GetKeyDown(KeyCode.Return)) SelectLevel(LastLevel);
                if (Input.GetKeyDown(KeyCode.P) && hasPrototype) SceneManager.LoadScene("Prototype");
                if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
                break;
            case GameState.Playing:
                if (Input.GetKeyDown(KeyCode.Escape)) { SetPause(true); break; }
                air -= Time.deltaTime;
                playTime += Time.deltaTime;
                if (air <= 0f)
                {
                    air = 0f;
                    EndGame(false, "Кончился воздух");
                }
                break;
            case GameState.Paused:
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space)) SetPause(false);
                if (Input.GetKeyDown(KeyCode.R)) Restart();
                if (Input.GetKeyDown(KeyCode.Q)) Menu();
                if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) ChangeVolume(-0.1f);
                if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) ChangeVolume(0.1f);
                break;
            case GameState.Ended:
                if (Input.GetKeyDown(KeyCode.Space)) Restart();
                if (Input.GetKeyDown(KeyCode.P) && hasPrototype) SceneManager.LoadScene("Prototype");
                if (Input.GetKeyDown(KeyCode.Escape)) Menu();
                break;
            // Cutscene и Reading: ввод обрабатывает StoryDirector
        }

        if (hud.activeSelf != IsPlaying) hud.SetActive(IsPlaying);
        if (gameState == GameState.Start)
            startHint.color = new Color(0.95f, 0.78f, 0.42f, 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f));

        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f) messageText.text = "";
        }

        UpdateUI();
    }

    public void SelectLevel(int index)
    {
        if (!InMenu || index < 0 || index >= Locations.Length) return;
        if (index == Level) StartIntro();
        else Load(index, true);
    }

    public void Menu() => Load(0, false);

    void Load(int index, bool play)
    {
        Time.timeScale = 1;
        autoStart = play;
        SceneManager.LoadScene(index);
    }

    public void StartIntro()
    {
        if (!DemoRoute.Enabled)
        {
            PlayerPrefs.SetInt("echo.level", Level);
            PlayerPrefs.Save();
        }
        gameState = GameState.Cutscene;
        startPanel.SetActive(false);
        story.PlayIntro(StartGame);
    }

    public void StartGame()
    {
        gameState = GameState.Playing;
        player.canMove = true;
        StartCoroutine(StartMessages());
    }

    IEnumerator StartMessages()
    {
        ShowMessage(Level == 0 ? "Пройди к турникетам" : Level == 1 ?
            "Ищи проход между насосами" : "Подойди к воротам и нажми E", 4f);
        yield return new WaitForSeconds(4.5f);
        if (IsPlaying) ShowMessage("ПКМ или F - ракетница. Зарядов: " + flareGun.ammo, 4f);
    }

    public void SetPause(bool paused)
    {
        if (paused ? !IsPlaying : gameState != GameState.Paused) return;
        player.canMove = !paused;
        gameState = paused ? GameState.Paused : GameState.Playing;
        pausePanel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
    }

    // Пока открыта записка, игра стоит на паузе, но без меню паузы.
    public void BeginReading()
    {
        gameState = GameState.Reading;
        player.canMove = false;
        Time.timeScale = 0f;
    }

    public void EndReading()
    {
        gameState = GameState.Playing;
        player.canMove = true;
        Time.timeScale = 1f;
    }

    void ChangeVolume(float delta)
    {
        AudioListener.volume = Mathf.Clamp01(Mathf.Round((AudioListener.volume + delta) * 10f) / 10f);
        PlayerPrefs.SetFloat("volume", AudioListener.volume);
        UpdatePauseHint();
    }

    void UpdatePauseHint()
    {
        SetPanelText(pausePanel, "Hint", "Esc - продолжить     R - заново     Q - в меню\n" +
                                         "- / + громкость: " + Mathf.RoundToInt(AudioListener.volume * 100f) + "%");
    }

    public void Restart() => Load(Level, true);

    void UpdateUI()
    {
        bool lowAir = air < 20f;
        int airSeconds = Mathf.CeilToInt(air);
        if (airSeconds != shownAir)
        {
            shownAir = airSeconds;
            airText.text = airSeconds + " с";
            airText.color = lowAir ? new Color(1f, 0.4f, 0.35f) : Color.white;
            airFill.color = lowAir ? new Color(1f, 0.38f, 0.32f) : new Color(0.45f, 0.9f, 0.85f);
        }
        airFill.fillAmount = Mathf.Clamp01(air / startAir);

        if (health != shownHealth)
        {
            shownHealth = health;
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].color = i < health ? new Color(1f, 0.35f, 0.32f) : new Color(1f, 1f, 1f, 0.15f);
        }

        flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 1.2f);
        float pulse = lowAir && gameState == GameState.Playing ? 0.18f + 0.12f * Mathf.Sin(Time.time * 5f) : 0f;
        screenFlash.color = new Color(0.8f, 0.05f, 0.05f, Mathf.Max(flash, pulse));

        noiseFill.fillAmount = player.Noise / 100f;
        noiseFill.color = player.Noise < 30f ? new Color(0.5f, 0.72f, 1f) : player.Noise < 60f ? new Color(1f, 0.82f, 0.4f) : new Color(1f, 0.38f, 0.32f);

        // Строка режима собирается заново только при смене режима или пола.
        int modeKey = (int)player.Move * 3 + (player.OnMetal ? 1 : player.InWater ? 2 : 0);
        if (modeKey != shownModeKey)
        {
            shownModeKey = modeKey;
            string surface = player.OnMetal ? " (металл)" : player.InWater ? " (вода)" : "";
            modeText.text = player.Mode + surface;
        }

        if (flareText != null && flareGun.ammo != shownFlares)
        {
            shownFlares = flareGun.ammo;
            flareText.text = flareGun.ammo + " / " + FlareGun.Capacity;
            flareText.color = flareGun.ammo > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        }
        if (notesText != null && story.NotesTotal > 0 && story.NotesRead != shownNotes)
        {
            shownNotes = story.NotesRead;
            notesText.text = "записки " + story.NotesRead + "/" + story.NotesTotal;
        }
    }

    // Плашка справа сверху: сколько осталось ракет и сколько записок найдено.
    void BuildExtraHud()
    {
        Canvas canvas = messageText.canvas;
        if (canvas == null) return;

        var panel = new GameObject("FlarePanel", typeof(RectTransform));
        panel.transform.SetParent(hud.transform, false);
        var rect = (RectTransform)panel.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-20f, -20f);
        rect.sizeDelta = new Vector2(150f, 78f);
        var bg = panel.AddComponent<Image>();
        bg.sprite = EchoAssets.FindUiSprite("ui_round");
        if (bg.sprite != null && bg.sprite.border != Vector4.zero) bg.type = Image.Type.Sliced;
        bg.color = new Color(0.03f, 0.03f, 0.05f, 0.6f);
        bg.raycastTarget = false;

        var icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
        icon.transform.SetParent(panel.transform, false);
        icon.sprite = EchoAssets.Sprite("icon_flare", 100f);
        icon.color = new Color(1f, 0.45f, 0.35f);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 1f);
        icon.rectTransform.anchoredPosition = new Vector2(34f, -26f);
        icon.rectTransform.sizeDelta = new Vector2(30f, 30f);
        icon.raycastTarget = false;

        flareText = HudText(panel.transform, EchoAssets.TitleFont, 26, new Vector2(58f, -10f), new Vector2(84f, 34f));
        notesText = HudText(panel.transform, EchoAssets.Font, 15, new Vector2(18f, -48f), new Vector2(124f, 22f));
        notesText.color = new Color(1f, 1f, 1f, 0.7f);
    }

    Text HudText(Transform parent, Font font, int size, Vector2 position, Vector2 boxSize)
    {
        var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.fontSize = size;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = Color.white;
        text.raycastTarget = false;
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = new Vector2(0f, 1f);
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = boxSize;
        return text;
    }

    public void AddAir(float seconds)
    {
        air += seconds;
        ShowMessage("+" + seconds + " с воздуха", 2f);
        story.OnCrate();
    }

    public void DamagePlayer()
    {
        if (gameState != GameState.Playing) return;
        health--;
        damage++;
        if (hurtClip != null) audioSource.PlayOneShot(hurtClip);
        player.ResetNoise();
        flash = 0.6f;
        if (cameraFollow != null) cameraFollow.Shake(0.25f);
        if (health <= 0) EndGame(false, "Тебя услышали");
        else ShowMessage("Существо задело тебя!", 2f);
        story.OnDamage(health);
    }

    public void Win()
    {
        if (gameState != GameState.Playing) return;
        if (winClip != null) audioSource.PlayOneShot(winClip);
        gameState = GameState.Cutscene;
        player.canMove = false;
        if (Level < 2) story.Crossing(() => Load(Level + 1, true));
        else story.PlayOutro(() => EndGame(true, "Ты выбрался наверх"));
    }

    void EndGame(bool won, string title)
    {
        gameState = GameState.Ended;
        player.canMove = false;
        endPanel.SetActive(true);
        endTitle.text = title;
        endTitle.color = won ? new Color(0.5f, 0.85f, 0.6f) : new Color(1f, 0.4f, 0.35f);
        endStats.text = "Время: " + Mathf.RoundToInt(playTime) + " с     Потеряно жизней: " + damage + "\n" +
                        "Погонь: " + wakeups + "     Ракет выпущено: " + flareGun.Shots + "\n" +
                        "Записок найдено: " + story.NotesRead + " из " + story.NotesTotal;
        SetPanelText(endPanel, "Hint", hasPrototype ? "Пробел - заново     P - прототип     Esc - в меню" : "Пробел - заново     Esc - в меню");
        if (!won) story.OnLose();
    }

    void SetPanelText(GameObject panel, string childName, string text)
    {
        Transform child = panel.transform.Find(childName);
        if (child != null) child.GetComponent<Text>().text = text;
    }

    // Ищет текст по имени во всех вложенных объектах панели (подписи клавиш в меню лежат глубоко).
    static void SetDeepText(Transform root, string childName, string text)
    {
        foreach (var label in root.GetComponentsInChildren<Text>(true))
            if (label.gameObject.name == childName) label.text = text;
    }

    public void ShowMessage(string text, float time)
    {
        messageText.text = text;
        messageTimer = time;
    }

    public void SetHint(string text)
    {
        hintText.text = text;
    }
}
