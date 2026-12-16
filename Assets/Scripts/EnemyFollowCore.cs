
using UnityEngine;

public class EnemyFollowCore : MonoBehaviour
{
    [Header("Target")]
    public Transform core;

    [Header("Movement")]
    [Min(0f)] public float moveSpeed = 1.5f;
    [Min(0f)] public float stoppingDistance = 1.5f;

    [Header("Core Damage")]
    [Min(1)] public int coreDamage = 1;

    [Header("Rotation")]
    public bool faceCore = true;

    public GameManagerScript gameManagerScript;

    private bool hasReachedCore;

    void Start()
    {
        if (gameManagerScript == null)
        {
            gameManagerScript =
                FindFirstObjectByType<GameManagerScript>();
        }
    }

    void Update()
    {
        if (hasReachedCore ||
            gameManagerScript == null ||
            !gameManagerScript.isPlaying)
        {
            return;
        }

        if (core == null)
        {
            GameObject coreObject =
                GameObject.Find("Core");

            if (coreObject == null)
                return;

            core = coreObject.transform;
        }

        Vector3 direction =
            core.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude <=
            stoppingDistance * stoppingDistance)
        {
            ReachCore();
            return;
        }

        Vector3 targetPosition = new Vector3(
            core.position.x,
            transform.position.y,
            core.position.z
        );

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        if (faceCore && direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                10f * Time.deltaTime
            );
        }
    }

    private void ReachCore()
    {
        if (hasReachedCore || !gameManagerScript.isPlaying)
            return;

        hasReachedCore = true;

        // Prevent a zombie that reached the core from
        // being counted as a kill in the same frame.
        foreach (TargetHealth target in
                 GetComponentsInChildren<TargetHealth>(true))
        {
            target.PreventDamage();
        }

        foreach (Collider col in
                 GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }

        gameManagerScript.health = Mathf.Max(
            0,
            gameManagerScript.health -
            Mathf.Max(1, coreDamage)
        );

        gameManagerScript.updateLivesUI();

        Debug.Log(
            $"Core hit! Health: {gameManagerScript.health}"
        );

        Destroy(gameObject);
    }
}
