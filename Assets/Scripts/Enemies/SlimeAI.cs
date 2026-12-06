
using UnityEngine;

public class SlimeAI : MonoBehaviour
{
    public float speed = 2f;

    public float leftPoint = 1f;
    public float rightPoint = 4f;

    private Rigidbody2D rb;
    private SpriteRenderer sr;

    private int direction = 1;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (rb.position.x >= rightPoint)
        {
            direction = -1;
        }
        else if (rb.position.x <= leftPoint)
        {
            direction = 1;
        }

        if (sr != null)
        {
            sr.flipX = direction < 0;
        }
    }

    void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(
            direction * speed,
            rb.linearVelocity.y
        );
    }
}

