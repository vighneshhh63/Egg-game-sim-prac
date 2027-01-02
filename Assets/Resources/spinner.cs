using UnityEngine;

public class spinner : MonoBehaviour
{
    public float spinSpeed = 90f;
    // Update is called once per frame
    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }
}
