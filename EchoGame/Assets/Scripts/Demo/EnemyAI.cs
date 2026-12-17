using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class EnemyAI : MonoBehaviour
{
    public enum State { Sleep, Patrol, Listen, Hunt, Return, Stunned }

    // Все существа на сцене. Ракета и эффекты берут их отсюда, а не ищут через FindObjectsOfType.
    public static readonly List<EnemyAI> All = new List<EnemyAI>();
    public static event System.Action<EnemyAI> HuntStarted;
    public static event System.Action<EnemyAI> StunnedByFlare;

    public State state;
    public Transform[] patrolPoints;
    public Transform body;
    public Light2D glow;
    public SpriteRenderer alertIcon;
    public Sprite listenSprite;
    public Sprite huntSprite;

    [Header("Speed")]
    public float patrolSpeed = 0.6f;
    public float huntSpeed = 2f;
    public float returnSpeed = 0.9f;

    [Header("Hearing")]
    public float listenTime = 1f;
    public float loseTime = 2.5f;

    [Header("Sound")]
    public AudioClip roarClip;
    public AudioClip clickClip;

    public bool IsSleeper { get { return startState == State.Sleep; } }
    public bool IsHuntingPlayer { get { return state == State.Hunt && chasingPlayer; } }
    public bool IsStunned { get { return state == State.Stunned; } }

    PlayerController player;
    Rigidbody2D rb;
    AudioSource audioSource;
    SpriteRenderer bodyRenderer;
    Color bodyColor = Color.white;
    Vector2 home;
    Vector2 lastHeardPos;
    float lastHeardTime = -100f;
    bool chasingPlayer;
    float timer;
    float clickTimer;
    float calmUntil;
    int pointIndex;
    int wallMask;
    static readonly float[] angles = { 45f, -45f, 90f, -90f };
    State startState;
    Vector3 bodyScale;

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Start()
    {
        player = FindObjectOfType<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        bodyRenderer = body.GetComponent<SpriteRenderer>();
        if (bodyRenderer != null) bodyColor = bodyRenderer.color;
        wallMask = LayerMask.GetMask("Default"); // раньше считалось на каждом шаге физики
        home = transform.position;
        bodyScale = body.localScale;
        startState = patrolPoints != null && patrolPoints.Length > 0 ? State.Patrol : State.Sleep;
        state = startState;
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;
        Vector2 pos = transform.position;
        Vector2 toPlayer = (Vector2)player.transform.position - pos;
        float radius = player.HearRadius;
        bool hearsPlayer = state != State.Stunned && player.Noise >= player.hearMin && toPlayer.sqrMagnitude < radius * radius;
        bool hears = hearsPlayer;

        if (hearsPlayer)
        {
            lastHeardTime = Time.time;
            lastHeardPos = player.transform.position;
            if (!chasingPlayer && state == State.Hunt) AnnounceHunt();
            chasingPlayer = true;
        }
        else if (state != State.Stunned)
        {
            // Игрока не слышно, но рядом может гореть ракета: существо идёт на её звук.
            NoiseEmitter lure = NoiseEmitter.Nearest(pos);
            if (lure != null)
            {
                hears = true;
                lastHeardTime = Time.time;
                lastHeardPos = lure.transform.position;
                chasingPlayer = false;
            }
        }

        switch (state)
        {
            case State.Sleep:
            case State.Patrol:
                if (hears)
                {
                    state = State.Listen;
                    timer = listenTime;
                }
                break;
            case State.Listen:
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    if (Time.time - lastHeardTime < 0.5f) StartHunt();
                    else state = State.Return;
                }
                break;
            case State.Hunt:
                if (Time.time - lastHeardTime > loseTime) state = State.Return;
                break;
            case State.Return:
                if (hears && Time.time > calmUntil)
                {
                    state = State.Listen;
                    timer = listenTime;
                }
                break;
            case State.Stunned:
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    state = State.Return;
                    calmUntil = Time.time + 3f;
                }
                break;
        }

        if (state == State.Listen || state == State.Hunt)
        {
            clickTimer -= Time.deltaTime;
            if (clickTimer <= 0f)
            {
                clickTimer = state == State.Hunt ? 0.35f : 0.25f;
                if (clickClip != null) audioSource.PlayOneShot(clickClip, 0.5f);
            }
        }

        float targetGlow = state == State.Hunt ? 1.3f : state == State.Listen ? 0.6f : 0f;
        if (glow != null) glow.intensity = Mathf.MoveTowards(glow.intensity, targetGlow, Time.deltaTime * 3f);
        UpdateLook();
    }

    void UpdateLook()
    {
        bool stunned = state == State.Stunned;
        float speed = state == State.Hunt ? 14f : stunned ? 1.5f : 3f;
        float k = 1f + Mathf.Sin(Time.time * speed) * (state == State.Hunt ? 0.08f : 0.03f);
        body.localScale = new Vector3(bodyScale.x * k, bodyScale.y * k, bodyScale.z);

        // Оглушённое существо бледнеет, чтобы игрок видел: сейчас оно не слышит.
        if (bodyRenderer != null)
        {
            Color target = stunned ? new Color(0.55f, 0.62f, 0.8f, bodyColor.a) : bodyColor;
            bodyRenderer.color = Color.Lerp(bodyRenderer.color, target, Time.deltaTime * 6f);
        }

        if (alertIcon == null) return;
        alertIcon.enabled = state == State.Listen || state == State.Hunt;
        alertIcon.sprite = state == State.Hunt ? huntSprite : listenSprite;
        alertIcon.color = state == State.Hunt ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 0.85f, 0.35f);
        alertIcon.transform.localPosition = new Vector3(0f, 0.5f + Mathf.Sin(Time.time * 6f) * 0.04f, 0f);
    }

    void StartHunt()
    {
        state = State.Hunt;
        if (roarClip != null) audioSource.PlayOneShot(roarClip, 0.8f);
        if (chasingPlayer) AnnounceHunt();
    }

    // Охота на игрока попадает в статистику и в сюжетные реплики. Охота на ракету - нет.
    void AnnounceHunt()
    {
        GameManager.Instance.wakeups++;
        if (HuntStarted != null) HuntStarted(this);
    }

    public void Stun(float seconds)
    {
        state = State.Stunned;
        timer = seconds;
        chasingPlayer = false;
        rb.velocity = Vector2.zero;
        if (StunnedByFlare != null) StunnedByFlare(this);
    }

    void FixedUpdate()
    {
        Vector2 pos = transform.position;
        if (!GameManager.Instance.IsPlaying) { rb.velocity = Vector2.zero; return; }
        Vector2 target = pos;
        float speed = 0f;

        if (state == State.Patrol)
        {
            target = patrolPoints[pointIndex].position;
            speed = patrolSpeed;
            if (Vector2.Distance(pos, target) < 0.1f) pointIndex = (pointIndex + 1) % patrolPoints.Length;
        }
        else if (state == State.Hunt)
        {
            target = lastHeardPos;
            speed = huntSpeed;
        }
        else if (state == State.Return)
        {
            target = startState == State.Patrol ? (Vector2)patrolPoints[pointIndex].position : home;
            speed = returnSpeed;
            if (Vector2.Distance(pos, target) < 0.1f) state = startState;
        }
        else if (state == State.Listen)
        {
            Face(lastHeardPos - pos);
        }

        Vector2 dir = target - pos;
        if (speed <= 0f || dir.magnitude < 0.05f)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        dir = AvoidWalls(dir.normalized);
        rb.velocity = dir * speed;
        Face(dir);
    }

    Vector2 AvoidWalls(Vector2 dir)
    {
        if (!Physics2D.CircleCast(transform.position, 0.15f, dir, 0.4f, wallMask)) return dir;

        foreach (float a in angles)
        {
            Vector2 d = Quaternion.Euler(0, 0, a) * dir;
            if (!Physics2D.CircleCast(transform.position, 0.15f, d, 0.4f, wallMask)) return d;
        }
        return dir;
    }

    void Face(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.001f) return;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        body.rotation = Quaternion.Lerp(body.rotation, Quaternion.Euler(0, 0, angle), 0.2f);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (state == State.Stunned || !GameManager.Instance.IsPlaying) return;
        if (collision.collider.GetComponent<PlayerController>() == null) return;

        GameManager.Instance.DamagePlayer();
        state = State.Stunned;
        timer = 3f;
        chasingPlayer = false;
        rb.velocity = Vector2.zero;
    }
}
