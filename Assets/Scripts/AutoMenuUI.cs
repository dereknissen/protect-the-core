using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

[DefaultExecutionOrder(-100)]
public class AutoMenuUI : MonoBehaviour
{
    [Header("Menu Font")]
    public TMP_FontAsset menuFont;

    private Color green = new Color(0.12f, 0.55f, 0.23f);
    private Color red = new Color(0.65f, 0.12f, 0.1f);
    private Color blue = new Color(0.15f, 0.35f, 0.75f);

    void Awake()
    {
        MainMenuController mainMenu =
            GetComponent<MainMenuController>();

        PauseMenu pauseMenu =
            GetComponent<PauseMenu>();

        if (mainMenu != null)
        {
            BuildMainMenu(mainMenu);
        }
        else if (pauseMenu != null &&
                 pauseMenu.pausePanel == null)
        {
            BuildPauseMenu(pauseMenu);
        }
    }

    void BuildMainMenu(MainMenuController menu)
    {
        Transform canvas = CreateCanvas("MainMenuCanvas");

        GameObject panel = CreatePanel(
            canvas,
            new Color(0.06f, 0.13f, 0.09f, 1f)
        );

        CreateText(
            panel.transform,
            "PROTECT THE CORE",
            85,
            1400,
            120,
            350
        );

        CreateText(
            panel.transform,
            "Defend your dog. Survive four waves.",
            32,
            1000,
            60,
            245
        );

        CreateButton(
            panel.transform,
            "START GAME",
            green,
            100,
            menu.StartGame
        );

        CreateButton(
            panel.transform,
            "QUIT GAME",
            red,
            0,
            menu.QuitGame
        );

        CreateText(
            panel.transform,
            "HOW TO PLAY",
            36,
            800,
            60,
            -140
        );

        CreateText(
            panel.transform,
            "WASD - Move     |     SPACE - Jump\n" +
            "MOUSE - Aim     |     LEFT CLICK - Shoot\n" +
            "R - Reload     |     X - Burst Attack\n" +
            "ESC - Pause",
            28,
            1000,
            180,
            -265
        );
    }

    void BuildPauseMenu(PauseMenu menu)
    {
        Transform canvas = CreateCanvas("PauseMenuCanvas");

        GameObject panel = CreatePanel(
            canvas,
            new Color(0.04f, 0.08f, 0.06f, 0.92f)
        );

        CreateText(
            panel.transform,
            "PAUSED",
            80,
            1000,
            120,
            290
        );

        CreateButton(
            panel.transform,
            "RESUME",
            green,
            120,
            menu.ResumeGame
        );

        CreateButton(
            panel.transform,
            "RESTART",
            blue,
            20,
            menu.RestartGame
        );

        CreateButton(
            panel.transform,
            "MAIN MENU",
            new Color(0.35f, 0.2f, 0.65f),
            -80,
            menu.ReturnToMainMenu
        );

        CreateButton(
            panel.transform,
            "QUIT GAME",
            red,
            -180,
            menu.QuitGame
        );

        menu.pausePanel = panel;
        panel.SetActive(false);
    }

    Transform CreateCanvas(string canvasName)
    {
        GameObject canvasObject = new GameObject(
            canvasName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        Canvas canvas = canvasObject.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler =
            canvasObject.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920, 1080);

        scaler.matchWidthOrHeight = 0.5f;

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");

            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
        }

        return canvasObject.transform;
    }

    GameObject CreatePanel(Transform parent, Color color)
    {
        GameObject panel = new GameObject(
            "Panel",
            typeof(RectTransform),
            typeof(Image)
        );

        panel.transform.SetParent(parent, false);

        RectTransform rect = panel.GetComponent<RectTransform>();

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        panel.GetComponent<Image>().color = color;

        return panel;
    }

    void CreateText(
        Transform parent,
        string content,
        float fontSize,
        float width,
        float height,
        float yPosition
    )
    {
        GameObject textObject = new GameObject(
            "Text",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        textObject.transform.SetParent(parent, false);

        RectTransform rect =
            textObject.GetComponent<RectTransform>();

        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(0, yPosition);

        TextMeshProUGUI text =
            textObject.GetComponent<TextMeshProUGUI>();

        text.text = content;
        if (menuFont != null)
            text.font = menuFont;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    void CreateButton(
        Transform parent,
        string label,
        Color color,
        float yPosition,
        UnityAction action
    )
    {
        GameObject buttonObject = new GameObject(
            label,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );

        buttonObject.transform.SetParent(parent, false);

        RectTransform rect =
            buttonObject.GetComponent<RectTransform>();

        rect.sizeDelta = new Vector2(450, 80);
        rect.anchoredPosition = new Vector2(0, yPosition);

        Image image = buttonObject.GetComponent<Image>();
        image.color = color;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        CreateText(
            buttonObject.transform,
            label,
            34,
            430,
            70,
            0
        );
    }
}