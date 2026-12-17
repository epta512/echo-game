using System.Collections.Generic;
using UnityEngine;

// Искра от ракеты. Тоже живёт в пуле: ракета за время горения выпускает сотни искр.
public class Spark : MonoBehaviour
{
    static readonly Stack<Spark> pool = new Stack<Spark>();

    SpriteRenderer sr;
    Vector2 velocity;
    Color color;
    float life;
    float time;

    public static void WarmUp()
    {
        for (int i = 0; i < 32; i++) Emit(Vector3.zero, Vector2.zero, Color.clear, 0.01f);
    }

    public static void Burst(Vector3 position, int count, Color color, float speed)
    {
        for (int i = 0; i < count; i++)
            Emit(position, Random.insideUnitCircle.normalized * speed * Random.Range(0.4f, 1f), color, Random.Range(0.25f, 0.6f));
    }

    public static void Emit(Vector3 position, Vector2 velocity, Color color, float life)
    {
        Spark spark = null;
        while (spark == null && pool.Count > 0) spark = pool.Pop();
        if (spark == null)
        {
            var go = new GameObject("Spark");
            spark = go.AddComponent<Spark>();
            spark.sr = go.AddComponent<SpriteRenderer>();
            spark.sr.sortingOrder = 7;
            spark.sr.sprite = EchoAssets.Sprite("spark");
            spark.sr.sharedMaterial = EchoAssets.FxMaterial;
        }
        spark.sr.color = color;
        spark.transform.localScale = Vector3.one;
        spark.transform.position = position;
        spark.velocity = velocity;
        spark.color = color;
        spark.life = life;
        spark.time = 0f;
        spark.gameObject.SetActive(true);
    }

    void Update()
    {
        time += Time.deltaTime;
        float k = time / life;
        if (k >= 1f)
        {
            gameObject.SetActive(false);
            pool.Push(this);
            return;
        }

        velocity *= 1f - 3f * Time.deltaTime; // искра быстро тормозит
        transform.position += (Vector3)(velocity * Time.deltaTime);
        float size = Mathf.Lerp(1f, 0.3f, k);
        transform.localScale = new Vector3(size, size, 1f);
        sr.color = new Color(color.r, color.g, color.b, color.a * (1f - k));
    }
}
