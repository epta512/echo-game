using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public enum MoveMode { Idle, Sneak, Walk, Run }
    static readonly string[] modeNames = { "стоишь", "крадёшься", "идёшь", "бежишь" };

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
    public MoveMode Move { get; private set; }
    public string Mode { get { return modeNames[(int)Move]; } }
    public Vector2 AimDirection { get; private set; }
    public bool OnMetal { get { return surface != null && surface.kind == SurfaceZone.Kind.Metal; } }
    public bool InWater { get { return surface != null && surface.kind == SurfaceZone.Kind.Water; } }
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
    SpriteRenderer bodyRenderer;
    Color bodyColor;
    float hitTime;

    public void Hit()
    {
        hitTime = 0.55f;
        Spark.Burst(transform.position, 10, new Color(1, 0.28f, 0.16f), 1.7f);
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        cam = Camera.main;
        bodyScale = body.localScale;
        bodyRenderer = body.GetComponent<SpriteRenderer>();
        bodyColor = bodyRenderer.color;
        Move = MoveMode.Idle;
        AimDirection = Vector2.right;
    }

    public bool scripted;
    public Vector2 routeDirection, routeAim;
    public bool routeSneak, routeRun;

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

        if (scripted) MovePlayer(routeDirection, routeSneak, routeRun, Time.deltaTime);
        else MovePlayer(input, sneak, run, Time.deltaTime);
        Footsteps();
        Aim();
        UpdateRing();
        Bob();
    }

    public void MovePlayer(Vector2 direction, bool sneak, bool run, float dt)
    {
        input = direction.normalized;
        float noiseRate = 0f;
        if (input == Vector2.zero)
        {
            Move = MoveMode.Idle;
            speed = 0f;
        }
        else if (sneak)
        {
            Move = MoveMode.Sneak;
            speed = sneakSpeed;
        }
        else if (run)
        {
            Move = MoveMode.Run;
            speed = runSpeed;
            noiseRate = runNoise;
        }
        else
        {
            Move = MoveMode.Walk;
            speed = walkSpeed;
            noiseRate = walkNoise;
        }

        float mult = 1f;
        if (OnMetal) mult = 1.7f;
        if (InWater)
        {
            mult = 0.6f;
            speed *= 0.75f;
        }

        Noise += noiseRate * mult * dt;
        Noise -= noiseDecay * dt;
        Noise = Mathf.Clamp(Noise, 0f, 100f);
    }

    void FixedUpdate()
    {
        rb.velocity = canMove ? input * speed : Vector2.zero;
    }

    void Footsteps()
    {
        if (speed <= 0f) return;
        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;

        stepTimer = Move == MoveMode.Run ? 0.25f : Move == MoveMode.Sneak ? 0.55f : 0.38f;
        float volume = Move == MoveMode.Run ? 0.7f : Move == MoveMode.Sneak ? 0.1f : 0.35f;

        AudioClip clip = stepConcrete;
        if (OnMetal) clip = stepMetal;
        if (InWater) clip = stepWater;
        if (clip != null) audioSource.PlayOneShot(clip, volume);
        SpawnPulse();
    }

    void SpawnPulse()
    {
        if (pulseSprite == null) return;
        Color c = RingColor();
        c.a = Noise >= hearMin ? 0.8f : 0.25f;
        EchoPulse.Spawn(transform.position, pulseSprite, noiseRing.sharedMaterial, c, Mathf.Max(0.5f, HearRadius * 2f));
    }

    void Bob()
    {
        if (hitTime > 0)
        {
            hitTime = Mathf.Max(0, hitTime - Time.deltaTime);
            float strength = Mathf.Clamp01(hitTime * 2) * Mathf.Abs(Mathf.Sin(hitTime * 21));
            bodyRenderer.color = Color.Lerp(bodyColor, new Color(1, 0.1f, 0.03f), strength);
        }
        if (speed > 0f) bobTime += Time.deltaTime * speed * 9f;
        float k = 1f + Mathf.Sin(bobTime) * 0.04f;
        body.localScale = new Vector3(bodyScale.x * k, bodyScale.y * k, bodyScale.z);
    }

    void Aim()
    {
        Vector3 mouse = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 dir = scripted ? routeAim : mouse - transform.position;
        if (dir.sqrMagnitude < 0.01f) return;
        AimDirection = dir.normalized;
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
