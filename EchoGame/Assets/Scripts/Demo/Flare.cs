using UnityEngine;
using UnityEngine.Rendering.Universal;

// Сигнальная ракета. Сначала летит, потом лежит на полу и горит.
// Попала в существо - оглушает его. Горит на полу - шипит, и существа рядом идут на звук.
public class Flare : MonoBehaviour
{
    const float Speed = 7f;
    const float MaxDistance = 6f;
    const float HitRadius = 0.35f;
    const float StunTime = 5f;
    const float BurnTime = 9f;
    const float LureRadius = 3.5f;

    static readonly RaycastHit2D[] hits = new RaycastHit2D[4];
    static readonly Color flameColor = new Color(1f, 0.32f, 0.22f);

    Vector2 direction;
    float travelled;
    bool burning;
    float burnLeft;
    float sparkTimer;
    Light2D glow;
    SpriteRenderer sr;
    AudioSource hiss;
    NoiseEmitter emitter;
    ContactFilter2D wallFilter;
    Transform player;

    public static Flare Launch(Vector2 position, Vector2 direction)
    {
        var go = new GameObject("Flare");
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        var flare = go.AddComponent<Flare>();
        flare.direction = direction.normalized;
        return flare;
    }

    void Start()
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = EchoAssets.Sprite("flare");
        sr.sharedMaterial = EchoAssets.FxMaterial;
        sr.sortingOrder = 6;

        var trail = gameObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial = EchoAssets.FxMaterial;
        trail.sortingOrder = 5;
        trail.time = 0.17f;
        trail.startWidth = 0.09f;
        trail.endWidth = 0;
        trail.minVertexDistance = 0.035f;
        trail.startColor = new Color(1, 0.83f, 0.48f);
        trail.endColor = new Color(1, 0.12f, 0.04f, 0);

        glow = EchoAssets.CreateLight(transform.position, flameColor, 1.4f, 1.6f, transform);

        emitter = gameObject.AddComponent<NoiseEmitter>();
        emitter.radius = LureRadius;
        emitter.enabled = false; // в полёте ракета не приманивает, только когда легла

        hiss = gameObject.AddComponent<AudioSource>();
        hiss.clip = EchoAssets.Clip("flare_burn");
        hiss.loop = true;
        hiss.playOnAwake = false;
        hiss.volume = 0f;

        wallFilter = new ContactFilter2D();
        wallFilter.useTriggers = false; // зоны металла и воды - триггеры, сквозь них ракета летит
        wallFilter.SetLayerMask(LayerMask.GetMask("Default"));

        var pc = FindObjectOfType<PlayerController>();
        if (pc != null) player = pc.transform;
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;
        if (burning) Burn();
        else Fly();
    }

    void Fly()
    {
        float step = Mathf.Min(MaxDistance - travelled, Speed * Time.deltaTime);
        Vector2 pos = transform.position;

        bool wall = Physics2D.CircleCast(pos, 0.05f, direction, wallFilter, hits, step) > 0;
        float reach = wall ? hits[0].distance : step;
        EnemyAI closest = null;
        for (int i = 0; i < EnemyAI.All.Count; i++)
        {
            EnemyAI enemy = EnemyAI.All[i];
            if (enemy.IsStunned) continue;
            Vector2 delta = (Vector2)enemy.transform.position - pos;
            float along = Vector2.Dot(delta, direction);
            float square = HitRadius * HitRadius - (delta.sqrMagnitude - along * along);
            if (square < 0 || along < 0 || (wall && along > hits[0].distance)) continue;
            float contact = Mathf.Max(0, along - Mathf.Sqrt(square));
            if (contact > reach) continue;
            reach = contact;
            closest = enemy;
        }

        pos += direction * reach;
        transform.position = pos;
        travelled += reach;
        if (closest != null)
        {
            closest.Stun(StunTime);
            Spark.Burst(pos, 28, new Color(1f, 0.85f, 0.6f), 3.5f);
            var clip = EchoAssets.Clip("creature_stun");
            var source = GameManager.Instance.GetComponent<AudioSource>(); // 2D-звук: PlayClipAtPoint в 2D-игре слышно слишком тихо
            if (clip != null && source != null) source.PlayOneShot(clip, 0.9f);
            Land(pos);
            return;
        }

        if (wall)
        {
            Spark.Burst(pos, 8, flameColor, 2f);
            Land(pos);
            return;
        }
        Spark.Emit(pos, -direction * 0.6f + Random.insideUnitCircle * 0.3f, flameColor, 0.3f);
        if (travelled >= MaxDistance) Land(pos);
    }

    void Land(Vector2 position)
    {
        burning = true;
        burnLeft = BurnTime;
        transform.position = position;
        transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        emitter.enabled = true;
        if (glow != null) glow.pointLightOuterRadius = 2.6f;
        if (hiss.clip != null) hiss.Play();
    }

    void Burn()
    {
        burnLeft -= Time.deltaTime;
        if (burnLeft <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        // Под конец ракета гаснет и перестаёт приманивать.
        float fade = Mathf.Clamp01(burnLeft / 1.5f);
        emitter.enabled = burnLeft > 1f;

        if (glow != null) glow.intensity = 1.8f * fade * (0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 12f, 0f));
        sr.color = new Color(1f, 1f, 1f, fade);

        if (player != null)
        {
            float dist = Vector2.Distance(player.position, transform.position);
            hiss.volume = Mathf.Clamp01(1f - dist / 8f) * 0.55f * fade;
        }

        sparkTimer -= Time.deltaTime;
        if (sparkTimer <= 0f)
        {
            sparkTimer = 0.04f;
            Spark.Emit(transform.position, Random.insideUnitCircle * 1.2f, flameColor, Random.Range(0.2f, 0.5f));
        }
    }
}
