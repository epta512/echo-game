using UnityEngine;

// Сигнальный пистолет. Висит на игроке рядом с PlayerController.
// Выстрел спасает от одного существа, но это самый громкий звук в игре.
public class FlareGun : MonoBehaviour
{
    public static event System.Action Fired;

    public int ammo = 2;
    public float shotNoise = 55f;   // сколько шума добавляет выстрел (шкала 0-100)
    public float cooldown = 0.8f;

    public int Shots { get; private set; }

    PlayerController player;
    AudioSource audioSource;
    float nextShot;
    Vector3 restPosition;
    float reloadAt;
    bool reloading;
    public const int Capacity = 3;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        restPosition = player.body.localPosition;
        audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (!player.canMove || Time.timeScale == 0f) return;
        if (reloading && Time.time >= reloadAt)
        {
            reloading = false;
            if (ammo > 0) Play("reload", 0.65f);
        }
        player.body.localPosition = Vector3.MoveTowards(player.body.localPosition, restPosition, Time.deltaTime * 0.55f);
        if (!Input.GetMouseButtonDown(1) && !Input.GetKeyDown(KeyCode.F)) return;
        TryFire(player.AimDirection);
    }

    public void TryFire(Vector2 dir)
    {
        if (!player.canMove || Time.timeScale == 0f || Time.time < nextShot || dir.sqrMagnitude < 0.001f) return;

        if (ammo <= 0)
        {
            nextShot = Time.time + 0.3f;
            GameManager.Instance.ShowMessage("Ракет больше нет", 1.5f);
            Play("dry_click", 0.7f);
            return;
        }
        Fire(dir.normalized);
    }

    void Fire(Vector2 dir)
    {
        ammo--;
        Shots++;
        nextShot = Time.time + cooldown;

        Vector3 muzzle = transform.position + (Vector3)(dir * 0.3f);
        player.body.localPosition = restPosition - (Vector3)dir * 0.105f;
        reloadAt = Time.time + 0.34f;
        reloading = true;
        Flare.Launch(transform.position, dir);
        player.AddNoise(shotNoise);

        var flash = EchoAssets.CreateLight(muzzle, new Color(1f, 0.6f, 0.4f), 2.4f, 3f);
        if (flash != null) flash.gameObject.AddComponent<LightFade>().Init(0.18f);
        Spark.Burst(muzzle, 12, new Color(1f, 0.75f, 0.45f), 2.5f);
        Play("flare_shot", 0.9f);

        var cameraFollow = GameManager.Instance.cameraFollow;
        if (cameraFollow != null) cameraFollow.Shake(0.15f);
        if (Fired != null) Fired();
    }

    public bool Collect()
    {
        if (ammo >= Capacity || !GameManager.Instance.IsPlaying) return false;
        ammo++;
        Play("reload", 0.65f);
        GameManager.Instance.ShowMessage("Сигнальная ракета  +1", 2);
        return true;
    }

    void Play(string clipName, float volume)
    {
        var clip = EchoAssets.Clip(clipName);
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip, volume);
    }
}
