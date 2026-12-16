
using UnityEngine;

public class MedPackPickup : MonoBehaviour
{
    [Header("Healing Settings")]
    [Min(1)] public int livesRestored = 1;

    [HideInInspector]
    public GameManagerScript gameManager;

    private bool collected;

    private void Awake()
    {
        if (gameManager == null)
        {
            gameManager =
                FindFirstObjectByType<GameManagerScript>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected)
            return;

        Transform playerTransform = other.transform;

        while (playerTransform != null)
        {
            if (playerTransform.CompareTag("Player"))
            {
                CollectMedPack();
                return;
            }

            playerTransform = playerTransform.parent;
        }
    }

    private void CollectMedPack()
    {
        if (collected)
            return;

        if (gameManager == null)
        {
            gameManager =
                FindFirstObjectByType<GameManagerScript>();
        }

        if (gameManager == null)
        {
            Debug.LogError(
                "Could not find GameManager in the scene!"
            );

            return;
        }

        if (!gameManager.isPlaying)
            return;

        // Keep the med pack if the core is already full.
        if (!gameManager.RestoreCore(
                Mathf.Max(1, livesRestored)))
        {
            return;
        }

        collected = true;

        Debug.Log(
            "MED PACK COLLECTED! Core health restored!"
        );

        Destroy(gameObject);
    }
}
