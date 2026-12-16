
using UnityEngine;

public class TargetHealth : MonoBehaviour
{
    [Min(1f)] public float health = 50f;

    private bool isDead;
    public bool IsDead => isDead;

    public void PreventDamage()
    {
        isDead = true;
    }

    public void TakeDamage(float damage)
    {
        if (isDead || damage <= 0f)
            return;

        EnemyDeathEffect deathEffect =
            GetComponentInParent<EnemyDeathEffect>();

        if (deathEffect != null && deathEffect.IsDying)
        {
            PreventDamage();
            return;
        }

        health = Mathf.Max(0f, health - damage);

        Debug.Log(
            gameObject.name + " health remaining: " + health
        );

        if (health > 0f)
            return;

        isDead = true;

        if (deathEffect != null)
        {
            deathEffect.Die();
            return;
        }

        // Fallback if the enemy is missing its death effect.
        EnemyFollowCore follow =
            GetComponentInParent<EnemyFollowCore>();

        GameObject enemy = follow != null
            ? follow.gameObject
            : gameObject;

        foreach (TargetHealth target in
                 enemy.GetComponentsInChildren<TargetHealth>(true))
        {
            target.PreventDamage();
        }

        foreach (Collider col in
                 enemy.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }

        if (follow != null)
        {
            follow.enabled = false;

            if (follow.gameManagerScript != null)
                follow.gameManagerScript.enemyDefeated();
        }

        Debug.LogWarning(
            "Enemy is missing EnemyDeathEffect: " + enemy.name
        );

        Destroy(enemy);
    }

    [ContextMenu("Apply Green Zombie Health (50)")]
    private void ApplyGreenHealth()
    {
        ApplyHealthPreset(50f);
    }

    [ContextMenu("Apply Red Zombie Health (100)")]
    private void ApplyRedHealth()
    {
        ApplyHealthPreset(100f);
    }

    [ContextMenu("Apply Blue Zombie Health (150)")]
    private void ApplyBlueHealth()
    {
        ApplyHealthPreset(150f);
    }

    [ContextMenu("Apply Boss Zombie Health (450)")]
    private void ApplyBossHealth()
    {
        ApplyHealthPreset(450f);
    }

    private void ApplyHealthPreset(float amount)
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning(
                "Apply health presets outside Play Mode."
            );
            return;
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(
            this,
            "Apply Zombie Health"
        );
#endif

        health = amount;

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);

        UnityEditor.PrefabUtility
            .RecordPrefabInstancePropertyModifications(this);
#endif
    }
}
