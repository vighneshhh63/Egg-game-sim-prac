using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Put on the Egg (Rigidbody + Mesh Collider with Convex ticked). Tilt the phone and the egg rolls.
[RequireComponent(typeof(Rigidbody))]
public class EggTiltController : MonoBehaviour
{
    [Header("Rolling")]
    public float rollTorque = 25f;       // how hard tilt spins the egg
    public float assistForce = 8f;       // small push so it reacts quickly
    public float maxSpeed = 7f;
    public float angularDamping = 0.8f;  // higher = stops rolling sooner

    [Header("Tilt")]
    public float tiltSensitivity = 4f;   // full power at roughly 15 degrees
    [Range(0f, 0.3f)] public float deadZone = 0.03f;
    [Range(0.05f, 1f)] public float smoothing = 0.3f;
    public bool invertX = true;
    public bool invertY = true;

    [Header("Jump")]
    public float jumpSpeed = 7f;

    [Header("Respawn")]
    public Transform spawnPoint;         // optional. If empty, the egg returns to where it starts in the scene
    public float fallLimit = -10f;       // falling below this height (Y) = respawn
    public GameObject omelet;            // switched off at the start. Appears where the egg dies
    public float omeletYOffset = -0.4f;  // moves the omelet down to the floor. Adjust to your model

    private Rigidbody rb;
    private Vector2 smoothedTilt;
    private bool calibrated;
    private ScreenOrientation lastOrientation;
    private Vector3 refRight, refForward;
    private float lastGroundedTime = -10f;

    private bool isDead;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Renderer[] eggRenderers;
    private Collider[] eggColliders;

    // ---- sensor (works with old, new or both input systems) ----

    bool SensorAvailable()
    {
#if ENABLE_INPUT_SYSTEM
        return Accelerometer.current != null;
#else
        return SystemInfo.supportsAccelerometer;
#endif
    }

    Vector3 ReadAccel()
    {
#if ENABLE_INPUT_SYSTEM
        return Accelerometer.current.acceleration.ReadValue();
#else
        return -Input.acceleration;
#endif
    }

    // ---- setup ----

    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.None;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.maxAngularVelocity = 30f;     // default 7 is too low for a fast roll
        rb.angularDamping = angularDamping;

        eggRenderers = GetComponentsInChildren<Renderer>();
        eggColliders = GetComponentsInChildren<Collider>();

        Transform origin = spawnPoint != null ? spawnPoint : transform;
        startPosition = origin.position;
        startRotation = origin.rotation;

        if (omelet != null)
            omelet.SetActive(false);

        Screen.orientation = ScreenOrientation.AutoRotation;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        lastOrientation = Screen.orientation;

#if ENABLE_INPUT_SYSTEM
        InputSystem.settings.compensateForScreenOrientation = false;
        if (Accelerometer.current != null)
        {
            InputSystem.EnableDevice(Accelerometer.current);
            try { Accelerometer.current.samplingFrequency = 60f; } catch (System.Exception) { }
        }
#endif
    }

    void Update()
    {
        // Fell off the level: same as pressing Reset
        if (!isDead && transform.position.y < fallLimit)
            Respawn();
    }

    // ---- movement ----

    void FixedUpdate()
    {
        if (isDead || !SensorAvailable()) return;

        if (Screen.orientation != lastOrientation)   // phone flipped to the other landscape side
        {
            lastOrientation = Screen.orientation;
            calibrated = false;
        }

        if (!calibrated)
        {
            Calibrate();
            return;
        }

        smoothedTilt = Vector2.Lerp(smoothedTilt, ReadTilt(), smoothing);

        Vector2 input = smoothedTilt;
        if (input.magnitude < deadZone) input = Vector2.zero;
        input *= tiltSensitivity;

        Vector3 direction = Vector3.ClampMagnitude(new Vector3(input.x, 0f, input.y), 1f);

        // Torque rolls the egg, friction drives it forward
        rb.AddTorque(Vector3.Cross(Vector3.up, direction) * rollTorque, ForceMode.Acceleration);
        rb.AddForce(direction * assistForce, ForceMode.Acceleration);

        Vector3 v = rb.linearVelocity;
        Vector3 flat = new Vector3(v.x, 0f, v.z);
        if (flat.magnitude > maxSpeed)
        {
            flat = flat.normalized * maxSpeed;
            rb.linearVelocity = new Vector3(flat.x, v.y, flat.z);
        }
    }

    // ---- tilt calibration: any holding position works ----

    // Called automatically at start. Also hook to a UI button if you want.
    public void Calibrate()
    {
        if (!SensorAvailable()) return;

        Vector3 a = ReadAccel();
        if (a.sqrMagnitude < 0.1f) return;   // sensor not ready yet

        Vector3 g0 = a.normalized;

        Vector3 right, up;
        if (Screen.orientation == ScreenOrientation.LandscapeRight)
        {
            right = new Vector3(0f, -1f, 0f);
            up = new Vector3(1f, 0f, 0f);
        }
        else
        {
            right = new Vector3(0f, 1f, 0f);
            up = new Vector3(-1f, 0f, 0f);
        }

        refRight = Vector3.ProjectOnPlane(right, g0).normalized;
        refForward = Vector3.Cross(g0, refRight).normalized;
        if (Vector3.Dot(refForward, up) < 0f) refForward = -refForward;

        smoothedTilt = Vector2.zero;
        calibrated = true;
    }

    Vector2 ReadTilt()
    {
        Vector3 g = ReadAccel().normalized;
        Vector2 t = new Vector2(Vector3.Dot(g, refRight), Vector3.Dot(g, refForward));
        if (invertX) t.x = -t.x;
        if (invertY) t.y = -t.y;
        return t;
    }

    // ---- jump ----

    void OnCollisionStay(Collision c)
    {
        for (int i = 0; i < c.contactCount; i++)
        {
            if (c.GetContact(i).normal.y > 0.5f)
            {
                lastGroundedTime = Time.time;
                return;
            }
        }
    }

    // Hook to the UI Jump button (OnClick)
    public void Jump()
    {
        if (isDead || rb == null || Time.time - lastGroundedTime > 0.12f) return;

        Vector3 v = rb.linearVelocity;
        rb.linearVelocity = new Vector3(v.x, jumpSpeed, v.z);
        lastGroundedTime = -10f;
    }

    // ---- die and respawn ----

    // Called by a Hazard. The egg is hidden and the omelet appears where it was.
    public void Die()
    {
        if (isDead) return;
        isDead = true;

        if (omelet != null)
        {
            omelet.transform.position = transform.position + new Vector3(0f, omeletYOffset, 0f);
            omelet.SetActive(true);
        }

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        SetEggVisible(false);
    }

    // Hook to the Reset button (OnClick). Also runs when the egg falls.
    public void Respawn()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();

        if (omelet != null)
            omelet.SetActive(false);

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = startPosition;
        rb.rotation = startRotation;
        transform.SetPositionAndRotation(startPosition, startRotation);

        SetEggVisible(true);
        isDead = false;

        if (GameManager.Instance != null)
            GameManager.Instance.ResetStars();
    }

    void SetEggVisible(bool visible)
    {
        foreach (Renderer r in eggRenderers) r.enabled = visible;
        foreach (Collider c in eggColliders) c.enabled = visible;
    }
}