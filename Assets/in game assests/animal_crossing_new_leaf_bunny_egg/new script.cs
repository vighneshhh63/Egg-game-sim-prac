using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class EggTiltController : MonoBehaviour
{
    [Header("Movement")]
    public float moveForce = 15f;      // acceleration at full tilt
    public float maxSpeed = 6f;

    [Header("Tilt Settings")]
    [Range(0f, 0.3f)]
    public float deadZone = 0.04f;     // ignore tiny hand shake
    public float sensitivity = 3f;     // full force at roughly 20 degrees of tilt
    [Range(0.05f, 1f)]
    public float smoothing = 0.25f;    // lower = smoother, but slower to react

    [Header("Axis Fix (tick if tilt feels reversed)")]
    public bool invertX = false;       // left/right reversed
    public bool invertY = false;       // forward/back reversed

    [Header("Keep Egg Upright")]
    public bool keepUpright = true;    // egg never flips or rolls upside down
    public Transform visual;           // the egg MODEL (child object). It leans and wobbles only for looks
    public float leanAmount = 3f;      // degrees of lean per unit of speed
    public float maxLean = 20f;
    public float leanSmoothing = 10f;

    [Header("Jump")]
    public float jumpForce = 6f;
    public float groundCheckDistance = 0.6f;   // a bit more than the egg's half height
    public LayerMask groundMask = ~0;

    private Rigidbody rb;
    private Vector2 smoothedTilt;
    private bool calibrated;
    private ScreenOrientation lastOrientation;

    // Calibration reference (set from however the player is holding the phone)
    private Vector3 refRight;
    private Vector3 refForward;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        rb.interpolation = RigidbodyInterpolation.Interpolate;                // smooth camera follow at 60 fps
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // no tunnelling through thin floors

        // Egg can't tip over. The model leans for looks instead.
        if (keepUpright)
            rb.constraints = RigidbodyConstraints.FreezeRotation;

        // Landscape only (both landscape sides allowed)
        Screen.orientation = ScreenOrientation.AutoRotation;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;

        lastOrientation = Screen.orientation;

        if (Accelerometer.current != null)
            InputSystem.EnableDevice(Accelerometer.current);
    }

    void Update()
    {
        // Laptop testing: Space = jump
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            Jump();

        UpdateLean();
    }

    void FixedUpdate()
    {
        Vector2 input;

        if (Accelerometer.current != null)
        {
            // If the player flips the phone to the other landscape side, calibrate again
            if (Screen.orientation != lastOrientation)
            {
                lastOrientation = Screen.orientation;
                calibrated = false;
            }

            // Auto-calibrate on the first valid sensor reading, in any holding position
            if (!calibrated)
            {
                Calibrate();
                return;
            }

            smoothedTilt = Vector2.Lerp(smoothedTilt, ReadTilt(), smoothing);

            input = smoothedTilt;
            if (input.magnitude < deadZone)
                input = Vector2.zero;

            input *= sensitivity;
        }
        else
        {
            // No accelerometer (editor / laptop): WASD or arrow keys
            input = ReadKeyboard();
        }

        // Tilt -> world movement (X = right, Z = forward)
        Vector3 direction = Vector3.ClampMagnitude(new Vector3(input.x, 0f, input.y), 1f);

        rb.AddForce(direction * moveForce, ForceMode.Acceleration);

        // Limit horizontal speed (rb.linearVelocity = Unity 6; use rb.velocity on Unity 2022)
        Vector3 v = rb.linearVelocity;
        Vector3 horizontal = new Vector3(v.x, 0f, v.z);

        if (horizontal.magnitude > maxSpeed)
        {
            horizontal = horizontal.normalized * maxSpeed;
            rb.linearVelocity = new Vector3(horizontal.x, v.y, horizontal.z);
        }
    }

    // Screen directions expressed in the phone's own sensor axes (landscape)
    void GetScreenAxes(out Vector3 right, out Vector3 up)
    {
        if (Screen.orientation == ScreenOrientation.LandscapeRight)
        {
            right = new Vector3(0f, -1f, 0f);
            up = new Vector3(1f, 0f, 0f);
        }
        else // LandscapeLeft (default)
        {
            right = new Vector3(0f, 1f, 0f);
            up = new Vector3(-1f, 0f, 0f);
        }
    }

    // Called automatically. Stores "how the phone is held right now" as the neutral position.
    public void Calibrate()
    {
        if (Accelerometer.current == null) return;

        // Sensor can report zeros for the first frames. Wait for a real reading (gravity is ~1).
        Vector3 a = Accelerometer.current.acceleration.ReadValue();
        if (a.sqrMagnitude < 0.1f) return;

        Vector3 g0 = a.normalized;
        GetScreenAxes(out Vector3 right, out Vector3 up);

        // Two directions at right angles to the neutral gravity: sideways and forward
        refRight = Vector3.ProjectOnPlane(right, g0).normalized;
        refForward = Vector3.Cross(g0, refRight).normalized;
        if (Vector3.Dot(refForward, up) < 0f)
            refForward = -refForward;

        smoothedTilt = Vector2.zero;
        calibrated = true;
    }

    // Tilt away from the neutral position: x = right, y = forward. Zero when held at neutral.
    Vector2 ReadTilt()
    {
        Vector3 g = Accelerometer.current.acceleration.ReadValue().normalized;

        Vector2 t = new Vector2(Vector3.Dot(g, refRight), Vector3.Dot(g, refForward));

        if (invertX) t.x = -t.x;
        if (invertY) t.y = -t.y;
        return t;
    }

    Vector2 ReadKeyboard()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return Vector2.zero;

        float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
        float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);

        return new Vector2(x, y);
    }

    // The egg model leans in the movement direction, but the egg itself stays upright
    void UpdateLean()
    {
        if (visual == null || rb == null) return;

        Vector3 v = rb.linearVelocity;
        float pitch = Mathf.Clamp(v.z * leanAmount, -maxLean, maxLean);
        float roll = Mathf.Clamp(-v.x * leanAmount, -maxLean, maxLean);

        Quaternion target = Quaternion.Euler(pitch, 0f, roll);
        visual.localRotation = Quaternion.Slerp(visual.localRotation, target, leanSmoothing * Time.deltaTime);
    }

    // Hook this to the UI Jump button (OnClick)
    public void Jump()
    {
        if (rb == null || !IsGrounded()) return;
        rb.AddForce(Vector3.up * jumpForce, ForceMode.VelocityChange);
    }

    bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, groundCheckDistance,
                               groundMask, QueryTriggerInteraction.Ignore);
    }
}