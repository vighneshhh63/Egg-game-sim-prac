using UnityEngine;

// Put on every Star, Hazard and Goal. Its collider must have "Is Trigger" ticked.
public class Collectable : MonoBehaviour
{
    public enum Kind { Star, Hazard, Goal, Spinner }   // Spinner only spins, it does nothing else
    public Kind kind = Kind.Star;

    [Header("Spin")]
    public bool spin = false;               // tick to make any kind spin (for example a Star). Spinner always spins
    public Vector3 spinAxis = Vector3.up;   // which way it turns (0,1,0 = flat spin, 1,0,0 = forward roll)
    public float spinSpeed = 90f;           // degrees per second

    void Update()
    {
        if (spin || kind == Kind.Spinner)
            transform.Rotate(spinAxis, spinSpeed * Time.deltaTime, Space.Self);
    }

    void OnTriggerEnter(Collider other)
    {
        EggTiltController egg = other.GetComponentInParent<EggTiltController>();
        if (egg == null) return;   // only the egg counts

        switch (kind)
        {
            case Kind.Star:
                gameObject.SetActive(false);          // hidden. Reset brings it back
                if (GameManager.Instance != null)
                    GameManager.Instance.RefreshText();
                break;

            case Kind.Hazard:
                egg.Die();
                break;

            case Kind.Goal:
                if (GameManager.Instance != null)
                    GameManager.Instance.NextLevel();
                break;

                // Kind.Spinner: does nothing when touched
        }
    }
}