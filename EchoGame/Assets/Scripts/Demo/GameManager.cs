using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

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

    enum GameState { Start, Playing, Paused, Ended }
    GameState gameState;
    float air;
    float playTime;
    float messageTimer;
    float flash;
    Text startHint;
    int health;
    int damage;
    bool hasPrototype;
    AudioSource audioSource;

    void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();
    }

    void Start()
    {
        air = startAir;
        health = maxHealth;
        gameState = GameState.Start;
        hasPrototype = Application.CanStreamedLevelBeLoaded("Prototype");
        SetPanelText(startPanel, "StartHint", hasPrototype ? "Пробел - начать     P - прототип механики     Esc - выход" : "Пробел - начать     Esc - выход");
        SetPanelText(pausePanel, "Hint", "Esc - продолжить     R - заново     Q - выход");
        SetPanelText(startPanel, "Authors", "Тураев А. А. - гейм-дизайн     Егоров А. С. - программирование\nБахуринская В. В. - звук     Есютина Я. О. - графика");
        startHint = startPanel.transform.Find("StartHint").GetComponent<Text>();
        startPanel.SetActive(true);
        pausePanel.SetActive(false);
        endPanel.SetActive(false);
        player.canMove = false;
        messageText.text = "";
        UpdateUI();
    }

    void Update()
    {
        switch (gameState)
        {
            case GameState.Start:
                if (Input.GetKeyDown(KeyCode.Space)) StartGame();
                if (Input.GetKeyDown(KeyCode.P) && hasPrototype) SceneManager.LoadScene("Prototype");
                if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
                break;
            case GameState.Playing:
                if (Input.GetKeyDown(KeyCode.Escape)) SetPause(true);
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
                if (Input.GetKeyDown(KeyCode.Q)) Application.Quit();
                break;
            case GameState.Ended:
                if (Input.GetKeyDown(KeyCode.Space)) Restart();
                if (Input.GetKeyDown(KeyCode.P) && hasPrototype) SceneManager.LoadScene("Prototype");
                if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
                break;
        }

        if (gameState == GameState.Start)
            startHint.color = new Color(0.95f, 0.78f, 0.42f, 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f));

        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            if (messageTimer <= 0f) messageText.text = "";
        }

        UpdateUI();
    }

    void StartGame()
    {
        gameState = GameState.Playing;
        startPanel.SetActive(false);
        player.canMove = true;
        ShowMessage("Доберись до выхода в вестибюле", 4f);
    }

    void SetPause(bool paused)
    {
        gameState = paused ? GameState.Paused : GameState.Playing;
        pausePanel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
    }

    void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void UpdateUI()
    {
        bool lowAir = air < 20f;
        airText.text = Mathf.CeilToInt(air) + " с";
        airText.color = lowAir ? new Color(1f, 0.4f, 0.35f) : Color.white;
        airFill.fillAmount = Mathf.Clamp01(air / startAir);
        airFill.color = lowAir ? new Color(1f, 0.38f, 0.32f) : new Color(0.45f, 0.9f, 0.85f);
        for (int i = 0; i < hearts.Length; i++)
            hearts[i].color = i < health ? new Color(1f, 0.35f, 0.32f) : new Color(1f, 1f, 1f, 0.15f);

        flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 1.2f);
        float pulse = lowAir && gameState == GameState.Playing ? 0.18f + 0.12f * Mathf.Sin(Time.time * 5f) : 0f;
        screenFlash.color = new Color(0.8f, 0.05f, 0.05f, Mathf.Max(flash, pulse));

        noiseFill.fillAmount = player.Noise / 100f;
        noiseFill.color = player.Noise < 30f ? new Color(0.5f, 0.72f, 1f) : player.Noise < 60f ? new Color(1f, 0.82f, 0.4f) : new Color(1f, 0.38f, 0.32f);
        string surface = player.SurfaceName();
        modeText.text = player.Mode + (surface != "" ? " (" + surface + ")" : "");
    }

    public void AddAir(float seconds)
    {
        air += seconds;
        ShowMessage("+" + seconds + " с воздуха", 2f);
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
    }

    public void Win()
    {
        if (gameState != GameState.Playing) return;
        if (winClip != null) audioSource.PlayOneShot(winClip);
        EndGame(true, "Ты выбрался наверх");
    }

    void EndGame(bool won, string title)
    {
        gameState = GameState.Ended;
        player.canMove = false;
        endPanel.SetActive(true);
        endTitle.text = title;
        endTitle.color = won ? new Color(0.5f, 0.85f, 0.6f) : new Color(1f, 0.4f, 0.35f);
        endStats.text = "Время: " + Mathf.RoundToInt(playTime) + " с\n" +
                        "Существа охотились: " + wakeups + " раз\n" +
                        "Потеряно жизней: " + damage;
        SetPanelText(endPanel, "Hint", hasPrototype ? "Пробел - заново     P - прототип     Esc - выход" : "Пробел - заново     Esc - выход");
    }

    void SetPanelText(GameObject panel, string childName, string text)
    {
        Transform child = panel.transform.Find(childName);
        if (child != null) child.GetComponent<Text>().text = text;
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
