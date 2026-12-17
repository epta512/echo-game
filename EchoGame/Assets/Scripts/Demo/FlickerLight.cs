using UnityEngine;
using UnityEngine.Rendering.Universal;

public class FlickerLight : MonoBehaviour
{
    public float flickerChance = 0.003f;

    Light2D lamp;
    float baseIntensity;
    float flickerTime;

    void Start()
    {
        lamp = GetComponent<Light2D>();
        baseIntensity = lamp.intensity;
    }

    void Update()
    {
        if (flickerTime > 0f)
        {
            flickerTime -= Time.deltaTime;
            lamp.intensity = baseIntensity * Random.Range(0.1f, 0.5f);
        }
        else
        {
            lamp.intensity = baseIntensity;
            if (Random.value < flickerChance) flickerTime = Random.Range(0.05f, 0.4f);
        }
    }
}
