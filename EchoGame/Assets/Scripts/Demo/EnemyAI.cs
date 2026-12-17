using UnityEngine;
using UnityEngine.Rendering.Universal;

public class EnemyAI : MonoBehaviour
{
    public enum State { Sleep, Patrol, Listen, Hunt, Return, Stunned }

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

    PlayerController player;
    Rigidbody2D rb;
    AudioSource audioSource;
    Vector2 home;
    Vector2 lastHeardPos;
    float lastHeardTime = -100f;
    float timer;
    float clickTimer;
    float calmUntil;
    int pointIndex;
    State startState;
    Vector3 bodyScale;

    void Start()
    {
        player = FindObjectOfType<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        home = transform.position;
        bodyScale = body.localScale;
        startState = patrolPoints != null && patrolPoints.Length > 0 ? State.Patrol : State.Sleep;
        state = startState;
    }

    void Update()
    {
        float dist = Vector2.Distance(transform.position, player.transform.position);
        bool hears = state != State.Stunned && player.Noise >= player.hearMin && dist < player.HearRadius;
        if (hears)
        {
            lastHeardTime = Time.time;
            lastHeardPos = player.transform.position;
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
        float speed = state == State.Hunt ? 14f : 3f;
        float k = 1f + Mathf.Sin(Time.time * speed) * (state == State.Hunt ? 0.08f : 0.03f);
        body.localScale = new Vector3(bodyScale.x * k, bodyScale.y * k, bodyScale.z);

        if (alertIcon == null) return;
        alertIcon.enabled = state == State.Listen || state == State.Hunt;
        alertIcon.sprite = state == State.Hunt ? huntSprite : listenSprite;
        alertIcon.color = state == State.Hunt ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 0.85f, 0.35f);
        alertIcon.transform.localPosition = new Vector3(0f, 0.5f + Mathf.Sin(Time.time * 6f) * 0.04f, 0f);
    }

    void StartHunt()
    {
        state = State.Hunt;
        GameManager.Instance.wakeups++;
        if (roarClip != null) audioSource.PlayOneShot(roarClip, 0.8f);
    }

    void FixedUpdate()
    {
        Vector2 pos = transform.position;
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
            Face((Vector2)player.transform.position - pos);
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
        int mask = LayerMask.GetMask("Default");
        if (!Physics2D.CircleCast(transform.position, 0.15f, dir, 0.4f, mask)) return dir;

        float[] angles = { 45f, -45f, 90f, -90f };
        foreach (float a in angles)
        {
            Vector2 d = Quaternion.Euler(0, 0, a) * dir;
            if (!Physics2D.CircleCast(transform.position, 0.15f, d, 0.4f, mask)) return d;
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
        if (state == State.Stunned) return;
        if (collision.collider.GetComponent<PlayerController>() == null) return;

        GameManager.Instance.DamagePlayer();
        state = State.Stunned;
        timer = 3f;
        rb.velocity = Vector2.zero;
    }
}
