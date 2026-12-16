
using System.Collections;
using UnityEngine;

public class EnemyDeathEffect : MonoBehaviour
{
    [Header("Death Effect")]
    public float effectDuration = 0.5f;
    public float growMultiplier = 1.8f;
    public Color flashColor = Color.cyan;

    private bool isDying;
    public bool IsDying => isDying;

    private Vector3 originalScale;
    private Renderer[] enemyRenderers;
    private Color[] originalColors;
    private MaterialPropertyBlock propertyBlock;

    public GameManagerScript gameManagerScript;

    void Awake()
    {
        originalScale = transform.localScale;

        enemyRenderers =
            GetComponentsInChildren<Renderer>();

        originalColors =
            new Color[enemyRenderers.Length];

        propertyBlock = new MaterialPropertyBlock();

        for (int i = 0; i < enemyRenderers.Length; i++)
        {
            originalColors[i] = Color.white;

            Material[] materials =
                enemyRenderers[i].sharedMaterials;

            if (materials.Length > 0 &&
                materials[0] != null)
            {
                Material mat = materials[0];

                if (mat.HasProperty("_BaseColor"))
                {
                    originalColors[i] =
                        mat.GetColor("_BaseColor");
                }
                else if (mat.HasProperty("_Color"))
                {
                    originalColors[i] =
                        mat.GetColor("_Color");
                }
            }
        }
    }

    public void Die()
    {
        if (isDying)
            return;

        isDying = true;

        // Stop enemy movement immediately.
        foreach (EnemyFollowCore movement in
                 GetComponentsInChildren<EnemyFollowCore>(true))
        {
            movement.enabled = false;
        }

        // Prevent additional damage.
        foreach (TargetHealth target in
                 GetComponentsInChildren<TargetHealth>(true))
        {
            target.PreventDamage();
        }

        // Prevent bullets from hitting dead enemies.
        foreach (Collider col in
                 GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }

        // Stop physics movement.
        foreach (Rigidbody rb in
                 GetComponentsInChildren<Rigidbody>(true))
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
        }

        if (gameManagerScript == null)
        {
            gameManagerScript =
                FindFirstObjectByType<GameManagerScript>();
        }

        // Count the enemy defeat exactly once.
        if (gameManagerScript != null)
        {
            gameManagerScript.enemyDefeated();
        }
        else
        {
            Debug.LogWarning(
                "EnemyDeathEffect: GameManager not assigned!"
            );
        }

        StartCoroutine(PlayDeathEffect());
    }

    IEnumerator PlayDeathEffect()
    {
        float elapsed = 0f;

        float duration =
            Mathf.Max(0.01f, effectDuration);

        while (elapsed < duration)
        {
            float progress =
                Mathf.Clamp01(elapsed / duration);

            // Grow the zombie during its death effect.
            transform.localScale = Vector3.Lerp(
                originalScale,
                originalScale * growMultiplier,
                progress
            );

            for (int i = 0; i < enemyRenderers.Length; i++)
            {
                Renderer rend = enemyRenderers[i];

                if (rend == null)
                    continue;

                Color currentColor = Color.Lerp(
                    flashColor,
                    originalColors[i],
                    progress
                );

                rend.GetPropertyBlock(propertyBlock);

                propertyBlock.SetColor(
                    "_BaseColor",
                    currentColor
                );

                propertyBlock.SetColor(
                    "_Color",
                    currentColor
                );

                rend.SetPropertyBlock(propertyBlock);
            }

            // Continue the death effect during wave pauses.
            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        Destroy(gameObject);
    }
}
