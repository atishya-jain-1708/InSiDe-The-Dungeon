// Assets/Scripts/Boss/Attacks/FloorWave.cs
// A wave of soul fire that rolls along the surface it starts on (slam shockwaves, scythe sweep).
// Hurts the player on touch; ends at a wall or where its floor/bridge ends. Jump over it.

using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FloorWave : MonoBehaviour
{
    [SerializeField] private float lifetime = 6f;
    [SerializeField] private string targetTag = "Player";

    private float dir, speed;
    private int damage;
    private LayerMask ground;
    private bool launched;
    private float surfaceY;
    private SpriteRenderer sr;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        sr = GetComponent<SpriteRenderer>();
    }

    public void Launch(float direction, float waveSpeed, int waveDamage, LayerMask groundMask)
    {
        dir = Mathf.Sign(direction);
        speed = waveSpeed;
        damage = waveDamage;
        ground = groundMask;
        surfaceY = transform.position.y;
        if (sr != null) sr.flipX = dir < 0f;           // the art travels right
        launched = true;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (!launched) return;
        float step = speed * Time.deltaTime;
        Vector2 pos = transform.position;
        RaycastHit2D wall = Physics2D.Raycast(new Vector2(pos.x, surfaceY + 0.4f), new Vector2(dir, 0f), step + 0.3f, ground);
        if (wall.collider != null && !wall.collider.isTrigger && !wall.collider.usedByEffector) { Destroy(gameObject); return; }
        RaycastHit2D floor = Physics2D.Raycast(new Vector2(pos.x + dir * 0.4f, surfaceY + 0.3f), Vector2.down, 0.7f, ground);
        if (floor.collider == null) { Destroy(gameObject); return; }
        transform.position = new Vector2(pos.x + dir * step, surfaceY);
    }

    private void OnTriggerEnter2D(Collider2D other) => Hit(other);
    private void OnTriggerStay2D(Collider2D other) => Hit(other);

    private void Hit(Collider2D other)
    {
        GameObject who = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (!who.CompareTag(targetTag)) return;
        if (who.TryGetComponent(out Health health) && !health.IsDead) health.TakeDamage(damage, transform);
    }
}
