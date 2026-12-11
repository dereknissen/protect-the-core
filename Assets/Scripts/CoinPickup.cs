using UnityEngine;

public class CoinPickup : MonoBehaviour
{
    public int value = 1;

    private GameManagerScript gameManager;
    private bool collected = false;

    void Awake()
    {
        gameManager = FindFirstObjectByType<GameManagerScript>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected)
            return;

        if (other.CompareTag("Player"))
        {
            if (gameManager != null)
            {
                collected = true;
                gameManager.AddCoins(value);
                Destroy(gameObject);
            }
        }
    }
}