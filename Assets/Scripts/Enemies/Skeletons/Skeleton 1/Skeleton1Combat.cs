using UnityEngine;
using System.Collections;

public class Skeleton1Combat : MonoBehaviour
{
    [Header("Attack Settings")]
    public int attackDamage = 1;
    public float attackCooldown = 1.5f;

    [Header("Attack Timing")]
    public float preparationTime = 0.2f;
    public float recoveryTime = 0.3f;

    [Header("Attack Point")]
    public Transform attackPoint;
    public Vector2 attackSize = new Vector2(1.2f, 1f);

    [Header("Detection")]
    public LayerMask playerLayer;

    private bool isAttacking = false;
    private bool canAttack = true;

    public bool IsAttacking => isAttacking;

    public void TryAttack()
    {
        if (!canAttack || isAttacking)
            return;

        if (attackPoint == null)
        {
            Debug.LogWarning("Skeleton1 AttackPoint is not assigned!");
            return;
        }

        StartCoroutine(PerformAttack());
    }

    private IEnumerator PerformAttack()
    {
        isAttacking = true;
        canAttack = false;

        Debug.Log("Skeleton1 is preparing to attack!");

        // Stage 1: Preparation
        yield return new WaitForSeconds(preparationTime);

        // Stage 2: Attack
        Debug.Log("Skeleton1 performs sword slash!");

        Collider2D hitPlayer = Physics2D.OverlapBox(
            attackPoint.position,
            attackSize,
            0f,
            playerLayer
        );

        if (hitPlayer != null)
        {
            Health playerHealth = hitPlayer.GetComponentInParent<Health>();

            if (playerHealth != null)
            {
                playerHealth.TakeDamage(attackDamage, transform);

                Debug.Log("Skeleton1 hit Player! Damage: " + attackDamage);
            }
            else
            {
                Debug.LogWarning("Player detected, but Health component was not found!");
            }
        }
        else
        {
            Debug.Log("Skeleton1 missed the attack!");
        }

        // Stage 3: Recovery
        yield return new WaitForSeconds(recoveryTime);

        isAttacking = false;

        Debug.Log("Skeleton1 attack finished!");

        // Cooldown
        yield return new WaitForSeconds(attackCooldown);

        canAttack = true;
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(attackPoint.position, attackSize);
        }
    }
}