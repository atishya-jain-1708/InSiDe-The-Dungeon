using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BoneFragment : MonoBehaviour
{
    public float destroyAfter = 3f;

    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 force, float torque)
    {
        rb.AddForce(force, ForceMode2D.Impulse);
        rb.AddTorque(torque, ForceMode2D.Impulse);

        Destroy(gameObject, destroyAfter);
    }
}