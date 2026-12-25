using UnityEngine;

public class AnimationSlime : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator anim;

    private float Xvelocity;
    void Awake()
    {
        rb=GetComponent<Rigidbody2D>();
        anim=GetComponent<Animator>();

    }

    void Update()
    {
        Xvelocity=rb.linearVelocity.x;
        anim.SetFloat("Xvelocity", Mathf.Abs(Xvelocity));
    }
}
