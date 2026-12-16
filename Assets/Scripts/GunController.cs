using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections;

public class GunController : MonoBehaviour
{
    [Header("Gun Settings")]
    public float damage = 20f;
    public float range = 100f;
    public float fireRate = 0.3f;
    public float bulletSpeed = 40f;

    [Header("Ammo Settings")]
    public int maxAmmo = 8;
    public int currentAmmo = 8;
    public float reloadTime = 2.5f;

    [Header("Burst Attack Settings")]
    public int burstBulletCount = 6;
    public float burstCooldown = 8f;
    public int burstAmmoCost = 4;
    public float burstSpawnDistance = 1f;

    [Header("Shop Upgrade Settings")]
    public bool hasSpecialAbility = false;
    [Tooltip("Leave unchecked to keep X burst available immediately. Check to require unlocking it in the shop.")]
    public bool lockBurstUntilUnlocked = false;

    [Header("Golden Gun Upgrade")]
    public GameObject basicPlayerModel;
    public GameObject goldenPlayerModel;
    public GameObject goldenBulletPrefab;

    [Header("References")]
    public Camera playerCamera;
    public ParticleSystem muzzleFlash;
    public Transform firePoint;
    public GameObject bulletPrefab;
    public TMP_Text ammoText;

    [Tooltip("Assign the Player object, not the Gameplay parent. If empty, searches for a parent tagged Player.")]
    public Transform playerRoot;

    [Header("Audio Settings")]
    public AudioSource gunAudioSource;

    private float nextFireTime;
    private float nextBurstTime;
    private bool isReloading = false;

    private float startingDamage;
    private float startingFireRate;
    private int startingMaxAmmo;
    private bool startingSpecialAbility;
    private GameObject startingBulletPrefab;
    private int projectileLayer;
    private bool initialized;

    [ContextMenu("Apply Recommended Balance")]
    private void ApplyRecommendedBalance()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Apply balance settings outside Play Mode.");
            return;
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(this, "Apply Gun Balance");
#endif

        damage = 20f;
        range = 100f;
        fireRate = 0.3f;
        bulletSpeed = 40f;
        maxAmmo = 8;
        currentAmmo = 8;
        reloadTime = 2.5f;
        burstCooldown = 8f;
        burstAmmoCost = 4;

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
#endif
    }

    void Awake()
    {
        InitializeGun();
    }

    private void InitializeGun()
    {
        if (initialized)
            return;

        initialized = true;
        startingDamage = damage;
        startingFireRate = fireRate;
        startingMaxAmmo = maxAmmo;
        startingSpecialAbility = hasSpecialAbility;
        startingBulletPrefab = bulletPrefab;

        if (playerRoot == null)
        {
            Transform ancestor = transform;

            while (ancestor != null)
            {
                if (ancestor.CompareTag("Player"))
                {
                    playerRoot = ancestor;
                    break;
                }

                ancestor = ancestor.parent;
            }

            if (playerRoot == null)
            {
                playerRoot = transform;

                Debug.LogWarning(
                    "Assign Player Root on GunController if the Player is not tagged Player."
                );
            }
        }

        projectileLayer = LayerMask.NameToLayer("Projectile");

        if (projectileLayer >= 0)
            Physics.IgnoreLayerCollision(
                projectileLayer,
                projectileLayer,
                true
            );
        else
            Debug.LogWarning(
                "Create a Projectile layer to prevent bullets from interfering with one another."
            );
    }

    void Start()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        ResetGun();
    }

    public void ResetGun()
    {
        InitializeGun();
        StopAllCoroutines();

        damage = startingDamage;
        maxAmmo = startingMaxAmmo;
        currentAmmo = maxAmmo;

        hasSpecialAbility = startingSpecialAbility;

        fireRate = hasSpecialAbility
            ? Mathf.Max(0.05f, startingFireRate * 0.5f)
            : startingFireRate;

        isReloading = false;
        nextFireTime = 0f;
        nextBurstTime = 0f;

        ApplyGunAppearance();
        UpdateAmmoUI();
    }

    void Update()
    {
        // Block gun input during pause, shop,
        // wave breaks, and end screens.
        if (PauseMenu.IsPaused ||
            AccessShop.IsShopOpen ||
            Time.timeScale <= 0f ||
            Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.rKey.wasPressedThisFrame)
                StartReload();

            if (Keyboard.current.xKey.wasPressedThisFrame)
                TryBurst();
        }

        if (Mouse.current == null || isReloading)
            return;

        bool fireInput = hasSpecialAbility
            ? Mouse.current.leftButton.isPressed
            : Mouse.current.leftButton.wasPressedThisFrame;

        if (fireInput && Time.time >= nextFireTime)
        {
            if (currentAmmo > 0)
            {
                if (Shoot())
                {
                    currentAmmo--;
                    UpdateAmmoUI();
                    nextFireTime = Time.time + fireRate;
                }
            }
            else
            {
                Debug.Log("Out of energy! Press R to reload.");
            }
        }
    }

    // --- Shop Upgrade Methods ---

    public void UpgradeDamage(float amount)
    {
        damage += amount;
        Debug.Log($"Gun damage upgraded to: {damage}");
    }

    public void UpgradeAmmoCapacity(int amount)
    {
        maxAmmo += amount;

        if (!isReloading)
        {
            currentAmmo = maxAmmo;
            UpdateAmmoUI();
        }

        Debug.Log($"Gun max ammo upgraded to: {maxAmmo}");
    }

    public void UnlockSpecialAbility()
    {
        if (hasSpecialAbility)
            return;

        hasSpecialAbility = true;

        fireRate = Mathf.Max(
            0.05f,
            startingFireRate * 0.5f
        );

        ApplyGunAppearance();

        Debug.Log("Golden Gun Unlocked!");
    }

    private bool IsSafeModel(GameObject model)
    {
        // Never disable the gun controller itself
        // or one of its parents.

        return model != null &&
               model.transform != transform &&
               !transform.IsChildOf(model.transform) &&
               model.transform != playerRoot;
    }

    private void ApplyGunAppearance()
    {
        bool validBasic = IsSafeModel(basicPlayerModel);
        bool validGolden = IsSafeModel(goldenPlayerModel);

        if (validBasic && validGolden &&
            basicPlayerModel != goldenPlayerModel &&
            !basicPlayerModel.transform.IsChildOf(
                goldenPlayerModel.transform
            ) &&
            !goldenPlayerModel.transform.IsChildOf(
                basicPlayerModel.transform
            ))
        {
            basicPlayerModel.SetActive(!hasSpecialAbility);
            goldenPlayerModel.SetActive(hasSpecialAbility);
        }
        else if (validBasic)
        {
            basicPlayerModel.SetActive(true);
        }

        bulletPrefab =
            hasSpecialAbility && goldenBulletPrefab != null
                ? goldenBulletPrefab
                : startingBulletPrefab;
    }

    // --- Existing Gun Behavior ---

    void PlayGunSound()
    {
        if (gunAudioSource != null &&
            gunAudioSource.clip != null)
        {
            gunAudioSource.PlayOneShot(
                gunAudioSource.clip
            );
        }
    }

    void TryBurst()
    {
        if (isReloading)
            return;

        if (lockBurstUntilUnlocked && !hasSpecialAbility)
        {
            Debug.Log(
                "Burst attack is locked! Unlock the Special Ability in the shop."
            );
            return;
        }

        if (Time.time < nextBurstTime)
        {
            Debug.Log("Burst attack is on cooldown!");
            return;
        }

        if (currentAmmo < burstAmmoCost)
        {
            Debug.Log("Not enough ammo for burst!");
            return;
        }

        if (bulletPrefab == null || firePoint == null)
        {
            Debug.LogWarning(
                "Assign Bullet Prefab and FirePoint!"
            );
            return;
        }

        if (!FireBurst())
            return;

        currentAmmo -= burstAmmoCost;

        UpdateAmmoUI();

        nextBurstTime = Time.time + burstCooldown;
    }

    bool FireBurst()
    {
        Vector3 center = firePoint.position;

        Vector3[] directions =
        {
            Vector3.forward,
            Vector3.back,
            Vector3.left,
            Vector3.right,
            Vector3.up,
            Vector3.down
        };

        bool fired = false;

        foreach (Vector3 direction in directions)
        {
            if (SpawnBullet(center, direction))
                fired = true;
        }

        if (!fired)
            return false;

        if (muzzleFlash != null)
            muzzleFlash.Play();

        PlayGunSound();

        Debug.Log("6-direction burst fired!");

        return true;
    }

    void StartReload()
    {
        if (isReloading || currentAmmo == maxAmmo)
            return;

        StartCoroutine(Reload());
    }

    IEnumerator Reload()
    {
        isReloading = true;

        if (ammoText != null)
        {
            ammoText.text = "RELOADING...";
            ammoText.color = new Color(1f, 0.75f, 0.1f);
        }

        yield return new WaitForSeconds(reloadTime);

        currentAmmo = maxAmmo;
        isReloading = false;

        UpdateAmmoUI();
    }

    void UpdateAmmoUI()
    {
        if (ammoText == null)
            return;

        ammoText.text =
            currentAmmo + " / " + maxAmmo + " (R) to reload";

        if (currentAmmo <= 3)
            ammoText.color = Color.red;
        else
            ammoText.color = new Color(0.2f, 0.85f, 1f);
    }

    private bool IsPlayerCollider(Collider col)
    {
        return col != null &&
            playerRoot != null &&
            (
                col.transform == playerRoot ||
                col.transform.IsChildOf(playerRoot)
            );
    }

    bool Shoot()
    {
        if (playerCamera == null || bulletPrefab == null)
        {
            Debug.LogWarning(
                "Assign Player Camera and Bullet Prefab!"
            );

            return false;
        }

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        Vector3 targetPoint =
            ray.origin + ray.direction * range;

        int aimMask = ~LayerMask.GetMask("Projectile");

        RaycastHit[] hits =
            Physics.RaycastAll(ray, range, aimMask);

        float nearestDistance = range;

        foreach (RaycastHit hit in hits)
        {
            if (IsPlayerCollider(hit.collider))
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                targetPoint = hit.point;
            }
        }

        Vector3 spawnPosition =
            firePoint != null
                ? firePoint.position
                : transform.position;

        Vector3 direction =
            (targetPoint - spawnPosition).normalized;

        if (direction.sqrMagnitude < 0.000001f)
            direction = ray.direction;

        if (!SpawnBullet(spawnPosition, direction))
            return false;

        if (muzzleFlash != null)
            muzzleFlash.Play();

        PlayGunSound();

        return true;
    }

    bool SpawnBullet(
        Vector3 spawnPosition,
        Vector3 direction
    )
    {
        GameObject bullet = Instantiate(
            bulletPrefab,
            spawnPosition,
            Quaternion.LookRotation(direction)
        );

        BulletProjectile projectile =
            bullet.GetComponent<BulletProjectile>();

        if (projectile == null)
        {
            Debug.LogWarning(
                "Your Bullet prefab needs a BulletProjectile script!"
            );

            Destroy(bullet);
            return false;
        }

        // Force every child onto the Projectile layer.
        if (projectileLayer >= 0)
        {
            foreach (Transform child in
                bullet.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = projectileLayer;
            }
        }

        Collider[] bulletColliders =
            bullet.GetComponentsInChildren<Collider>();

        Collider[] playerColliders =
            playerRoot.GetComponentsInChildren<Collider>();

        foreach (Collider bulletCollider in bulletColliders)
        {
            foreach (Collider playerCollider in playerColliders)
            {
                Physics.IgnoreCollision(
                    bulletCollider,
                    playerCollider
                );
            }
        }

        projectile.damage = damage;
        projectile.speed = bulletSpeed;
        projectile.Launch(direction);

        return true;
    }
}