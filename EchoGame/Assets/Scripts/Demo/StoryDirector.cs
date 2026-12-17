using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Сюжет: вступительная и финальная кат-сцены, реплики по рации во время игры и записки.
// Все тексты собраны здесь, чтобы их было удобно править в одном месте.
public class StoryDirector : MonoBehaviour
{
    public static StoryDirector Instance { get; private set; }

    public int NotesRead { get; private set; }
    public int NotesTotal { get { return notes.Count; } }
    public bool InCutscene { get; private set; }

    static readonly string[,] noteTexts =
    {
        {
            "Журнал бригады Карпова. Лист 1",
            "03:40. Свет моргнул, из тоннеля пошли щелчки. Карпов сказал, что это крысы. Крысы так не щёлкают. " +
            "Одну я разглядел под лампой: глаз у неё нет совсем."
        },
        {
            "Журнал бригады Карпова. Лист 2",
            "Они нас не видят. Миша стоял у колонны в двух шагах от твари, и она прошла мимо. " +
            "Потом он побежал через машинный зал по железу. Больше я его не видел.\n\n" +
            "По металлу не ходить. Если надо, то только крадучись."
        },
        {
            "Журнал бригады Карпова. Лист 3",
            "Ракетница их глушит, проверил сам: попал, и тварь легла секунд на пять. Но на выстрел сбегаются остальные.\n\n" +
            "Горящая ракета на полу тянет их к себе, пока не погаснет. Так я и проскочил к турникетам. " +
            "Кто читает: бросай огонь подальше от себя."
        },
        { "Насосная. 04:19", "Нижний ход затопило. Держись правой стены до первой перемычки, дальше сворачивай на свет." },
        { "На обороте схемы", "Запасной баллон оставил за первой перегородкой. Шипение ящика слышно даже под водой. Открывай медленно." },
        { "Записка Миши", "Карпов ушёл к вагонам. Я слышу его рацию за стеной, а в ответ одни щелчки." },
        { "Депо. Наряд № 17", "Ворота переведены на ручной привод. Подходить со стороны мастерской. При запуске цепь гремит на весь цех." },
        { "Лист из журнала", "Ракетой отвёл двоих в дальний пролёт. Пока они кружили у огня, дошёл до мастерской." },
        { "Карпов", "Нина, если найдёшь листок, проверь запасную шахту. Увёл ребят туда. За нами ворота не закрывай." }
    };

    readonly HashSet<string> said = new HashSet<string>();
    readonly List<StoryNote> notes = new List<StoryNote>();
    GameManager gm;
    DialogueUI ui;
    StoryNote openNote;
    int openedFrame;
    int closedFrame = -1;
    Transform lobby;

    void Awake()
    {
        Instance = this;
        gm = GetComponent<GameManager>();
        ui = gameObject.AddComponent<DialogueUI>();
    }

    void OnEnable()
    {
        EnemyAI.HuntStarted += OnHunt;
        EnemyAI.StunnedByFlare += OnStun;
        FlareGun.Fired += OnFired;
    }

    void OnDisable()
    {
        EnemyAI.HuntStarted -= OnHunt;
        EnemyAI.StunnedByFlare -= OnStun;
        FlareGun.Fired -= OnFired;
    }

    void Start()
    {
        var turnstile = GameObject.Find("Turnstile_1");
        if (turnstile != null) lobby = turnstile.transform;
        CreateNotes();
    }

    // Записками становятся бумажки, которые уже лежат на уровне как декор (paper_1, paper_2, paper_3).
    // Порядок - слева направо, от платформы к вестибюлю, чтобы история читалась по пути.
    void CreateNotes()
    {
        var papers = new List<SpriteRenderer>();

        foreach (var sr in FindObjectsOfType<SpriteRenderer>())
        {
            string n = sr.gameObject.name;
            if (!n.StartsWith("paper_")) continue;
            // По одной странице в каждой части станции.
            float x = sr.transform.position.x;
            if ((n == "paper_1" && x < 8) || (n == "paper_3" && x > 8) ||
                (n == "paper_2" && x > 18)) papers.Add(sr);
        }
        papers.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        for (int i = 0; i < papers.Count && i < noteTexts.GetLength(0); i++)
        {
            var note = papers[i].gameObject.AddComponent<StoryNote>();
            int page = gm.Level * 3 + i;
            note.Init(noteTexts[page, 0], noteTexts[page, 1]);
            notes.Add(note);
        }
    }

    void Update()
    {
        if (InCutscene && Input.GetKeyDown(KeyCode.Escape)) ui.Skip = true;

        if (openNote != null)
        {
            bool close = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space);
            if (close && Time.frameCount != openedFrame) CloseNote();
            return;
        }

        if (!gm.IsPlaying) return;
        var player = gm.player;
        if (player.OnMetal) Once("metal", DialogueUI.Sedov, "Металл гремит под ногами. Тут только крадучись.");
        if (player.InWater) Once("water", DialogueUI.Sedov, "В воде шагов почти не слышно. Зато ноги вязнут.");
        if (gm.Air < 30f) Once("air", DialogueUI.Nina, "По датчику воздуха у тебя на полминуты. Поторопись.");
        if (lobby != null && Vector2.Distance(player.transform.position, lobby.position) < 2.2f)
            Once("lobby", DialogueUI.Nina, "Вижу тебя на камере вестибюля. Проверь лестницу за турникетами.");
    }

    void Once(string key, string who, string text)
    {
        if (said.Add(key)) ui.Radio(new DialogueUI.Line(who, text));
    }

    // ---------- События игры ----------

    void OnHunt(EnemyAI enemy)
    {
        Once("hunt", DialogueUI.Nina, "Это щелчки, как на записи Карпова! Не беги, оно быстрее тебя.");
    }

    void OnStun(EnemyAI enemy)
    {
        Once("stun", DialogueUI.Nina, "Попал? Уходи, пока оно не очнулось.");
    }

    void OnFired()
    {
        Once("shot", DialogueUI.Sedov, "Ну всё, теперь меня слышала вся станция.");
    }

    public void OnCrate()
    {
        Once("crate", DialogueUI.Sedov, "Баллон с воздухом. Ещё немного протяну.");
    }

    public void OnDamage(int healthLeft)
    {
        if (healthLeft > 0) Once("hurt", DialogueUI.Sedov, "Задело. Второй раз может так не повезти.");
    }

    public void OnLose()
    {
        ui.ClearRadio();
        ui.Radio(new DialogueUI.Line(DialogueUI.Nina, "Седов? Седов, приём..."));
    }

    // ---------- Записки ----------

    public void OpenNote(StoryNote note)
    {
        if (!gm.IsPlaying || openNote != null || Time.frameCount == closedFrame) return; // E, которым закрыли записку, не должно открыть её снова
        openNote = note;
        openedFrame = Time.frameCount;
        if (!note.WasRead) NotesRead++;
        note.MarkRead();
        ui.ShowNote(note.Title, note.Text);
        gm.BeginReading();
    }

    public void CloseNote()
    {
        if (openNote == null) return;
        openNote = null;
        closedFrame = Time.frameCount;
        ui.HideNote();
        gm.EndReading();
        if (gm.Level == 0 && NotesRead == 3) Once("notes", DialogueUI.Sedov, "Карпов всё записал. Ракету надо бросать подальше от себя.");
    }

    // ---------- Кат-сцены ----------

    public void PlayIntro(System.Action done)
    {
        StartCoroutine(Intro(done));
    }

    public void PlayOutro(System.Action done)
    {
        StartCoroutine(Outro(done));
    }

    IEnumerator Intro(System.Action done)
    {
        InCutscene = true;
        ui.Skip = false;
        ui.SetLetterbox(true);
        var cam = gm.cameraFollow;
        yield return ui.FadeTo(0, 0.3f);
        yield return null; // Пробел, которым начали игру, не должен сразу пролистать надпись

        if (gm.Level > 0)
        {
            yield return ui.Caption(GameManager.Locations[gm.Level] + (gm.Level == 1 ? "   04:19" : "   04:26"), 1.1f);
            yield return ui.Say(new DialogueUI.Line(DialogueUI.Nina, gm.Level == 1
                ? "Седов, у насосов по пояс воды. Держись синих ламп. У первой перегородки есть баллон."
                : "Впереди мастерская. Ворота открываются вручную. Сначала уведи их от цепи."));
            ui.SetLetterbox(false);
            ui.Skip = false;
            InCutscene = false;
            done();
            yield break;
        }
        yield return ui.Caption("Станция «Эхо». 04:12", 1.2f);
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Nina, "Седов, приём. Это диспетчерская. Слышишь меня?"));
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Sedov, "Слышу. Вход засыпало, я на платформе."));
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Nina, "Вентиляция на «Эхе» стоит. В баллоне у тебя минуты на полторы, попробуй выйти через вестибюль."));

        // Камера на секунду уходит к спящему существу, чтобы игрок увидел угрозу до начала игры.
        EnemyAI sleeper = NearestSleeper();
        if (cam != null && sleeper != null && !ui.Skip) cam.target = sleeper.transform;
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Nina, "Вчера туда спускалась бригада Карпова. Связь пропала, на последней записи одни щелчки."));
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Sedov, "В коридоре кто-то лежит. Не шевелится."));
        if (cam != null) cam.target = gm.player.transform;
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Nina, "Не буди. В аварийном ящике ракетница на два заряда, возьми. И иди тихо."));

        ui.SetLetterbox(false);
        ui.Skip = false;
        InCutscene = false;
        done();
    }

    public void Crossing(System.Action done) => StartCoroutine(Transfer(done));

    IEnumerator Transfer(System.Action done)
    {
        InCutscene = true;
        ui.ClearRadio();
        ui.SetLetterbox(true);
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Sedov, gm.Level == 0 ?
            "Лестница завалена. Внизу служебный проход, оттуда тянет сыростью." :
            "Вижу рельсы. Дальше сухо. Только слышишь, как гудит настил?"));
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Nina, gm.Level == 0 ?
            "Это ход к депо. Смени баллон у двери. В тоннеле воздух на сорок восемь секунд." :
            "Поставь последний баллон. За вагонами ворота, там выход наверх."));
        yield return ui.FadeTo(1, 0.6f);
        done();
    }

    IEnumerator Outro(System.Action done)
    {
        InCutscene = true;
        ui.Skip = false;
        ui.ClearRadio();
        ui.SetLetterbox(true);

        string notesLine = NotesRead == NotesTotal && NotesTotal > 0
            ? "Карпов оставил записку. Ищите бригаду в запасной шахте."
            : NotesRead > 0
                ? "Внизу остались записки бригады Карпова. Прочитал не все."
                : "Их там несколько. Карпова я не нашёл.";

        yield return ui.Say(new DialogueUI.Line(DialogueUI.Nina, "Седов? Слышу тебя без помех. Ты наверху?"));
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Sedov, "Наверху. Дышу."));
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Sedov, notesLine));
        yield return ui.Say(new DialogueUI.Line(DialogueUI.Nina, "Утром спустимся вместе. Отдыхай."));

        ui.Skip = false;
        yield return ui.FadeTo(1f, 0.8f);
        ui.SetLetterbox(false);
        done();
        yield return ui.FadeTo(0f, 0.8f);
        InCutscene = false;
    }

    EnemyAI NearestSleeper()
    {
        EnemyAI best = null;
        float bestDist = float.MaxValue;
        Vector2 from = gm.player.transform.position;
        foreach (var enemy in EnemyAI.All)
        {
            if (!enemy.IsSleeper) continue;
            float dist = ((Vector2)enemy.transform.position - from).sqrMagnitude;
            if (dist < bestDist)
            {
                best = enemy;
                bestDist = dist;
            }
        }
        return best;
    }
}
