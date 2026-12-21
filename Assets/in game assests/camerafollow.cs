using UnityEngine;

// Put on the Main Camera. Follows the egg's POSITION only. The camera never rotates with the egg.
public class CameraFollow : MonoBehaviour
{
    public Transform target;                              // optional: found automatically if empty
    public Vector3 offset = new Vector3(0f, 6f, -9f);     // behind and above the egg
    public float lookDownAngle = 30f;                     // fixed camera tilt
    public float smoothTime = 0.12f;

    private Vector3 velocity;

    void Start()
    {
        if (target == null)
        {
            EggTiltController egg = FindFirstObjectByType<EggTiltController>();
            if (egg != null) target = egg.transform;
        }

        transform.rotation = Quaternion.Euler(lookDownAngle, 0f, 0f);

        if (target != null)
            transform.position = target.position + offset;   // start in place, no fly-in
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = target.position + offset;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }
}