using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Put on the Egg (needs Rigidbody + Collider). Phone tilt only.
[RequireComponent(typeof(Rigidbody))]
public class EggTiltController : MonoBehaviour
{
    [Header("Movement")]
    public float maxSpeed = 6f;
    public float acceleration = 40f;     // how fast the egg reaches its target speed

    [Header("Tilt Settings")]
    [Range(0f, 0.3f)]
    public float deadZone = 0.03f;       // ignore tiny hand shake
    public float tiltSensitivity = 4f;   // full speed at roughly 15 degrees of tilt
    [Range(0.05f, 1f)]
    public float smoothing = 0.3f;       // lower = smoother, but slower to react

    [Header("Axis Fix (tick if tilt feels reversed)")]
    public bool invertX = false;         // left/right reversed
    public bool invertY = false;         // forward/back reversed

    [Header("Keep Egg Upright")]
    public bool keepUpright = true;
    public Transform visual;             // the egg MODEL (child). Leans for looks only
    public float leanAmount = 3f;
    public float maxLean = 20f;
    public float leanSmoothing = 10f;

    [Header("Jump")]
    public float jumpSpeed = 7f;

    [Header("Debug (optional)")]
    public TMPro.TMP_Text debugText;

    private Rigidbody rb;
    private Vector2 smoothedTilt;
    private bool calibrated;
    private ScreenOrientation lastOrientation;
    private Vector3 refRight;
    private Vector3 refForward;
    private float lastGroundedTime = -10f;

    // ---------- Sensor access (works with old, new or both input systems) ----------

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

    void StartSensor()
    {
#if ENABLE_INPUT_SYSTEM
        // We map the axes ourselves, so turn off Unity's automatic screen-rotation compensation
        InputSystem.settings.compensateForScreenOrientation = false;

        if (Accelerometer.current != null)
        {
            InputSystem.EnableDevice(Accelerometer.current);
            try { Accelerometer.current.samplingFrequency = 60f; }
            catch (System.Exception) { }
        }
#endif
    }

    // ---------- Unity events ----------

    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        if (keepUpright)
            rb.constraints = RigidbodyConstraints.FreezeRotation;

        Screen.orientation = ScreenOrientation.AutoRotation;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        lastOrientation = Screen.orientation;

        StartSensor();
    }

    void Update()
    {
        UpdateDebug();
        UpdateLean();
    }

    void FixedUpdate()
    {
        if (!SensorAvailable()) return;

        // Phone flipped to the other landscape side -> calibrate again
        if (Screen.orientation != lastOrientation)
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
        if (input.magnitude < deadZone)
            input = Vector2.zero;
        input *= tiltSensitivity;

        // Target speed from tilt. The egg speeds up or slows down towards it (friction doesn't matter)
        Vector3 direction = Vector3.ClampMagnitude(new Vector3(input.x, 0f, input.y), 1f);
        Vector3 targetVelocity = direction * maxSpeed;

        Vector3 v = rb.linearVelocity;
        Vector3 horizontal = new Vector3(v.x, 0f, v.z);
        horizontal = Vector3.MoveTowards(horizontal, targetVelocity, acceleration * Time.fixedDeltaTime);

        rb.linearVelocity = new Vector3(horizontal.x, v.y, horizontal.z);
    }

    // Any contact with a floor-like surface counts as grounded
    void OnCollisionStay(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                lastGroundedTime = Time.time;
                return;
            }
        }
    }

    // ---------- Tilt ----------

    void GetScreenAxes(out Vector3 right, out Vector3 up)
    {
        if (Screen.orientation == ScreenOrientation.LandscapeRight)
        {
            right = new Vector3(0f, -1f, 0f);
            up = new Vector3(1f, 0f, 0f);
        }
        else // LandscapeLeft
        {
            right = new Vector3(0f, 1f, 0f);
            up = new Vector3(-1f, 0f, 0f);
        }
    }

    // Saves how the phone is held right now as "neutral". Auto-called. Also works from a UI button.
    public void Calibrate()
    {
        if (!SensorAvailable()) return;

        Vector3 a = ReadAccel();
        if (a.sqrMagnitude < 0.1f) return;   // sensor not ready yet

        Vector3 g0 = a.normalized;
        GetScreenAxes(out Vector3 right, out Vector3 up);

        refRight = Vector3.ProjectOnPlane(right, g0).normalized;
        refForward = Vector3.Cross(g0, refRight).normalized;
        if (Vector3.Dot(refForward, up) < 0f)
            refForward = -refForward;

        smoothedTilt = Vector2.zero;
        calibrated = true;
    }

    // Tilt away from neutral: x = right, y = forward
    Vector2 ReadTilt()
    {
        Vector3 g = ReadAccel().normalized;
        Vector2 t = new Vector2(Vector3.Dot(g, refRight), Vector3.Dot(g, refForward));

        if (invertX) t.x = -t.x;
        if (invertY) t.y = -t.y;
        return t;
    }

    // ---------- Looks, debug, jump ----------

    void UpdateLean()
    {
        if (visual == null || rb == null) return;

        Vector3 v = rb.linearVelocity;
        float pitch = Mathf.Clamp(v.z * leanAmount, -maxLean, maxLean);
        float roll = Mathf.Clamp(-v.x * leanAmount, -maxLean, maxLean);

        Quaternion target = Quaternion.Euler(pitch, 0f, roll);
        visual.localRotation = Quaternion.Slerp(visual.localRotation, target, leanSmoothing * Time.deltaTime);
    }

    void UpdateDebug()
    {
        if (debugText == null) return;

        if (!SensorAvailable())
        {
            debugText.text = "NO ACCELEROMETER";
            return;
        }

        debugText.text = "raw: " + ReadAccel().ToString("F2") +
                         "\ncalibrated: " + calibrated +
                         "\ntilt: " + smoothedTilt.ToString("F2") +
                         "\nvel: " + rb.linearVelocity.ToString("F1") +
                         "\ngrounded: " + (Time.time - lastGroundedTime < 0.12f) +
                         "\nfps: " + (1f / Time.unscaledDeltaTime).ToString("F0");
    }

    // Hook to the UI Jump button (OnClick)
    public void Jump()
    {
        if (rb == null) return;
        if (Time.time - lastGroundedTime > 0.12f) return;   // not touching the ground

        Vector3 v = rb.linearVelocity;
        rb.linearVelocity = new Vector3(v.x, jumpSpeed, v.z);
        lastGroundedTime = -10f;                             // no double jump
    }
}