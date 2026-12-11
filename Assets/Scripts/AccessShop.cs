using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AccessShop : MonoBehaviour
{
    public static bool IsShopOpen { get; private set; } = false;

    [Header("Core References")]
    public PlayerCurrency playerCurrency;
    public GunController gunController;

    [Header("Shop Panel & Timer")]
    public GameObject shopPanel;
    public TMP_Text feedbackText;
    public TMP_Text timerText;
    [Range(10f, 15f)]
    public float shopDuration = 15f;

    [Header("Damage Upgrade")]
    public Button damageUpgradeButton;
    public TMP_Text damageUpgradeText;
    public int damageUpgradeCost = 50;
    public int damageCostIncrease = 25;
    public float damageBonusPerLevel = 15f;
    public int maxDamageLevel = 5;
    private int currentDamageLevel = 0;

    [Header("Ammo Capacity Upgrade")]
    public Button ammoUpgradeButton;
    public TMP_Text ammoUpgradeText;
    public int ammoUpgradeCost = 50;
    public int ammoCostIncrease = 25;
    public int ammoBonusPerLevel = 5;
    public int maxAmmoLevel = 5;
    private int currentAmmoLevel = 0;

    [Header("Special Ability Upgrade (Rapid Fire)")]
    public Button specialAbilityButton;
    public TMP_Text specialAbilityText;
    public int specialAbilityCost = 100;
    private bool specialAbilityUnlocked = false;

    [Header("Golden Gun Upgrade")]
    public GameObject basicPlayerModel;
    public GameObject goldenPlayerModel;
    public GameObject goldenBulletPrefab;

    private int initialDamageCost;
    private int initialAmmoCost;

    private void Awake()
    {
        initialDamageCost = damageUpgradeCost;
        initialAmmoCost = ammoUpgradeCost;
    }

    private void Start()
    {
        if (playerCurrency == null)
            playerCurrency = FindFirstObjectByType<PlayerCurrency>();

        if (gunController == null)
            gunController = FindFirstObjectByType<GunController>();

        IsShopOpen = false;
        if (shopPanel != null)
            shopPanel.SetActive(false);

        if (damageUpgradeButton != null)
            damageUpgradeButton.onClick.AddListener(BuyDamageUpgrade);

        if (ammoUpgradeButton != null)
            ammoUpgradeButton.onClick.AddListener(BuyAmmoUpgrade);

        if (specialAbilityButton != null)
            specialAbilityButton.onClick.AddListener(BuySpecialAbility);

        RefreshShopUI();
    }

    /// <summary>
    /// Called by GameManagerScript between waves.
    /// Keeps the shop open for shopDuration seconds, or until the player clicks Close.
    /// </summary>
    public IEnumerator OpenShopForWaveBreak()
    {
        OpenShop();

        float timeRemaining = shopDuration;

        while (timeRemaining > 0f && IsShopOpen)
        {
            if (timerText != null)
            {
                int secondsLeft = Mathf.CeilToInt(timeRemaining);
                timerText.text = $"NEXT WAVE IN: {secondsLeft}S";
            }

            timeRemaining -= Time.unscaledDeltaTime;
            yield return null;
        }

        if (IsShopOpen)
        {
            CloseShop();
        }
    }

    public void OpenShop()
    {
        IsShopOpen = true;

        if (shopPanel != null)
            shopPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (feedbackText != null)
            feedbackText.text = "SELECT AN UPGRADE";

        if (playerCurrency != null)
            playerCurrency.UpdateCurrencyUI();

        RefreshShopUI();
    }

    public void CloseShop()
    {
        if (!IsShopOpen)
            return;

        IsShopOpen = false;

        if (shopPanel != null)
            shopPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void ResetShop()
    {
        CloseShop();

        currentDamageLevel = 0;
        currentAmmoLevel = 0;
        specialAbilityUnlocked = false;
        damageUpgradeCost = initialDamageCost;
        ammoUpgradeCost = initialAmmoCost;

        RefreshShopUI();
    }

    public void BuyDamageUpgrade()
    {
        if (currentDamageLevel >= maxDamageLevel)
        {
            SetFeedback("DAMAGE IS MAXED OUT!");
            return;
        }

        if (playerCurrency == null || gunController == null) return;

        if (playerCurrency.SpendCurrency(damageUpgradeCost))
        {
            currentDamageLevel++;
            gunController.UpgradeDamage(damageBonusPerLevel);
            damageUpgradeCost += damageCostIncrease;

            SetFeedback($"DAMAGE UPGRADED! (LV. {currentDamageLevel})");
            RefreshShopUI();
        }
        else
        {
            SetFeedback($"NOT ENOUGH MONEY! NEED ${damageUpgradeCost}");
        }
    }

    public void BuyAmmoUpgrade()
    {
        if (currentAmmoLevel >= maxAmmoLevel)
        {
            SetFeedback("AMMO CAPACITY IS MAXED OUT!");
            return;
        }

        if (playerCurrency == null || gunController == null) return;

        if (playerCurrency.SpendCurrency(ammoUpgradeCost))
        {
            currentAmmoLevel++;
            gunController.UpgradeAmmoCapacity(ammoBonusPerLevel);
            ammoUpgradeCost += ammoCostIncrease;

            SetFeedback($"MAX AMMO +{ammoBonusPerLevel}! (LV. {currentAmmoLevel})");
            RefreshShopUI();
        }
        else
        {
            SetFeedback($"NOT ENOUGH MONEY! NEED ${ammoUpgradeCost}");
        }
    }

    public void BuySpecialAbility()
    {
        if (specialAbilityUnlocked)
        {
            SetFeedback("GOLDEN GUN IS ALREADY UNLOCKED!");
            return;
        }

        if (playerCurrency == null || gunController == null) return;

        if (playerCurrency.SpendCurrency(specialAbilityCost))
        {
            specialAbilityUnlocked = true;
            gunController.UnlockSpecialAbility();

            SetFeedback("GOLDEN GUN UNLOCKED: RAPID FIRE!");
            RefreshShopUI();
        }
        else
        {
            SetFeedback($"NOT ENOUGH MONEY! NEED ${specialAbilityCost}");
        }
    }

    public void RefreshShopUI()
    {
        if (damageUpgradeText != null)
        {
            damageUpgradeText.text = currentDamageLevel >= maxDamageLevel
                ? "DAMAGE\n<color=#7CFF6B>MAXED OUT</color>"
                : $"DAMAGE +{damageBonusPerLevel}\n<size=75%>LV. {currentDamageLevel}/{maxDamageLevel}</size>\n<color=#FFEA00>${damageUpgradeCost}</color>";
        }

        if (ammoUpgradeText != null)
        {
            ammoUpgradeText.text = currentAmmoLevel >= maxAmmoLevel
                ? "MAX AMMO\n<color=#5CD1FF>MAXED OUT</color>"
                : $"MAX AMMO +{ammoBonusPerLevel}\n<size=75%>LV. {currentAmmoLevel}/{maxAmmoLevel}</size>\n<color=#FFEA00>${ammoUpgradeCost}</color>";
        }

        if (specialAbilityText != null)
        {
            specialAbilityText.text = specialAbilityUnlocked
                ? "GOLDEN GUN\n<color=#FFD700>UNLOCKED</color>"
                : $"GOLDEN GUN\n<size=75%>RAPID FIRE</size>\n<color=#FFEA00>${specialAbilityCost}</color>";
        }

        if (damageUpgradeButton != null)
            damageUpgradeButton.interactable = currentDamageLevel < maxDamageLevel;

        if (ammoUpgradeButton != null)
            ammoUpgradeButton.interactable = currentAmmoLevel < maxAmmoLevel;

        if (specialAbilityButton != null)
            specialAbilityButton.interactable = !specialAbilityUnlocked;
    }

    private void SetFeedback(string message)
    {
        if (feedbackText != null)
            feedbackText.text = message;
    }
}