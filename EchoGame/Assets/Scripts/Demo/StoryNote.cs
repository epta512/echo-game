using UnityEngine;
using UnityEngine.Rendering.Universal;

// Записка на полу. Слабо светится, пока её не прочитали. E рядом - открыть.
// Скрипт вешается кодом (StoryDirector) на бумажки из декора уровня.
public class StoryNote : MonoBehaviour
{
    const float ReadDistance = 0.55f;

    public string Title { get; private set; }
    public string Text { get; private set; }
    public bool WasRead { get; private set; }

    Transform player;
    Light2D glow;
    bool near;

    public void Init(string title, string text)
    {
        Title = title;
        Text = text;
    }

    void Start()
    {
        player = GameManager.Instance.player.transform;
        glow = EchoAssets.CreateLight(transform.position, new Color(1f, 0.9f, 0.65f), 0.7f, 0.9f, transform);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        bool nowNear = gm.IsPlaying && Vector2.Distance(player.position, transform.position) < ReadDistance;

        if (nowNear != near)
        {
            near = nowNear;
            gm.SetHint(near ? "E - прочитать записку" : "");
        }

        if (glow != null && !WasRead) glow.intensity = 0.6f + 0.3f * Mathf.Sin(Time.time * 2.5f);
        if (near && Input.GetKeyDown(KeyCode.E)) StoryDirector.Instance.OpenNote(this);
    }

    public void MarkRead()
    {
        WasRead = true;
        if (glow != null) glow.intensity = 0.25f;
    }
}
