using UnityEngine;

// Put on a Star or on the Goal (nest). The object's collider must have "Is Trigger" ticked.
public class Collectable : MonoBehaviour
{
    public enum Kind { Star, Goal }
    public Kind kind = Kind.Star;
    public float spinSpeed = 90f;     // stars spin

    void Update()
    {
        if (kind == Kind.Star)
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<EggTiltController>() == null) return;   // only the egg counts
        if (GameManager.Instance == null) return;

        if (kind == Kind.Star)
        {
            gameObject.SetActive(false);          // hide it, the Reset button brings it back
            GameManager.Instance.RefreshText();
        }
        else
        {
            GameManager.Instance.NextLevel();
        }
    }
}