using UnityEngine;

public class EchoPulse : MonoBehaviour
{
    public float maxSize = 1f;
    public float lifeTime = 0.7f;

    SpriteRenderer sr;
    Color baseColor;
    float time;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        baseColor = sr.color;
    }

    void Update()
    {
        time += Time.deltaTime;
        float k = Mathf.Clamp01(time / lifeTime);
        float size = Mathf.Lerp(0.1f, maxSize, 1f - (1f - k) * (1f - k));
        transform.localScale = new Vector3(size, size, 1f);
        sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - k));
        if (k >= 1f) Destroy(gameObject);
    }
}
