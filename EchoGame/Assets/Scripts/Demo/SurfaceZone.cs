using UnityEngine;

public class SurfaceZone : MonoBehaviour
{
    public enum Kind { Metal, Water }
    public Kind kind;

    void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponent<PlayerController>();
        if (player != null) player.EnterSurface(this);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var player = other.GetComponent<PlayerController>();
        if (player != null) player.ExitSurface(this);
    }
}
