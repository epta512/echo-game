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
        yield return new WaitForSecondsRealtime(Film ? 9 : 1);
        Snap("menu");
        yield return null;
        game.StartIntro();
        if (!Film) GetComponent<DialogueUI>().Skip = true;
        yield return new WaitUntil(() => game.IsPlaying);
        Debug.Log("ROUTE start " + Screen.width + "x" + Screen.height);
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
        yield return new WaitForSecondsRealtime(Film ? 7 : 0.3f);
        game.SetPause(false);
        yield return Walk(21.3f, 8.15f);
        FireAt(24, 11);
        yield return Walk(22.7f, 8.15f, true);
        yield return Walk(24.95f, 6.4f, true);
        if (!Film) GetComponent<DialogueUI>().Skip = true;
        yield return new WaitUntil(() => game.endPanel.activeSelf);
        yield return new WaitForSecondsRealtime(1);
        Snap("end");
        Debug.Log("ROUTE end " + game.endTitle.text + " health=" + game.Health + " air=" + game.Air);
        yield return new WaitForSecondsRealtime(Film ? 7 : 1);
        Application.Quit();
    }

    void Snap(string label)
    {
        Debug.Log("ROUTE " + label + " " + player.transform.position);
        if (!Film) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.temporaryCachePath, label + Screen.height + ".png"));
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
