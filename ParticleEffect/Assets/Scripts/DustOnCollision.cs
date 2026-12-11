using UnityEngine;

public class DustOnCollision : MonoBehaviour
{
    public GameObject dustEffectPrefab;   // Particle prefab
    public AudioClip hitSound;            // Çarpma sesi
    public float volume = 1f;             // Ses yüksekliği (0-1)

    private void OnCollisionEnter(Collision collision)
    {
        // Sadece "Ground" tag'li zemine çarptığında çalışsın
        if (!collision.collider.CompareTag("Ground"))
            return;

        // Çarpma noktası
        ContactPoint contact = collision.GetContact(0);

        // Particle Efekti
        Instantiate(dustEffectPrefab, contact.point, Quaternion.identity);

        // SES çal (tek seferlik)
        AudioSource.PlayClipAtPoint(hitSound, contact.point, volume);
    }
}
