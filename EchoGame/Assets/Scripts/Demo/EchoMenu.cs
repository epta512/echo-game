using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EchoMenu : MonoBehaviour
{
    static readonly Color Gold = new Color32(242, 199, 107, 255);
    static readonly Color Ink = new Color32(9, 15, 22, 255);
    GameManager game;
    GameObject settings, loading;
    Text volume, fullscreen, destination;
    RectTransform progress;
    CanvasGroup fade;
    public bool ShowingSettings => settings.activeSelf;

    public void Build(GameManager manager)
    {
        game = manager;
        if (EventSystem.current == null)
            new GameObject("Ввод", typeof(EventSystem), typeof(StandaloneInputModule));
        var root = game.startPanel.transform.parent;
        if (!root.TryGetComponent<GraphicRaycaster>(out _)) root.gameObject.AddComponent<GraphicRaycaster>();
        foreach (Transform child in game.startPanel.transform) child.gameObject.SetActive(false);
        game.startPanel.GetComponent<Image>().color = new Color(0.01f, 0.03f, 0.055f, 0.34f);
        var home = Panel(game.startPanel.transform, "Станция", -325, 0, 480, 880, Ink);
        var left = home.transform;
        Panel(left, "Линия", -201, 202, 4, 117, Gold);
        Label(left, "МЕТРО    /    ЛИНИЯ  04", -16, 252, 320, 16, Gold);
        Label(left, "Э Х О", -17, 177, 320, 93, Color.white, true);
        Button(left, "Продолжить    /    " + GameManager.Locations[GameManager.LastLevel], 0, 72, 400,
            () => game.SelectLevel(GameManager.LastLevel), true);
        Label(left, "ВЫБОР УРОВНЯ", 0, 10, 396, 15, Gold);
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            Button(left, "0" + (i + 1) + "     " + GameManager.Locations[i], 0, -40 - 58 * i, 400,
                () => game.SelectLevel(index));
        }
        Button(left, "Настройки", -74, -236, 252, ShowSettings);
        Button(left, "Выход", 133, -236, 134, () => Application.Quit());
        var right = Panel(game.startPanel.transform, "Инструкция", 253, -155, 504, 267,
            new Color(0.02f, 0.04f, 0.065f, 0.83f)).transform;
        Label(right, "НЕ ШУМИ", 0, 95, 434, 25, Gold, true);
        Label(right, "Существо внутри круга слышит тебя.", 0, 53, 434, 20, Color.white);
        Label(right, "WASD    Идти       Shift    Бежать       C    Красться\nМышь    Фонарь       ПКМ / F    Выстрел\nE    Ящик, записка или ворота       Esc    Пауза", 0, -21, 434, 18, Color.white);
        Label(right, "Пробел    Новая игра         P    Прототип", 0, -99, 434, 17, Gold);

        Button(game.pausePanel.transform, "Настройки", 0, -157, 250, ShowSettings);
        settings = Panel(root, "Настройки", 0, 0, 3000, 2200, Ink);
        var parent = settings.transform;
        Label(parent, "НАСТРОЙКИ", 0, 183, 476, 44, Gold, true);
        volume = Label(parent, "", -87, 62, 300, 22, Color.white);
        Button(parent, "–", 117, 62, 69, () => game.ChangeVolume(-0.1f));
        Button(parent, "+", 204, 62, 69, () => game.ChangeVolume(0.1f));
        fullscreen = Button(parent, "", 0, -17, 476, ToggleScreen);
        Button(parent, "Назад", 0, -151, 476, CloseSettings, true);
        settings.SetActive(false);
        loading = Panel(root, "Загрузка", 0, 0, 3000, 2200, Ink);
        destination = Label(loading.transform, "", 0, 38, 620, 46, Color.white, true);
        Label(loading.transform, "ЗАГРУЗКА", 0, 105, 620, 16, Gold);
        progress = (RectTransform)Panel(loading.transform, "Путь", -310, -42, 620, 4, Gold).transform;
        progress.pivot = new Vector2(0, 0.5f);
        loading.SetActive(false);
        fade = game.startPanel.AddComponent<CanvasGroup>();
        fade.alpha = 0;
        Refresh();
    }

    void Update()
    {
        if (game.InMenu) fade.alpha = Mathf.MoveTowards(fade.alpha, 1, Time.unscaledDeltaTime * 2);
    }

    public void Loading(string title, float fraction)
    {
        loading.SetActive(true);
        destination.text = title;
        progress.localScale = new Vector3(fraction, 1, 1);
    }

    public void ShowSettings()
    {
        settings.SetActive(true);
        Refresh();
    }

    public void CloseSettings()
    {
        settings.SetActive(false);
        PlayerPrefs.Save();
    }

    void ToggleScreen()
    {
        bool on = PlayerPrefs.GetInt("echo.full", Screen.fullScreen ? 1 : 0) == 0;
        PlayerPrefs.SetInt("echo.full", on ? 1 : 0);
        Screen.fullScreen = on;
        Refresh();
    }

    public void Refresh()
    {
        volume.text = "Громкость    " + Mathf.RoundToInt(AudioListener.volume * 100) + "%";
        fullscreen.text = "Полный экран     " + (PlayerPrefs.GetInt("echo.full", Screen.fullScreen ? 1 : 0) == 1 ? "Вкл" : "Выкл");
    }

    static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    static GameObject Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        return image.gameObject;
    }

    static Text Label(Transform parent, string title, float x, float y, float w, int size, Color color, bool heading = false)
    {
        var label = Rect(parent, "Текст", x, y, w, 2 * size).gameObject.AddComponent<Text>();
        label.raycastTarget = false;
        label.font = heading ? EchoAssets.TitleFont : EchoAssets.Font;
        label.text = title;
        label.fontSize = size;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.alignment = TextAnchor.MiddleLeft;
        label.color = color;
        return label;
    }

    static Text Button(Transform parent, string title, float x, float y, float w, UnityAction click, bool primary = false)
    {
        var button = Panel(parent, title, x, y, w, 50, Color.white).AddComponent<Button>();
        button.targetGraphic = button.GetComponent<Image>();
        var colors = button.colors;
        colors.normalColor = primary ? Gold : new Color32(28, 41, 52, 255);
        colors.highlightedColor = primary ? new Color32(255, 227, 155, 255) : new Color32(64, 87, 97, 255);
        colors.pressedColor = new Color32(165, 126, 67, 255);
        colors.selectedColor = colors.normalColor;
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(click);
        var label = Label(button.transform, title, 0, 0, w - 32, 19, primary ? Ink : Color.white);
        if (w < 150) label.alignment = TextAnchor.MiddleCenter;
        return label;
    }
}
