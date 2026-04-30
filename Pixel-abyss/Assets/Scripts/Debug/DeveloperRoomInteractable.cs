using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum InteractableType
{
    Computer,
    Note,
    Door,
    Secret
}

public class DeveloperRoomInteractable : MonoBehaviour
{
    [SerializeField] private InteractableType type;
    [SerializeField] private string interactPrompt = "Press E to interact";
    [SerializeField] private string dialogueText;
    [SerializeField] private float dialogueDuration = 3.5f;
    [SerializeField] private bool useGlitch = false;
    [SerializeField] private string achievementId = "";

    private bool isPlayerNear = false;
    private bool hasInteracted = false;

    void Update()
    {
        if (isPlayerNear && Input.GetKeyDown(KeyCode.E) && !hasInteracted)
        {
            Interact();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = true;
            ShowPrompt();
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = false;
            HidePrompt();
        }
    }

    private void Interact()
    {
        hasInteracted = true;

        switch (type)
        {
            case InteractableType.Computer:
                ShowComputerTerminal();
                break;
            case InteractableType.Note:
                ReadNote();
                break;
            case InteractableType.Door:
                ExitRoom();
                break;
            case InteractableType.Secret:
                UnlockSecret();
                break;
        }
    }

    private void ShowComputerTerminal()
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine(
                "Computer Terminal: Total Deaths: " + DialogueManager.Instance.DeathCount +
                " | Awareness: " + StoryManager.GetAwarenessLevel() + "/100",
                dialogueDuration,
                useGlitch
            );
        }
    }

    private void ReadNote()
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine(dialogueText, dialogueDuration, useGlitch);
        }
    }

    private void ExitRoom()
    {
        SceneManager.LoadScene(SceneIds.MainMenu);
    }

    private void UnlockSecret()
    {
        if (!string.IsNullOrEmpty(achievementId))
        {
            AchievementSystem.Unlock(achievementId);
        }

        if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine(
                "Secret found. The code remembers everything.",
                dialogueDuration,
                true
            );
        }
    }

    private void ShowPrompt()
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine(interactPrompt, 1.0f, false);
        }
    }

    private void HidePrompt()
    {
    }
}

public class DeveloperRoomSceneBootstrap : MonoBehaviour
{
    private TextMeshProUGUI infoText;
    private Button secretButton;
    private bool secretUnlocked;

    // Tạm thời tắt UI tự động xuất hiện này bằng cách comment attribute
    // [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (SceneManager.GetActiveScene().name != SceneIds.DeveloperRoom) return;
        if (FindAnyObjectByType<DeveloperRoomSceneBootstrap>() != null) return;

        EnsureEventSystemExists();

        GameObject go = new GameObject("DeveloperRoomSceneBootstrap");
        go.AddComponent<DeveloperRoomSceneBootstrap>().BuildRuntimeUI();
    }

    private void BuildRuntimeUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 1f;

        gameObject.AddComponent<GraphicRaycaster>();

        GameObject background = CreateImage("Background", transform, new Color(0.03f, 0.03f, 0.06f, 0.96f));
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        GameObject panel = CreateImage("Panel", transform, new Color(0.10f, 0.11f, 0.16f, 0.94f));
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(920f, 540f);

        CreateText(
            "Title",
            panel.transform,
            "DEVELOPER ROOM",
            34,
            new Vector2(0f, 190f),
            new Vector2(760f, 60f),
            TextAlignmentOptions.Center,
            Color.white);

        infoText = CreateText(
            "Info",
            panel.transform,
            BuildSummaryText(false),
            22,
            new Vector2(0f, 35f),
            new Vector2(760f, 250f),
            TextAlignmentOptions.Center,
            new Color(0.88f, 0.90f, 0.96f, 1f));
        infoText.textWrappingMode = TextWrappingModes.Normal;

        secretButton = CreateButton(panel.transform, "Inspect Hidden Layer", new Vector2(0f, -120f), RevealSecret);
        CreateButton(panel.transform, "Return To Main Menu", new Vector2(0f, -205f), ReturnToMainMenu);
    }

    private string BuildSummaryText(bool revealedSecret)
    {
        int awareness = StoryManager.GetAwarenessLevel();
        int deaths = DialogueManager.Instance != null ? DialogueManager.Instance.DeathCount : 0;
        string baseText =
            "You reached the hidden room behind the ending.\n\n" +
            $"Awareness: {awareness}/100\n" +
            $"Deaths recorded: {deaths}\n\n" +
            "The project is still held together by runtime systems and recovery tools. This room now has a functional fallback instead of an empty scene.";

        if (!revealedSecret) return baseText;

        return baseText +
            "\n\nHidden layer unlocked:\n" +
            "The build remembers that you pushed past the surface and checked what was actually wired up.";
    }

    private void RevealSecret()
    {
        if (secretUnlocked) return;

        secretUnlocked = true;
        AchievementSystem.Unlock("developer_secret");

        if (infoText != null)
        {
            infoText.text = BuildSummaryText(true);
        }

        if (secretButton != null)
        {
            secretButton.interactable = false;
        }
    }

    private void ReturnToMainMenu()
    {
        SceneManager.LoadScene(SceneIds.MainMenu);
    }

    private static void EnsureEventSystemExists()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    private static GameObject CreateImage(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        return go;
    }

    private static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string text,
        float fontSize,
        Vector2 anchoredPosition,
        Vector2 size,
        TextAlignmentOptions alignment,
        Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.color = color;
        return label;
    }

    private static Button CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = CreateImage(label.Replace(" ", "") + "Button", parent, new Color(0.18f, 0.22f, 0.32f, 1f));
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = position;
        buttonRect.sizeDelta = new Vector2(320f, 56f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        button.onClick.AddListener(onClick);

        CreateText(
            "Label",
            buttonObject.transform,
            label,
            22,
            Vector2.zero,
            new Vector2(280f, 40f),
            TextAlignmentOptions.Center,
            Color.white);

        return button;
    }
}
