using UnityEngine;

// Put on the Egg. Sends the egg back to its start when the Reset button is pressed or it falls off the level.
[RequireComponent(typeof(Rigidbody))]
public class EggRespawn : MonoBehaviour
{
    public Transform spawnPoint;           // optional. If empty, the egg returns to where it starts in the scene
    public float fallLimit = -10f;         // respawn if the egg falls below this height (Y)

    private Rigidbody rb;
    private Vector3 startPosition;
    private Quaternion startRotation;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        Transform origin = spawnPoint != null ? spawnPoint : transform;
        startPosition = origin.position;
        startRotation = origin.rotation;
    }

    void Update()
    {
        if (transform.position.y < fallLimit)
            Respawn();
    }

    // Hook to the Reset button (OnClick)
    public void Respawn()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.position = startPosition;
        rb.rotation = startRotation;
        transform.SetPositionAndRotation(startPosition, startRotation);

        // Stars come back whenever the egg respawns (Reset button or fall)
        if (GameManager.Instance != null)
            GameManager.Instance.ResetStars();
    }
}