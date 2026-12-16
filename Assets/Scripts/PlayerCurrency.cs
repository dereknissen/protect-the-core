
using UnityEngine;
using TMPro;

public class PlayerCurrency : MonoBehaviour
{
    public static PlayerCurrency Instance { get; private set; }

    [Header("Currency Settings")]
    [Min(0)] public int startingCurrency = 0;
    [Min(0)] public int currencyPerKill = 15;

    [Header("Current State (Read Only in Play Mode)")]
    [SerializeField] private int currentCurrency;

    public int CurrentCurrency => currentCurrency;

    [Header("UI References (TextMeshPro)")]
    public TMP_Text hudCurrencyText;
    public TMP_Text shopCurrencyText;

    [ContextMenu("Apply Recommended Balance")]
    private void ApplyRecommendedBalance()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning(
                "Apply balance settings outside Play Mode."
            );

            return;
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(
            this,
            "Apply Currency Balance"
        );
#endif

        startingCurrency = 0;
        currencyPerKill = 15;
        currentCurrency = startingCurrency;

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);

        UnityEditor.PrefabUtility
            .RecordPrefabInstancePropertyModifications(this);
#endif
    }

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

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void AddCurrency(int amount)
    {
        if (amount <= 0)
            return;

        currentCurrency += amount;

        UpdateCurrencyUI();

        Debug.Log(
            $"Earned ${amount}. New balance: ${currentCurrency}"
        );
    }

    public bool CanAfford(int cost)
    {
        return cost >= 0 && currentCurrency >= cost;
    }

    public bool SpendCurrency(int cost)
    {
        if (!CanAfford(cost))
        {
            Debug.Log(
                $"Cannot spend ${cost}; balance is ${currentCurrency}."
            );

            return false;
        }

        currentCurrency -= cost;

        UpdateCurrencyUI();

        Debug.Log(
            $"Spent ${cost}. Remaining balance: ${currentCurrency}"
        );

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
