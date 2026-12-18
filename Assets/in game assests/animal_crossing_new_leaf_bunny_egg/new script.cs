
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class EggTiltController : MonoBehaviour
{
    [Header("Movement")]
    public float moveForce = 12f;
    public float maxSpeed = 6f;

    [Header("Tilt Settings")]
    [Range(0f, 0.5f)]
    public float deadZone = 0.05f;

    public float sensitivity = 2f;

    [Header("Egg Balance")]
    public Vector3 centerOfMassOffset =
        new Vector3(0f, -0.15f, 0f);

    private Rigidbody rb;
    private Vector2 neutralTilt;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        // Make the egg slightly bottom-heavy
        rb.centerOfMass = centerOfMassOffset;

        // Enable mobile accelerometer
        if (Accelerometer.current != null)
        {
            InputSystem.EnableDevice(Accelerometer.current);
        }
        else
        {
            Debug.LogWarning("No accelerometer detected!");
        }
    }

    void FixedUpdate()
    {
        if (Accelerometer.current == null)
            return;

        // Read phone tilt
        Vector3 sensor =
            Accelerometer.current.acceleration.ReadValue();

        Vector2 tilt = new Vector2(sensor.x, sensor.y);

        // Remove calibrated neutral position
        tilt -= neutralTilt;

        // Ignore tiny movements
        if (tilt.magnitude < deadZone)
            tilt = Vector2.zero;

        // Convert phone tilt into world movement
        Vector3 direction = new Vector3(
            tilt.x,
            0f,
            tilt.y
        );

        direction = Vector3.ClampMagnitude(direction, 1f);

        // Apply force to egg
        rb.AddForce(
            direction * moveForce * sensitivity,
            ForceMode.Force
        );

        // Limit horizontal speed
        Vector3 horizontalVelocity =
            new Vector3(rb.linearVelocity.x, 0f,
                        rb.linearVelocity.z);

        if (horizontalVelocity.magnitude > maxSpeed)
        {
            horizontalVelocity =
                horizontalVelocity.normalized * maxSpeed;

            rb.linearVelocity = new Vector3(
                horizontalVelocity.x,
                rb.linearVelocity.y,
                horizontalVelocity.z
            );
        }
    }

    // Call this from a UI Button to calibrate
    public void Calibrate()
    {
        if (Accelerometer.current == null)
            return;

        Vector3 sensor =
            Accelerometer.current.acceleration.ReadValue();

        neutralTilt = new Vector2(sensor.x, sensor.y);

        Debug.Log("Egg controls calibrated!");
    }

    void OnDisable()
    {
        if (Accelerometer.current != null)
        {
            InputSystem.DisableDevice(Accelerometer.current);
        }
    }
}
