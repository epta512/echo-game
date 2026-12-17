using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Когда существо охотится рядом, картинка «сжимается»: темнеют края, расходятся цвета,
// всё краснеет, и слышно сердцебиение. Чем ближе существо, тем сильнее.
public class DangerFX : MonoBehaviour
{
    public float dangerDistance = 6f;

    Volume volume;
    VolumeProfile profile;
    Vignette vignette;
    ChromaticAberration chroma;
    ColorAdjustments colorAdjust;
    float baseVignette, baseChroma;
    Color baseFilter = Color.white;
    AudioSource heart;
    Transform player;
    float danger;

    void Start()
    {
        player = GameManager.Instance.player.transform;

        volume = FindObjectOfType<Volume>();
        if (volume != null)
        {
            profile = volume.profile; // копия профиля: ассет PostFX на диске не меняется
            if (profile.TryGet(out vignette))
            {
                vignette.intensity.overrideState = true;
                baseVignette = vignette.intensity.value;
            }
            if (profile.TryGet(out chroma))
            {
                chroma.intensity.overrideState = true;
                baseChroma = chroma.intensity.value;
            }
            if (profile.TryGet(out colorAdjust))
            {
                if (colorAdjust.colorFilter.overrideState) baseFilter = colorAdjust.colorFilter.value;
                colorAdjust.colorFilter.overrideState = true;
            }
        }

        heart = gameObject.AddComponent<AudioSource>();
        heart.clip = EchoAssets.Clip("heartbeat");
        heart.loop = true;
        heart.volume = 0f;
        if (heart.clip != null) heart.Play();
    }

    void Update()
    {
        float target = 0f;
        for (int i = 0; i < EnemyAI.All.Count; i++)
        {
            var enemy = EnemyAI.All[i];
            if (!enemy.IsHuntingPlayer) continue;
            float dist = Vector2.Distance(enemy.transform.position, player.position);
            target = Mathf.Max(target, 1f - Mathf.Clamp01((dist - 1f) / dangerDistance));
        }
        if (GameManager.Instance.Health == 1 && GameManager.Instance.IsPlaying) target = Mathf.Max(target, 0.3f);

        danger = Mathf.MoveTowards(danger, target, Time.unscaledDeltaTime * 1.5f);

        if (vignette != null) vignette.intensity.value = baseVignette + 0.2f * danger;
        if (chroma != null) chroma.intensity.value = baseChroma + 0.6f * danger;
        if (colorAdjust != null) colorAdjust.colorFilter.value = Color.Lerp(baseFilter, new Color(1f, 0.62f, 0.6f), 0.5f * danger);

        heart.volume = Time.timeScale == 0f ? 0f : danger * 0.8f;
        heart.pitch = 0.9f + 0.45f * danger;
    }

    void OnDestroy()
    {
        if (profile != null) Destroy(profile);
    }
}
