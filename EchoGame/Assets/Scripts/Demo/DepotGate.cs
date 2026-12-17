using UnityEngine;

public class DepotGate : MonoBehaviour
{
    bool opened, near;
    public void Open()
    {
        if (opened || !near || !GameManager.Instance.IsPlaying) return;
        opened = true;
        GameManager.Instance.SetHint("");
        GameManager.Instance.player.AddNoise(30);
        GetComponent<BoxCollider2D>().enabled = false;
        GetComponent<AudioSource>().Play();
    }

    void Update()
    {
        var game = GameManager.Instance;
        if (!game.IsPlaying) return;
        if (opened)
        {
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(23, 8.6f), 2 * Time.deltaTime);
            return;
        }
        bool inRange = Vector2.Distance(transform.position, game.player.transform.position) < 1.15f;
        if (near != inRange) game.SetHint(inRange ? "E  Открыть ворота  (+30 шума)" : "");
        near = inRange;
        if (Input.GetKeyDown(KeyCode.E)) Open();
    }
}
