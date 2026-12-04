
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class RepeatContactDamage : MonoBehaviour
{
    [Header("Damage Settings")]
    public int damage = 1;

    [Tooltip("Seconds between damage attempts.")]
    public float damageInterval = 0.2f;

    [Header("Player Detection")]
    public string playerTag = "Player";

    private readonly HashSet<Collider2D> touchingPlayer =
        new HashSet<Collider2D>();

    private Coroutine damageRoutine;

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayerEnter(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        CheckPlayerExit(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CheckPlayerEnter(collision.collider);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        CheckPlayerExit(collision.collider);
    }

    private void CheckPlayerEnter(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        touchingPlayer.Add(other);

        if (damageRoutine == null)
            damageRoutine = StartCoroutine(DamagePlayer());
    }

    private void CheckPlayerExit(Collider2D other)
    {
        touchingPlayer.Remove(other);

        if (touchingPlayer.Count == 0 && damageRoutine != null)
        {
            StopCoroutine(damageRoutine);
            damageRoutine = null;
        }
    }

    private IEnumerator DamagePlayer()
    {
        while (touchingPlayer.Count > 0)
        {
            List<Collider2D> colliders =
                new List<Collider2D>(touchingPlayer);

            foreach (Collider2D playerCollider in colliders)
            {
                if (playerCollider == null)
                {
                    touchingPlayer.Remove(playerCollider);
                    continue;
                }

                PlayerHealth health =
                    playerCollider.GetComponentInParent<PlayerHealth>();

                if (health != null)
                    health.TakeDamage(damage);
            }

            yield return new WaitForSeconds(
                Mathf.Max(0.05f, damageInterval)
            );
        }

        damageRoutine = null;
    }
}
