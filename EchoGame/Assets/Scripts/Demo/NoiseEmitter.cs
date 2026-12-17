using System.Collections.Generic;
using UnityEngine;

// Источник шума, который не является игроком (например, горящая ракета на полу).
// Существа слышат его так же, как игрока: если стоят внутри радиуса.
public class NoiseEmitter : MonoBehaviour
{
    public static readonly List<NoiseEmitter> All = new List<NoiseEmitter>();

    public float radius = 3.5f;

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    // Ближайший источник, который слышно из точки position, или null.
    public static NoiseEmitter Nearest(Vector2 position)
    {
        NoiseEmitter best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < All.Count; i++)
        {
            float dist = ((Vector2)All[i].transform.position - position).sqrMagnitude;
            if (dist < All[i].radius * All[i].radius && dist < bestDist)
            {
                best = All[i];
                bestDist = dist;
            }
        }
        return best;
    }
}
