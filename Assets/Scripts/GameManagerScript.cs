using System.Collections;
using UnityEngine;
using TMPro;

public class GameManagerScript : MonoBehaviour
{
    [Header("Game Settings")]
    public int maxLives = 3;
    public int enemiesToStop = 5;
    public int totalWaves = 4;

    [Header("Game State")]
    public bool isPlaying;
    public int enemiesStopped;
    public int health;
    public int currentWave = 1;

    [Header("Wave Settings")]
    public float startingEnemySpeed = 1.5f;
    public float speedIncreasePerWave = 0.5f;
    public float wavePauseDuration = 3f;
    public float bossMovementSpeed = 1.75f;

    [Header("Enemy Spawning")]
    public Transform enemiesWrapper;
    public Transform enemySpawnPoints;

    [Header("Zombie Prefabs")]
    public GameObject greenZombiePrefab;
    public GameObject redZombiePrefab;
    public GameObject blueZombiePrefab;
    public GameObject bossZombiePrefab;

    public float spawnDelay = 1f;

    [Header("Simultaneous Enemies")]
    [Min(1)] public int wave1MaxActiveEnemies = 1;
    [Min(1)] public int wave2MaxActiveEnemies = 2;
    [Min(1)] public int wave3MaxActiveEnemies = 3;

    [Header("UI References")]
    public GameObject hud;
    public GameObject winScreen;
    public GameObject loseScreen;

    [Header("Wave UI References")]
    public TMP_Text winText;
    public TMP_Text loseText;
    public GameObject replayButton;

    [Header("Shop & Currency References")]
    public PlayerCurrency playerCurrency;
    public AccessShop accessShop;

    [Header("Med Pack Spawning")]
    public GameObject medPackPrefab;
    public Transform medPackSpawnPoints;
    public float minMedPackSpawnTime = 25f;
    public float maxMedPackSpawnTime = 45f;

    [Header("HUD Wave Counter")]
    public TMP_Text currentWaveText;
    public TMP_Text enemiesRemainingText;
    public TMP_Text livesText;

    private int lastDisplayedHealth = -1;
    private GameObject currentMedPack;

    private bool isSpawning = false;
    private bool isTransitioningWave = false;
    private int enemiesStoppedThisWave = 0;
    private int enemiesSpawnedThisWave = 0;

    [ContextMenu("Apply Recommended Balance")]
    private void ApplyRecommendedBalance()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Apply balance settings outside Play Mode.");
            return;
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(this, "Apply Game Balance");
#endif

        maxLives = 3;
        enemiesToStop = 5;
        totalWaves = 4;

        startingEnemySpeed = 1.5f;
        speedIncreasePerWave = 0.5f;
        bossMovementSpeed = 1.75f;

        spawnDelay = 1f;

        wave1MaxActiveEnemies = 1;
        wave2MaxActiveEnemies = 2;
        wave3MaxActiveEnemies = 3;

        minMedPackSpawnTime = 25f;
        maxMedPackSpawnTime = 45f;

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
#endif
    }

    void Awake()
    {
        if (playerCurrency == null)
            playerCurrency =
                GetComponent<PlayerCurrency>() ??
                FindFirstObjectByType<PlayerCurrency>();

        if (accessShop == null)
            accessShop =
                GetComponent<AccessShop>() ??
                FindFirstObjectByType<AccessShop>();
    }

    void Start()
    {
        startGame();
    }

    void Update()
    {
        // The PauseMenu now handles Escape and pausing.
        if (PauseMenu.IsPaused || !isPlaying)
            return;

        if (health != lastDisplayedHealth)
        {
            updateLivesUI();
        }

        if (health <= 0)
        {
            isPlaying = false;
            playerLost();
            return;
        }

        if (enemiesStoppedThisWave >= GetEnemiesRequiredForWave() &&
            !isTransitioningWave)
        {
            StartCoroutine(completeWave());
            return;
        }

        if (enemiesWrapper == null)
            return;

        if (!isSpawning && GetAvailableSpawnSlots() > 0)
        {
            StartCoroutine(spawnEnemyWithDelay());
        }
    }

    public void startGame()
    {
        Debug.Log("Starting game");

        StopAllCoroutines();

        Time.timeScale = 1f;

        isSpawning = false;
        isTransitioningWave = false;
        isPlaying = false;

        if (accessShop != null)
            accessShop.ResetShop();

        if (playerCurrency != null)
            playerCurrency.ResetCurrency();

        clearUIs();
        clearEnemies();

        if (currentMedPack != null)
        {
            Destroy(currentMedPack);
            currentMedPack = null;
        }

        enemiesStopped = 0;
        enemiesStoppedThisWave = 0;
        enemiesSpawnedThisWave = 0;

        health = maxLives;
        currentWave = 1;

        updateWaveUI();
        updateLivesUI();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        isPlaying = true;

        Debug.Log("Wave 1 started!");

        StartCoroutine(SpawnMedPacks());
    }

    int GetMaxActiveEnemiesForWave()
    {
        if (currentWave == totalWaves)
            return 1;

        if (currentWave == 1)
            return Mathf.Max(1, wave1MaxActiveEnemies);

        if (currentWave == 2)
            return Mathf.Max(1, wave2MaxActiveEnemies);

        return Mathf.Max(1, wave3MaxActiveEnemies);
    }

    int GetAvailableSpawnSlots()
    {
        if (enemiesWrapper == null)
            return 0;

        int liveEnemies = enemiesWrapper.childCount;

        int openActiveSlots =
            GetMaxActiveEnemiesForWave() - liveEnemies;

        int remainingEnemySlots =
            GetEnemiesRequiredForWave() -
            enemiesStoppedThisWave -
            liveEnemies;

        return Mathf.Max(
            0,
            Mathf.Min(openActiveSlots, remainingEnemySlots)
        );
    }

    IEnumerator spawnEnemyWithDelay()
    {
        isSpawning = true;

        int scheduledWave = currentWave;

        yield return new WaitForSeconds(spawnDelay);

        if (currentWave != scheduledWave)
            yield break;

        if (isPlaying && !isTransitioningWave)
        {
            int spawnCount = GetAvailableSpawnSlots();

            int pointCount = enemySpawnPoints != null
                ? enemySpawnPoints.childCount
                : 0;

            int[] spawnOrder = new int[pointCount];

            for (int i = 0; i < pointCount; i++)
            {
                spawnOrder[i] = i;
            }

            for (int i = pointCount - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);

                int temp = spawnOrder[i];
                spawnOrder[i] = spawnOrder[j];
                spawnOrder[j] = temp;
            }

            for (int i = 0; i < spawnCount; i++)
            {
                int pointIndex = pointCount > 0
                    ? spawnOrder[i % pointCount]
                    : -1;

                spawnEnemy(pointIndex);
            }
        }

        isSpawning = false;
    }

    IEnumerator SpawnMedPacks()
    {
        Debug.Log("MED PACK SPAWNER STARTED!");

        while (true)
        {
            float waitTime = Random.Range(
                minMedPackSpawnTime,
                maxMedPackSpawnTime
            );

            Debug.Log(
                "Next med pack spawn in " +
                waitTime +
                " seconds."
            );

            yield return new WaitForSeconds(waitTime);

            if (isPlaying && currentMedPack == null)
            {
                SpawnMedPack();
            }
        }
    }

    void SpawnMedPack()
    {
        if (medPackPrefab == null)
        {
            Debug.LogError("Med Pack Prefab is not assigned!");
            return;
        }

        if (medPackSpawnPoints == null ||
            medPackSpawnPoints.childCount == 0)
        {
            Debug.LogError("Med Pack Spawn Points are missing!");
            return;
        }

        int randomIndex = Random.Range(
            0,
            medPackSpawnPoints.childCount
        );

        Transform selectedPoint =
            medPackSpawnPoints.GetChild(randomIndex);

        currentMedPack = Instantiate(
            medPackPrefab,
            selectedPoint.position,
            selectedPoint.rotation
        );

        MedPackPickup pickup =
            currentMedPack.GetComponentInChildren<MedPackPickup>(true);

        if (pickup != null)
        {
            pickup.gameManager = this;

            Debug.Log("GameManager successfully assigned!");
        }
        else
        {
            Debug.LogError(
                "MedPackPickup script not found on med pack!"
            );
        }

        Debug.Log(
            "Med pack spawned at: " + selectedPoint.name
        );
    }

    public bool RestoreCore(int amount)
    {
        if (!isPlaying)
            return false;

        if (health >= maxLives)
        {
            Debug.Log("Core health is already full!");
            return false;
        }

        health = Mathf.Min(
            health + amount,
            maxLives
        );

        updateLivesUI();

        Debug.Log(
            "Core repaired! Health: " +
            health + "/" + maxLives
        );

        return true;
    }

    int GetEnemiesRequiredForWave()
    {
        return currentWave == totalWaves
            ? 1
            : enemiesToStop;
    }

    GameObject GetZombiePrefab()
    {
        if (currentWave == totalWaves)
        {
            return bossZombiePrefab;
        }

        int zombieNumber =
            enemiesSpawnedThisWave %
            Mathf.Max(1, GetEnemiesRequiredForWave());

        // WAVE 1: All green zombies.
        if (currentWave == 1)
        {
            return greenZombiePrefab;
        }

        // WAVE 2: One red zombie.
        if (currentWave == 2)
        {
            if (zombieNumber == 1)
            {
                return redZombiePrefab;
            }

            return greenZombiePrefab;
        }

        // WAVE 3: One red and one blue zombie.
        if (currentWave >= 3)
        {
            if (zombieNumber == 1)
            {
                return redZombiePrefab;
            }

            if (zombieNumber == 2)
            {
                return blueZombiePrefab;
            }

            return greenZombiePrefab;
        }

        return greenZombiePrefab;
    }

    void spawnEnemy(int spawnPointIndex)
    {
        if (enemySpawnPoints == null ||
            enemySpawnPoints.childCount == 0)
        {
            Debug.LogError("No enemy spawn points assigned!");
            return;
        }

        if (enemiesWrapper == null)
        {
            Debug.LogError("No enemies wrapper assigned!");
            return;
        }

        GameObject selectedPrefab = GetZombiePrefab();

        if (selectedPrefab == null)
        {
            Debug.LogError(
                "Zombie prefab missing for Wave " +
                currentWave
            );

            return;
        }

        int selectedIndex =
            spawnPointIndex >= 0 &&
            spawnPointIndex < enemySpawnPoints.childCount
            ? spawnPointIndex
            : Random.Range(0, enemySpawnPoints.childCount);

        Transform spawnPoint =
            enemySpawnPoints.GetChild(selectedIndex);

        GameObject newEnemy = Instantiate(
            selectedPrefab,
            spawnPoint.position,
            spawnPoint.rotation,
            enemiesWrapper
        );

        enemiesSpawnedThisWave++;

        float currentSpeed =
            startingEnemySpeed +
            ((currentWave - 1) * speedIncreasePerWave);

        if (currentWave == totalWaves)
        {
            currentSpeed = bossMovementSpeed;
        }

        EnemyFollowCore enemyFollow =
            newEnemy.GetComponent<EnemyFollowCore>();

        if (enemyFollow != null)
        {
            enemyFollow.gameManagerScript = this;
            enemyFollow.moveSpeed = currentSpeed;
        }
        else
        {
            Debug.LogWarning(
                "Spawned enemy is missing EnemyFollowCore!"
            );
        }

        EnemyDeathEffect enemyDeath =
            newEnemy.GetComponent<EnemyDeathEffect>();

        if (enemyDeath != null)
        {
            enemyDeath.gameManagerScript = this;
        }
        else
        {
            Debug.LogWarning(
                "Spawned enemy is missing EnemyDeathEffect!"
            );
        }

        Debug.Log(
            $"Wave {currentWave}: Spawned {selectedPrefab.name} " +
            $"with movement speed {currentSpeed}"
        );
    }

    public void enemyDefeated()
    {
        if (!isPlaying || isTransitioningWave)
            return;

        enemiesStopped++;
        enemiesStoppedThisWave++;

        if (playerCurrency != null)
        {
            playerCurrency.AddCurrency(
                playerCurrency.currencyPerKill
            );
        }

        updateWaveUI();

        Debug.Log(
            $"Wave {currentWave}: " +
            $"{enemiesStoppedThisWave}/{GetEnemiesRequiredForWave()} defeated"
        );
    }

    void updateWaveUI()
    {
        int enemiesRemaining = Mathf.Max(
            0,
            GetEnemiesRequiredForWave() -
            enemiesStoppedThisWave
        );

        if (currentWaveText != null)
        {
            currentWaveText.text =
                currentWave == totalWaves
                    ? $"BOSS WAVE {currentWave}/{totalWaves}"
                    : $"WAVE {currentWave}/{totalWaves}";
        }

        if (enemiesRemainingText != null)
        {
            enemiesRemainingText.text =
                $"{enemiesRemaining} {(enemiesRemaining == 1 ? "Enemy" : "Enemies")} Remaining";
        }
    }

    public void updateLivesUI()
    {
        int clampedHealth = Mathf.Max(0, health);

        lastDisplayedHealth = clampedHealth;

        if (livesText != null)
        {
            livesText.text = $"Health: {clampedHealth}";
        }
    }

    IEnumerator completeWave()
    {
        isTransitioningWave = true;
        isPlaying = false;
        isSpawning = false;

        Debug.Log($"Wave {currentWave} completed!");

        if (currentWave >= totalWaves)
        {
            playerWon();
            yield break;
        }

        if (winText != null)
            winText.text = $"WAVE {currentWave} COMPLETE!";

        if (hud != null)
            hud.SetActive(false);

        if (replayButton != null)
            replayButton.SetActive(false);

        if (winScreen != null)
            winScreen.SetActive(true);

        if (loseScreen != null)
            loseScreen.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Time.timeScale = 0f;

        yield return new WaitForSecondsRealtime(
            wavePauseDuration
        );

        if (winScreen != null)
            winScreen.SetActive(false);

        if (accessShop != null)
        {
            yield return StartCoroutine(
                accessShop.OpenShopForWaveBreak()
            );
        }

        Time.timeScale = 1f;

        clearEnemies();

        currentWave++;
        enemiesStoppedThisWave = 0;
        enemiesSpawnedThisWave = 0;

        updateWaveUI();

        if (hud != null)
            hud.SetActive(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        isTransitioningWave = false;
        isPlaying = true;

        Debug.Log($"Wave {currentWave} started!");
    }

    public void replayButtonClicked()
    {
        Debug.Log("Replay button clicked!");

        startGame();
    }

    public void QuitGame()
    {
        Debug.Log("Quitting game...");

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void playerWon()
    {
        Debug.Log("Player won the game!");

        isPlaying = false;

        StopAllCoroutines();

        isSpawning = false;

        if (accessShop != null)
            accessShop.CloseShop();

        Time.timeScale = 1f;

        if (winText != null)
            winText.text = "YOU WIN!";

        if (hud != null)
            hud.SetActive(false);

        if (winScreen != null)
            winScreen.SetActive(true);

        if (loseScreen != null)
            loseScreen.SetActive(false);

        if (replayButton != null)
            replayButton.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void playerLost()
    {
        Debug.Log("Player lost the game!");

        isPlaying = false;

        StopAllCoroutines();

        isSpawning = false;

        if (accessShop != null)
            accessShop.CloseShop();

        Time.timeScale = 1f;

        if (hud != null)
            hud.SetActive(false);

        if (winScreen != null)
            winScreen.SetActive(false);

        if (loseScreen != null)
            loseScreen.SetActive(true);

        if (loseText != null)
            loseText.text = "YOU LOST!";

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("GameManager unlocked cursor");
    }

    void clearEnemies()
    {
        if (enemiesWrapper == null)
            return;

        for (int i = enemiesWrapper.childCount - 1;
             i >= 0;
             i--)
        {
            Transform enemy =
                enemiesWrapper.GetChild(i);

            enemy.SetParent(null);

            Destroy(enemy.gameObject);
        }
    }

    void clearUIs()
    {
        Debug.Log("Clearing UIs");

        if (hud != null)
            hud.SetActive(true);

        if (winScreen != null)
            winScreen.SetActive(false);

        if (loseScreen != null)
            loseScreen.SetActive(false);

        if (replayButton != null)
            replayButton.SetActive(true);

        if (winText != null)
            winText.text = "YOU WIN!";

        if (loseText != null)
            loseText.text = "YOU LOST!";
    }
}