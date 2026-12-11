using UnityEngine;

public class PlayerController : MonoBehaviour
{
    Rigidbody rb;
    public float jumpForce = 5f;
    public float moveSpeed = 5f;

    // EK: Kolay kontrol ayarları
    public float deadZone = 0.05f;      // Bu değerden küçük eğimler yok sayılır
    public float fullTilt = 0.4f;       // Bu kadar eğince (~25 derece) top en yüksek hıza ulaşır
    public float responsiveness = 6f;   // Topun istenen hıza ne kadar çabuk ulaştığı
    public float smoothing = 8f;        // Sensör titreşimini yumuşatma
    Vector3 calibration;                // Oyun başındaki telefon duruşu "düz" kabul edilir
    Vector3 smoothTilt;
    bool calibrated = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        // Gyroscope aktif ediliyor
        Input.gyro.enabled = true;
    }

    void Update()
    {
        // EK: Sensör ilk karelerde 0 okuyabilir; kısa bir süre sonra kalibre et
        if (!calibrated && Time.timeSinceLevelLoad > 0.3f)
        {
            calibration = Input.acceleration;
            calibrated = true;
        }

        HandleTouch();
        HandleGyroscopeRotation();
    }

    // EK: Fizik kuvvetleri FixedUpdate'te uygulanır (kare hızından bağımsız, daha kararlı)
    void FixedUpdate()
    {
        HandleAccelerometerMovement();
    }

    // --------------------------
    // 1. DOKUNMA GİRİŞİ
    // --------------------------
    void HandleTouch()
    {
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);

            if (t.phase == TouchPhase.Began)
            {
                Jump();
            }
        }
    }

    void Jump()
    {
        // EK: Yalnızca yerdeyken zıpla (havadayken üst üste dokunuş topu uçurmasın)
        if (!IsGrounded())
            return;

        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
    }

    // EK: Topun altında zemin var mı? (küre yarıçapı 0.5)
    bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, 0.6f);
    }

    // --------------------------
    // 2. ACCELEROMETER HAREKETİ
    // --------------------------
    void HandleAccelerometerMovement()
    {
        if (!calibrated)
            return;

        // EK: Başlangıç duruşuna göre eğim, titreşimi yumuşatılmış
        Vector3 raw = Input.acceleration - calibration;
        smoothTilt = Vector3.Lerp(smoothTilt, raw, smoothing * Time.fixedDeltaTime);
        Vector3 tilt = smoothTilt;

        // EK: Ölü bölge - çok küçük eğimler (sensör gürültüsü) topu hareket ettirmesin
        if (Mathf.Abs(tilt.x) < deadZone) tilt.x = 0;
        if (Mathf.Abs(tilt.y) < deadZone) tilt.y = 0;

        Vector3 movement = new Vector3(tilt.x, 0, tilt.y);

        // EK: Eğim topun HIZINI belirler: az eğ = yavaş, çok eğ = hızlı, düz tut = dur.
        // (Orijinalde rb.AddForce(movement * moveSpeed) topu sürekli hızlandırıyordu.)
        Vector3 targetVelocity = Vector3.ClampMagnitude(movement / fullTilt, 1f) * moveSpeed;
        Vector3 currentVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        rb.AddForce((targetVelocity - currentVelocity) * responsiveness, ForceMode.Acceleration);
    }

    // --------------------------
    // 3. GYROSCOPE ROTASYONU
    // --------------------------
    void HandleGyroscopeRotation()
    {
        Quaternion deviceRotation = Input.gyro.attitude;

        // Unity Gyro dönüş matrisi düzeltmesi
        deviceRotation = new Quaternion(deviceRotation.x, deviceRotation.y, -deviceRotation.z, -deviceRotation.w);

        transform.rotation = deviceRotation;
    }
}
