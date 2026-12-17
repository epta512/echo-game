using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Speed")]
    public float sneakSpeed = 0.55f;
    public float walkSpeed = 1.05f;
    public float runSpeed = 1.9f;

    [Header("Noise")]
    public float walkNoise = 14f;
    public float runNoise = 34f;
    public float noiseDecay = 8f;
    public float radiusPerNoise = 0.045f;
    public float hearMin = 15f;

    [Header("Links")]
    public Transform body;
    public Transform flashlight;
    public SpriteRenderer noiseRing;
    public Sprite pulseSprite;
    public AudioClip stepConcrete;
    public AudioClip stepMetal;
    public AudioClip stepWater;

    public float Noise { get; private set; }
    public float HearRadius { get { return Noise * radiusPerNoise; } }
    public string Mode { get; private set; }
    public bool canMove;

    Rigidbody2D rb;
    AudioSource audioSource;
    Camera cam;
    Vector2 input;
    float speed;
    float stepTimer;
    SurfaceZone surface;
    Vector3 bodyScale;
    float bobTime;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        cam = Camera.main;
        bodyScale = body.localScale;
        Mode = "стоишь";
    }

    void Update()
    {
        if (!canMove)
        {
            input = Vector2.zero;
            return;
        }

        input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
        bool sneak = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
        bool run = Input.GetKey(KeyCode.LeftShift);

        float noiseRate = 0f;
        if (input == Vector2.zero)
        {
            Mode = "стоишь";
            speed = 0f;
        }
        else if (sneak)
        {
            Mode = "крадёшься";
            speed = sneakSpeed;
        }
        else if (run)
        {
            Mode = "бежишь";
            speed = runSpeed;
            noiseRate = runNoise;
        }
        else
        {
            Mode = "идёшь";
            speed = walkSpeed;
            noiseRate = walkNoise;
        }

        float mult = 1f;
        if (surface != null && surface.kind == SurfaceZone.Kind.Metal) mult = 1.7f;
        if (surface != null && surface.kind == SurfaceZone.Kind.Water)
        {
            mult = 0.6f;
            speed *= 0.75f;
        }

        Noise += noiseRate * mult * Time.deltaTime;
        Noise -= noiseDecay * Time.deltaTime;
        Noise = Mathf.Clamp(Noise, 0f, 100f);

        Footsteps();
        Aim();
        UpdateRing();
        Bob();
    }

    void FixedUpdate()
    {
        rb.velocity = input * speed;
    }

    void Footsteps()
    {
        if (speed <= 0f) return;
        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;

        stepTimer = Mode == "бежишь" ? 0.25f : Mode == "крадёшься" ? 0.55f : 0.38f;
        float volume = Mode == "бежишь" ? 0.7f : Mode == "крадёшься" ? 0.1f : 0.35f;

        AudioClip clip = stepConcrete;
        if (surface != null && surface.kind == SurfaceZone.Kind.Metal) clip = stepMetal;
        if (surface != null && surface.kind == SurfaceZone.Kind.Water) clip = stepWater;
        if (clip != null) audioSource.PlayOneShot(clip, volume);
        SpawnPulse();
    }

    void SpawnPulse()
    {
        if (pulseSprite == null) return;
        var go = new GameObject("EchoPulse");
        go.transform.position = transform.position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pulseSprite;
        sr.sharedMaterial = noiseRing.sharedMaterial;
        sr.sortingOrder = 5;
        Color c = RingColor();
        c.a = Noise >= hearMin ? 0.8f : 0.25f;
        sr.color = c;
        go.AddComponent<EchoPulse>().maxSize = Mathf.Max(0.5f, HearRadius * 2f);
    }

    void Bob()
    {
        if (speed > 0f) bobTime += Time.deltaTime * speed * 9f;
        float k = 1f + Mathf.Sin(bobTime) * 0.04f;
        body.localScale = new Vector3(bodyScale.x * k, bodyScale.y * k, bodyScale.z);
    }

    void Aim()
    {
        Vector3 mouse = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 dir = mouse - transform.position;
        if (dir.sqrMagnitude < 0.01f) return;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        body.rotation = Quaternion.Euler(0, 0, angle);
        flashlight.rotation = Quaternion.Euler(0, 0, angle - 90f);
    }

    void UpdateRing()
    {
        noiseRing.enabled = Noise >= hearMin;
        float size = HearRadius * 2f;
        noiseRing.transform.localScale = new Vector3(size, size, 1f);

        noiseRing.color = RingColor();
    }

    Color RingColor()
    {
        if (Noise < 30f) return new Color(0.5f, 0.72f, 1f, 0.5f);
        if (Noise < 60f) return new Color(1f, 0.82f, 0.4f, 0.5f);
        return new Color(1f, 0.38f, 0.32f, 0.5f);
    }

    public void AddNoise(float amount)
    {
        Noise = Mathf.Min(100f, Noise + amount);
    }

    public void ResetNoise()
    {
        Noise = 0f;
    }

    public bool IsSneaking()
    {
        return Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
    }

    public void EnterSurface(SurfaceZone zone)
    {
        surface = zone;
    }

    public void ExitSurface(SurfaceZone zone)
    {
        if (surface == zone) surface = null;
    }

    public string SurfaceName()
    {
        if (surface == null) return "";
        return surface.kind == SurfaceZone.Kind.Metal ? "металл" : "вода";
    }
}
