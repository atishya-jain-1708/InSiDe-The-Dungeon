using System.Collections;
using UnityEngine;

public class PlayerDamageFeedback : MonoBehaviour
{
    [Header("Animator")]
    [SerializeField] private string hurtTrigger = "Hurt";

    [Header("Hitstop (Freeze Frame)")]
    [SerializeField] private float hitstopDuration = 0.05f;

    private Animator anim;
    private PlayerMovement playerMovement;
    private Coroutine damageRoutine;

    void Awake()
    {
        anim = GetComponent<Animator>();
        playerMovement = GetComponent<PlayerMovement>();
    }

    // Hook this up to Health -> On Damaged (Transform) -> Dynamic Transform in the Inspector
    public void OnPlayerDamaged(Transform attacker)
    {
        if (damageRoutine != null)
            StopCoroutine(damageRoutine);

        damageRoutine = StartCoroutine(DamageFeedbackRoutine(attacker));
    }

    private IEnumerator DamageFeedbackRoutine(Transform attacker)
    {
        // 1. Cancel dash and apply knockback direction first so Animator isn't locked in Dash
        if (playerMovement != null)
        {
            float knockbackDir = attacker != null
                ? (transform.position.x >= attacker.position.x ? 1f : -1f)
                : -Mathf.Sign(transform.localScale.x);

            playerMovement.ApplyKnockback(knockbackDir);
        }

        if (anim != null)
            anim.SetTrigger(hurtTrigger);

        if (hitstopDuration > 0f)
        {
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(hitstopDuration);
            Time.timeScale = 1f;
        }

        damageRoutine = null;
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
    }
}