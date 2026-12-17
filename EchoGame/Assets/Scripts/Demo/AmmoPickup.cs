using UnityEngine;

public class AmmoPickup : MonoBehaviour
{
    public static void Place(Vector2 at)
    {
        var item = new GameObject("Сигнальная ракета");
        item.transform.position = at;
        var sprite = item.AddComponent<SpriteRenderer>();
        sprite.sprite = EchoAssets.Sprite("flare", 105);
        sprite.sharedMaterial = EchoAssets.FxMaterial;
        sprite.sortingOrder = 4;
        item.transform.rotation = Quaternion.Euler(0, 0, 35);
        EchoAssets.CreateLight(at, new Color(1, 0.35f, 0.15f), 0.85f, 1.4f, item.transform);
        item.layer = LayerMask.NameToLayer("Ignore Raycast");
        var trigger = item.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 0.38f;
        item.AddComponent<AmmoPickup>();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.TryGetComponent(out FlareGun gun) && gun.Collect()) Destroy(gameObject);
    }
}
