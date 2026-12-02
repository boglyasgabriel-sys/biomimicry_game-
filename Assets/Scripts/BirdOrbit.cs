using UnityEngine;

/// <summary>
/// Fait voler un oiseau en cercle autour d'un point (le bâtiment), à bonne distance,
/// avec une légère ondulation verticale et un battement d'ailes.
/// </summary>
public class BirdOrbit : MonoBehaviour
{
    public Vector3 center;
    public float radius = 20f;
    public float height = 20f;
    public float angularSpeed = 25f;   // degrés par seconde (négatif = sens inverse)
    public float startAngle = 0f;
    public float bobAmplitude = 1.2f;
    public float flapSpeed = 9f;
    public Transform leftWing;
    public Transform rightWing;

    float angle;

    void OnEnable() { angle = startAngle; Place(0f); }

    void Update()
    {
        angle += angularSpeed * Time.deltaTime;
        Place(Time.time);
    }

    void Place(float time)
    {
        float rad = angle * Mathf.Deg2Rad;
        Vector3 pos = center + new Vector3(Mathf.Cos(rad) * radius, height + Mathf.Sin(time * 0.8f + startAngle) * bobAmplitude, Mathf.Sin(rad) * radius);
        // direction de vol = tangente au cercle
        Vector3 dir = new Vector3(-Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * Mathf.Sign(angularSpeed);
        transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir, Vector3.up));

        float flap = Mathf.Sin(time * flapSpeed + startAngle) * 30f;
        if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 0f, flap);
        if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
    }
}
