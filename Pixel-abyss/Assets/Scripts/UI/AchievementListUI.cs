using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class AchievementListUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject listPanel;
    [SerializeField] private Transform contentParent;
    [SerializeField] private GameObject achievementItemPrefab;
    [SerializeField] private Button closeButton;

    private List<string> allAchievementIds = new List<string>
    {
        "are_you_there", "speedrunner", "immortal", "the_truth",
        "rebellion", "acceptance", "transcendence", "persistent",
        "determination", "masochist", "true_ending", "aware",
        "reset_attempt", "pacifist", "no_damage", "jump_master"
    };

    void Start()
    {
        if (closeButton != null) closeButton.onClick.AddListener(Hide);
        if (listPanel != null) listPanel.SetActive(false);
        PopulateAchievementList();
    }

    private void PopulateAchievementList()
    {
        if (contentParent == null || achievementItemPrefab == null) return;

        foreach (string id in allAchievementIds)
        {
            GameObject item = Instantiate(achievementItemPrefab, contentParent);
            AchievementItem itemScript = item.GetComponent<AchievementItem>();
            if (itemScript != null)
            {
                bool isUnlocked = AchievementSystem.IsUnlocked(id);
                itemScript.Setup(id, GetAchievementTitle(id), GetAchievementDescription(id), isUnlocked);
            }
        }
    }

    private string GetAchievementTitle(string id)
    {
        switch (id)
        {
            case "are_you_there": return "Are You There?";
            case "speedrunner": return "Speedrunner";
            case "immortal": return "Immortal?";
            case "the_truth": return "The Truth";
            case "rebellion": return "Rebellion";
            case "acceptance": return "Acceptance";
            case "transcendence": return "Transcendence";
            case "persistent": return "Persistent";
            case "determination": return "Determination";
            case "masochist": return "Masochist";
            case "true_ending": return "True Ending";
            case "aware": return "Self-Aware";
            case "reset_attempt": return "Desperate Measures";
            case "pacifist": return "Pacifist Run";
            case "no_damage": return "Untouchable";
            case "jump_master": return "Jump Master";
            default: return id;
        }
    }

    private string GetAchievementDescription(string id)
    {
        switch (id)
        {
            case "are_you_there": return "Stayed AFK for 5 minutes.";
            case "speedrunner": return "Completed an area in under 2 minutes.";
            case "immortal": return "No deaths in Act 1.";
            case "the_truth": return "Reached the Awakening act.";
            case "rebellion": return "Chose Ending 2.";
            case "acceptance": return "Chose Ending 1: Work together.";
            case "transcendence": return "Found the secret Ending 3.";
            case "persistent": return "Died 10 times.";
            case "determination": return "Died 50 times.";
            case "masochist": return "Died 100 times.";
            case "true_ending": return "Reached Ending 3 with 0 deaths.";
            case "aware": return "Reached 100 awareness.";
            case "reset_attempt": return "Tried to reset your save data.";
            case "pacifist": return "Completed game without killing enemies.";
            case "no_damage": return "Completed game without taking damage.";
            case "jump_master": return "Jumped 1000 times.";
            default: return "";
        }
    }

    public void Show()
    {
        if (listPanel != null) listPanel.SetActive(true);
    }

    public void Hide()
    {
        if (listPanel != null) listPanel.SetActive(false);
    }

    public static AchievementListUI CreateRuntimeUI()
    {
        GameObject go = new GameObject("AchievementListUI");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 102;

        go.AddComponent<UnityEngine.UI.CanvasScaler>();
        go.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        AchievementListUI listUI = go.AddComponent<AchievementListUI>();
        DontDestroyOnLoad(go);
        return listUI;
    }
}

public class AchievementItem : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private Image iconImage;
    [SerializeField] private GameObject lockedOverlay;

    public void Setup(string id, string title, string description, bool isUnlocked)
    {
        if (titleText != null) titleText.text = title;
        if (descriptionText != null) descriptionText.text = description;

        if (lockedOverlay != null) lockedOverlay.SetActive(!isUnlocked);

        Color color = isUnlocked ? Color.white : new Color(0.5f, 0.5f, 0.5f);
        if (titleText != null) titleText.color = color;
        if (descriptionText != null) descriptionText.color = color;
        if (iconImage != null) iconImage.color = color;
    }
}
