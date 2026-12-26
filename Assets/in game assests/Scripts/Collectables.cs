using UnityEngine;

// Put on every Star, Hazard and Goal. Its collider must have "Is Trigger" ticked.
public class Collectable : MonoBehaviour
{
    public enum Kind { Star, Hazard, Goal }
    public Kind kind = Kind.Star;
    public float spinSpeed = 90f;

    void Update()
    {
        if (kind == Kind.Star)
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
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
        }
    }
}