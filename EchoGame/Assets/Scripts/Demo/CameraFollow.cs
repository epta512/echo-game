using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smooth = 5f;
    public Vector2 minPosition;
    public Vector2 maxPosition;

    float shake;
    Vector3 basePosition;

    void Start()
    {
        basePosition = transform.position;
    }

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 pos = Vector3.Lerp(basePosition, target.position, smooth * Time.deltaTime);
        pos.x = Mathf.Clamp(pos.x, minPosition.x, maxPosition.x);
        pos.y = Mathf.Clamp(pos.y, minPosition.y, maxPosition.y);
        pos.z = -10f;
        basePosition = pos;
        shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 0.6f);
        transform.position = pos + (Vector3)(Random.insideUnitCircle * shake);
    }

    public void Shake(float power)
    {
        shake = Mathf.Max(shake, power);
    }
}
