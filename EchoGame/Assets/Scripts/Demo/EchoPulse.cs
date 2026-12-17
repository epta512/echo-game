using System.Collections.Generic;
using UnityEngine;

// Волна от шага. Раньше на каждый шаг создавался и удалялся новый объект,
// теперь волны берутся из пула и возвращаются в него: меньше работы для сборщика мусора.
public class EchoPulse : MonoBehaviour
{
    static readonly Stack<EchoPulse> pool = new Stack<EchoPulse>();

    public float maxSize = 1f;
    public float lifeTime = 0.7f;

    SpriteRenderer sr;
    Color baseColor;
    float time;

    public static EchoPulse Spawn(Vector3 position, Sprite sprite, Material material, Color color, float size)
    {
        EchoPulse pulse = null;
        while (pulse == null && pool.Count > 0) pulse = pool.Pop(); // после перезапуска сцены в пуле могут остаться удалённые объекты
        if (pulse == null)
        {
            var go = new GameObject("EchoPulse");
            pulse = go.AddComponent<EchoPulse>();
            pulse.sr = go.AddComponent<SpriteRenderer>();
        }

        pulse.transform.position = position;
        pulse.sr.sprite = sprite;
        pulse.sr.sharedMaterial = material;
        pulse.sr.sortingOrder = 5;
        pulse.sr.color = color;
        pulse.baseColor = color;
        pulse.maxSize = size;
        pulse.time = 0f;
        pulse.transform.localScale = Vector3.one * 0.1f;
        pulse.gameObject.SetActive(true);
        return pulse;
    }

    void Update()
    {
        time += Time.deltaTime;
        float k = Mathf.Clamp01(time / lifeTime);
        float size = Mathf.Lerp(0.1f, maxSize, 1f - (1f - k) * (1f - k));
        transform.localScale = new Vector3(size, size, 1f);
        sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - k));
        if (k >= 1f)
        {
            gameObject.SetActive(false);
            pool.Push(this);
        }
    }
}
