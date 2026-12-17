using System.Collections;
using UnityEngine;

// Запуск только с -echoDemo. Тот же Rigidbody2D, расход воздуха и урон, что у игрока.
public class DemoRoute : MonoBehaviour
{
    static bool Flag(string key) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), key) >= 0;
    public static readonly bool Enabled = Flag("-echoDemo");
    public static readonly bool Film = Flag("-echoFilm");
    PlayerController player;
    GameManager game;
    FlareGun gun;

    IEnumerator Start()
    {
        game = GetComponent<GameManager>();
        player = game.player;
        player.scripted = true;
        player.routeAim = Vector2.right;
        gun = player.GetComponent<FlareGun>();
        if (game.InMenu)
        {
            yield return new WaitForSecondsRealtime(Film ? 9 : 1);
            Snap("menu");
            yield return null;
            if (Flag("-depot") || Flag("-tunnel") || Film)
            {
                game.SelectLevel(Flag("-depot") ? 2 : Flag("-tunnel") ? 1 : 0);
                yield break;
            }
            game.StartIntro();
        }
        if (!Film) GetComponent<DialogueUI>().Skip = true;
        yield return new WaitUntil(() => game.IsPlaying);
        Debug.Log("ROUTE start " + Screen.width + "x" + Screen.height);
#if DEVELOPMENT_BUILD
        if (Flag("-echoProfile"))
        {
            StartCoroutine(Profile());
        }
#endif
        if (Flag("-echoChase") && game.Level == 0) yield return Chase();
        else if (game.Level == 0) yield return Station();
        else if (game.Level == 1) yield return Tunnel();
        else yield return Depot();
        if (!Film) GetComponent<DialogueUI>().Skip = true;
        yield return new WaitUntil(() => game.endPanel.activeSelf);
        yield return new WaitForSecondsRealtime(1);
        Snap("end");
        Debug.Log("ROUTE end " + game.endTitle.text + " health=" + game.Health + " air=" + game.Air);
        yield return new WaitForSecondsRealtime(Film || Flag("-echoChase") ? 8 : 1);
        Application.Quit();
    }

    // Отдельный дубль погони. Пытаемся бежать рядом с патрулём вместо скрытного прохода.
    IEnumerator Chase()
    {
        yield return Walk(3.8f, 1.6f, false, true);
        yield return Walk(5, 3.2f);
        yield return Walk(9, 3.2f, false, true);
        for (int i = 0; i < 10 && game.IsPlaying; i++)
        {
            yield return Walk(16, 3.35f, false, true);
            yield return Walk(8.7f, 3.35f, false, true);
        }
    }

    IEnumerator Station()
    {
        yield return Walk(3.8f, 5);
        var story = StoryDirector.Instance;
        foreach (var paper in FindObjectsOfType<StoryNote>())
            if (Vector2.Distance(player.transform.position, paper.transform.position) < 0.55f)
                story.OpenNote(paper);
        yield return new WaitForSecondsRealtime(0.3f);
        Snap("note");
        yield return new WaitForSecondsRealtime(Film ? 6 : 0.3f);
        story.CloseNote();
        yield return Walk(4, 10.4f, false, true);
        Snap("hud");
        yield return Walk(8.7f, 10.4f);
        yield return Walk(10, 10.4f, true);
        var target = GameObject.Find("Enemy_1").transform.position;
        FireAt(target.x, target.y);
        yield return new WaitForSeconds(0.6f);
        Snap("shot");
        yield return Walk(18.6f, 10.4f, true);
        game.SetPause(true);
        yield return new WaitForSecondsRealtime(0.3f);
        Snap("pause");
        if (Film)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            var menu = GetComponent<EchoMenu>();
            menu.ShowSettings();
            game.ChangeVolume(-0.1f);
            yield return new WaitForSecondsRealtime(3);
            game.ChangeVolume(0.1f);
            menu.CloseSettings();
        }
        yield return new WaitForSecondsRealtime(Film ? 2.5f : 0.3f);
        game.SetPause(false);
        yield return Walk(21.3f, 8.15f);
        FireAt(24, 11);
        yield return Walk(22.7f, 8.15f, true);
        yield return Walk(24.95f, 6.4f, true);
        Snap("station");
    }

    IEnumerator Tunnel()
    {
        yield return Walk(4.5f, 9.6f);
        Snap("water");
        yield return Walk(9.8f, 9.6f);
        yield return Walk(9.8f, 6);
        GameObject.Find("Crate_1").GetComponent<Crate>().Open();
        Snap("air");
        yield return Walk(9.8f, 2.8f);
        yield return Walk(16.3f, 2.8f);
        FireAt(17, 7);
        yield return Walk(16.3f, 9.8f);
        yield return Walk(21.7f, 9.8f);
        yield return Walk(24.95f, 6.4f, true);
        Snap("tunnel");
    }

    IEnumerator Depot()
    {
        yield return Walk(3, 4.4f, true);
        yield return Walk(14.5f, 4.4f, true);
        Snap("depot");
        yield return Walk(14.5f, 6.4f, true);
        FireAt(15, 11);
        yield return Walk(18, 6.4f, true);
        yield return Walk(22.25f, 6.4f, true);
        Snap("gate");
        yield return null;
        FindObjectOfType<DepotGate>().Open();
        yield return new WaitForSeconds(0.65f);
        yield return Walk(25, 6.4f, false, true);
    }

#if DEVELOPMENT_BUILD
    IEnumerator Profile()
    {
        yield return new WaitForSeconds(1);
        string file = System.IO.Path.Combine(Application.temporaryCachePath, game.gameObject.scene.name + ".raw");
        UnityEngine.Profiling.Profiler.logFile = file;
        UnityEngine.Profiling.Profiler.enableBinaryLog = true;
        UnityEngine.Profiling.Profiler.enabled = true;
        yield return new WaitForSecondsRealtime(9);
        UnityEngine.Profiling.Profiler.enabled = false;
        UnityEngine.Profiling.Profiler.enableBinaryLog = false;
        UnityEngine.Profiling.Profiler.logFile = "";
        Debug.Log("PROFILE " + file);
        Application.Quit();
    }
#endif

    void Snap(string label)
    {
        Debug.Log("ROUTE " + label + " " + player.transform.position + " t=" + Time.realtimeSinceStartup);
        if (!Film && !Flag("-echoProfile") && !Flag("-echoChase")) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.temporaryCachePath, label + Screen.height + ".png"));
    }

    void FireAt(float x, float y)
    {
        player.routeAim = new Vector2(x, y) - (Vector2)player.transform.position;
        gun.TryFire(player.routeAim);
    }

    IEnumerator Walk(float x, float y, bool sneak = false, bool run = false)
    {
        Vector2 target = new Vector2(x, y);
        player.routeRun = run;
        player.routeSneak = sneak;
        float deadline = Time.time + 25;
        while (game.IsPlaying && Vector2.Distance(player.transform.position, target) > 0.08f)
        {
            if (Time.time > deadline)
            {
                Debug.LogError("ROUTE blocked " + player.transform.position + " -> " + target);
                Application.Quit(1);
                yield break;
            }
            player.routeDirection = target - (Vector2)player.transform.position;
            player.routeAim = player.routeDirection;
            yield return null;
        }
        player.routeDirection = Vector2.zero;
    }
}
