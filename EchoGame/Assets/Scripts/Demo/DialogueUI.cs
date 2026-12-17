using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Всё, что нужно для сюжета на экране: субтитры с печатью по буквам,
// чёрные полосы кино, затемнение, надпись по центру и окно записки.
// Интерфейс строится кодом на отдельном Canvas поверх игрового.
public class DialogueUI : MonoBehaviour
{
    public struct Line
    {
        public string who;
        public string text;

        public Line(string who, string text)
        {
            this.who = who;
            this.text = text;
        }
    }

    public const string Nina = "Нина, диспетчер";
    public const string Sedov = "Седов";

    public bool Skip { get; set; }
    public bool NoteOpen { get { return notePanel.activeSelf; } }

    const float CharDelay = 0.028f;
    const float BarHeight = 78f;

    static readonly Color ninaColor = new Color(0.95f, 0.78f, 0.42f);
    static readonly Color sedovColor = new Color(0.8f, 0.86f, 0.95f);

    readonly Queue<Line> radioQueue = new Queue<Line>();
    RectTransform topBar, bottomBar;
    Image fade;
    GameObject subtitleBox;
    Text speakerText, bodyText, captionText;
    GameObject notePanel;
    Text noteTitle, noteBody;
    AudioSource audioSource;
    Coroutine radioRoutine;
    float barTarget, barValue;

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.ignoreListenerPause = true;
        BuildCanvas();
    }

    // Первый большой текст расширяет буферы uGUI. Делаем это до старта таймера.
    public void WarmUp()
    {
        notePanel.SetActive(true);
        subtitleBox.SetActive(true);
        noteTitle.text = speakerText.text = "Журнал бригады Карпова";
        string alphabet = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя. !?,:«»0123456789";
        noteBody.text = alphabet + alphabet + alphabet + alphabet;
        bodyText.text = alphabet + alphabet;
        Canvas.ForceUpdateCanvases();
        subtitleBox.SetActive(false);
        notePanel.SetActive(false);
        EchoAssets.Clip("radio_beep");
        EchoAssets.Clip("type_tick");
        EchoAssets.Clip("paper");
    }

    void Update()
    {
        if (subtitleBox.activeSelf && Time.timeScale == 0) subtitleBox.SetActive(false);
        if (!subtitleBox.activeSelf && radioRoutine != null && Time.timeScale > 0) subtitleBox.SetActive(true);
        if (barValue == barTarget) return;
        barValue = Mathf.MoveTowards(barValue, barTarget, Time.unscaledDeltaTime * BarHeight * 2.5f);
        topBar.sizeDelta = new Vector2(0f, barValue);
        bottomBar.sizeDelta = new Vector2(0f, barValue);
    }

    // ---------- Кат-сцены ----------

    public void SetLetterbox(bool on)
    {
        barTarget = on ? BarHeight : 0f;
    }

    public IEnumerator FadeTo(float alpha, float seconds)
    {
        float start = fade.color.a;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(start, alpha, t / seconds));
            yield return null;
        }
        fade.color = new Color(0f, 0f, 0f, alpha);
    }

    public IEnumerator Caption(string text, float hold)
    {
        captionText.gameObject.SetActive(true);
        yield return Type(captionText, text, CharDelay * 1.6f);
        for (float t = 0f; t < hold && !Skip; t += Time.unscaledDeltaTime) yield return null;
        for (float a = 1f; a > 0f && !Skip; a -= Time.unscaledDeltaTime * 2f)
        {
            captionText.color = new Color(1f, 1f, 1f, a);
            yield return null;
        }
        captionText.gameObject.SetActive(false);
        captionText.color = Color.white;
    }

    // Реплика в кат-сцене: печатается по буквам, дальше - по Пробелу, E или клику.
    public IEnumerator Say(Line line)
    {
        if (Skip) yield break;
        ShowSpeaker(line);
        yield return null; // нажатие, которое запустило сцену, не должно пролистать реплику
        yield return Type(bodyText, line.text, CharDelay);
        if (DemoRoute.Enabled && !Skip) yield return new WaitForSecondsRealtime(1.35f);
        else while (!Skip && !AdvancePressed()) yield return null;
        subtitleBox.SetActive(false);
    }

    // ---------- Рация во время игры ----------

    public void Radio(Line line)
    {
        radioQueue.Enqueue(line);
        if (radioRoutine == null) radioRoutine = StartCoroutine(PlayRadio());
    }

    public void ClearRadio()
    {
        radioQueue.Clear();
        if (radioRoutine != null) StopCoroutine(radioRoutine);
        radioRoutine = null;
        subtitleBox.SetActive(false);
    }

    IEnumerator PlayRadio()
    {
        while (radioQueue.Count > 0)
        {
            Line line = radioQueue.Dequeue();
            ShowSpeaker(line);
            yield return Type(bodyText, line.text, CharDelay);
            yield return new WaitForSeconds(1.4f + line.text.Length * 0.035f);
            subtitleBox.SetActive(false);
            yield return null;
        }
        radioRoutine = null;
    }

    // ---------- Записки ----------

    public void ShowNote(string title, string text)
    {
        noteTitle.text = title;
        noteBody.text = text;
        notePanel.SetActive(true);
        Play("paper", 0.8f);
    }

    public void HideNote()
    {
        notePanel.SetActive(false);
        Play("paper", 0.5f);
    }

    // ---------- Внутреннее ----------

    void ShowSpeaker(Line line)
    {
        subtitleBox.SetActive(true);
        speakerText.text = line.who.ToUpper();
        speakerText.color = line.who == Sedov ? sedovColor : ninaColor;
        bodyText.text = "";
        if (line.who != Sedov) Play("radio_beep", 0.5f);
    }

    IEnumerator Type(Text target, string text, float delay)
    {
        var line = (RevealedText)target;
        line.Visible = 0;
        target.text = text;
        for (int i = 1; i <= text.Length; i++)
        {
            while (Time.timeScale == 0) yield return null;
            if (Skip || AdvancePressed())
            {
                line.Visible = int.MaxValue;
                yield return null; // чтобы то же нажатие не перелистнуло следующую реплику
                yield break;
            }
            line.Visible = i;
            if (i % 3 == 0 && text[i - 1] != ' ') Play("type_tick", 0.12f);
            for (float t = 0; t < delay; t += Time.deltaTime) yield return null;
        }
    }

    bool AdvancePressed()
    {
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) ||
               Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
    }

    void Play(string clipName, float volume)
    {
        var clip = EchoAssets.Clip(clipName);
        if (clip != null) audioSource.PlayOneShot(clip, volume);
    }

    void BuildCanvas()
    {
        var canvasGo = new GameObject("StoryCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        Transform root = canvasGo.transform;

        Sprite round = EchoAssets.FindUiSprite("ui_round");

        topBar = Box(root, "LetterboxTop", null, Color.black, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        bottomBar = Box(root, "LetterboxBottom", null, Color.black, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);

        var fadeRect = Box(root, "Fade", null, new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        fade = fadeRect.GetComponent<Image>();
        fade.raycastTarget = false;

        // Субтитры: плашка внизу по центру, имя говорящего и текст.
        var box = Box(root, "Subtitles", round, new Color(0.03f, 0.03f, 0.05f, 0.82f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(780f, 122f));
        subtitleBox = box.gameObject;
        speakerText = Label(box, "Speaker", EchoAssets.TitleFont, 17, TextAnchor.UpperLeft, ninaColor);
        Place(speakerText.rectTransform, new Vector2(24f, -12f), new Vector2(-24f, -12f), 24f);
        bodyText = Label(box, "Text", EchoAssets.Font, 21, TextAnchor.UpperLeft, Color.white);
        Place(bodyText.rectTransform, new Vector2(24f, -40f), new Vector2(-24f, -40f), 60f);
        subtitleBox.SetActive(false);

        captionText = Label(root, "Caption", EchoAssets.TitleFont, 40, TextAnchor.MiddleCenter, Color.white);
        captionText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        captionText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        captionText.rectTransform.sizeDelta = new Vector2(0f, 80f);
        captionText.gameObject.SetActive(false);

        // Записка: «лист бумаги» по центру экрана.
        var note = Box(root, "Note", round, new Color(0.87f, 0.83f, 0.73f, 0.97f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 420f));
        notePanel = note.gameObject;
        noteTitle = Label(note, "Title", EchoAssets.TitleFont, 26, TextAnchor.UpperLeft, new Color(0.35f, 0.2f, 0.12f));
        Place(noteTitle.rectTransform, new Vector2(40f, -32f), new Vector2(-40f, -32f), 36f);
        noteBody = Label(note, "Body", EchoAssets.Font, 21, TextAnchor.UpperLeft, new Color(0.14f, 0.12f, 0.1f));
        noteBody.lineSpacing = 1.15f;
        Place(noteBody.rectTransform, new Vector2(40f, -84f), new Vector2(-40f, -84f), 270f);
        var noteHint = Label(note, "Hint", EchoAssets.Font, 16, TextAnchor.LowerRight, new Color(0.35f, 0.28f, 0.2f));
        noteHint.text = "E - закрыть";
        noteHint.rectTransform.anchorMin = new Vector2(0f, 0f);
        noteHint.rectTransform.anchorMax = new Vector2(1f, 0f);
        noteHint.rectTransform.pivot = new Vector2(0.5f, 0f);
        noteHint.rectTransform.anchoredPosition = new Vector2(-36f, 22f);
        noteHint.rectTransform.sizeDelta = new Vector2(0f, 24f);
        notePanel.SetActive(false);
    }

    static RectTransform Box(Transform parent, string name, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.AddComponent<Image>();
        image.sprite = sprite;
        if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    static Text Label(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<RevealedText>();
        text.font = font;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    // Растягивает текст по ширине родителя с отступами и задаёт высоту.
    static void Place(RectTransform rect, Vector2 left, Vector2 right, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left.x, left.y - height);
        rect.offsetMax = new Vector2(right.x, right.y);
    }
}
