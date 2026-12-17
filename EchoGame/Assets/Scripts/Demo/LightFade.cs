using UnityEngine;
using UnityEngine.Rendering.Universal;

// Короткая вспышка света (выстрел): быстро гаснет и удаляет себя.
public class LightFade : MonoBehaviour
{
    Light2D lamp;
    float startIntensity;
    float duration = 0.2f;
    float time;

    public void Init(float seconds)
    {
        duration = seconds;
    }

    void Start()
    {
        lamp = GetComponent<Light2D>();
        startIntensity = lamp.intensity;
    }

    void Update()
    {
        time += Time.deltaTime;
        float k = Mathf.Clamp01(time / duration);
        lamp.intensity = startIntensity * (1f - k) * (1f - k);
        if (k >= 1f) Destroy(gameObject);
    }
}
