using UnityEngine;

// Kamera topu yumuşak şekilde takip eder (Proje 8, adım 3: "SmoothFollow (opsiyonel)")
public class SmoothFollow : MonoBehaviour
{
    public Transform target;                          // Takip edilecek oyuncu (Sphere)
    public Vector3 offset = new Vector3(0f, 10f, -12f); // Kameranın topa göre konumu
    public float smoothSpeed = 5f;                    // Takip yumuşaklığı

    void LateUpdate()
    {
        if (target == null)
            return;

        // Top zeminden düşerken kamera aşağı inmesin, yalnızca X-Z'de takip etsin
        Vector3 focus = new Vector3(target.position.x, Mathf.Max(target.position.y, 1f), target.position.z);
        Vector3 desired = focus + offset;

        transform.position = Vector3.Lerp(transform.position, desired, smoothSpeed * Time.deltaTime);
        transform.LookAt(focus);
    }
}
