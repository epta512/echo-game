using UnityEngine;
using UnityEngine.Rendering.Universal;

public class Crate : MonoBehaviour
{
    public float airBonus = 20f;
    public Sprite openSprite;
    public AudioClip openClip;
    public Light2D glow;

    bool opened;
    bool playerNear;
    PlayerController player;

    void Update()
    {
        if (!playerNear || opened) return;
        if (Input.GetKeyDown(KeyCode.E)) Open();
    }

    void Open()
    {
        opened = true;
        GetComponent<SpriteRenderer>().sprite = openSprite;
        if (glow != null) glow.enabled = false;
        player.AddNoise(player.IsSneaking() ? 4f : 10f);
        if (openClip != null) AudioSource.PlayClipAtPoint(openClip, transform.position, 0.6f);
        GameManager.Instance.AddAir(airBonus);
        GameManager.Instance.SetHint("");
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var p = other.GetComponent<PlayerController>();
        if (p == null || opened) return;
        player = p;
        playerNear = true;
        GameManager.Instance.SetHint("E - открыть ящик (с зажатой C тише)");
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() == null) return;
        playerNear = false;
        GameManager.Instance.SetHint("");
    }
}
