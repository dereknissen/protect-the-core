using UnityEngine;
using TMPro;

public class PlayerCurrency : MonoBehaviour
{
    public static PlayerCurrency Instance { get; private set; }

    [Header("Currency Settings")]
    public int startingCurrency = 0;
    public int currencyPerKill = 50;

    [Header("Current State (Read Only in Play Mode)")]
    [SerializeField] private int currentCurrency;
    public int CurrentCurrency => currentCurrency;

    [Header("UI References (TextMeshPro)")]
    public TMP_Text hudCurrencyText;
    public TMP_Text shopCurrencyText;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        currentCurrency = startingCurrency;
    }

    private void Start()
    {
        UpdateCurrencyUI();
    }

    public void AddCurrency(int amount)
    {
        if (amount <= 0) return;

        currentCurrency += amount;
        UpdateCurrencyUI();
        Debug.Log($"Earned ${amount}. New balance: ${currentCurrency}");
    }

    public bool CanAfford(int cost)
    {
        return currentCurrency >= cost;
    }

    public bool SpendCurrency(int cost)
    {
        if (!CanAfford(cost))
        {
            Debug.Log($"Insufficient funds. Need ${cost}, have ${currentCurrency}.");
            return false;
        }

        currentCurrency -= cost;
        UpdateCurrencyUI();
        Debug.Log($"Spent ${cost}. Remaining balance: ${currentCurrency}");
        return true;
    }

    public void ResetCurrency()
    {
        currentCurrency = startingCurrency;
        UpdateCurrencyUI();
    }

    public void UpdateCurrencyUI()
    {
        string formatted = $"${currentCurrency}";

        if (hudCurrencyText != null)
        {
            hudCurrencyText.text = formatted;
        }

        if (shopCurrencyText != null)
        {
            shopCurrencyText.text = $"Balance: {formatted}";
        }
    }
}