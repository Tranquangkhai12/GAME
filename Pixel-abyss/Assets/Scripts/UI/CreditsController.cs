using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class CreditsController : MonoBehaviour
{
    [Header("Settings")]
    public float scrollSpeed = 50f;
    public string mainMenuScene = "MainMenu";

    [Header("UI References")]
    public RectTransform creditsTextRect;
    public float endYPosition = 1500f; // Position where credits end

    private bool isScrolling = true;

    void Start()
    {
        if (creditsTextRect == null)
        {
            var textObj = GameObject.Find("CreditsText");
            if (textObj != null) creditsTextRect = textObj.GetComponent<RectTransform>();
        }

        if (creditsTextRect != null)
        {
            // 1. Get screen height from CanvasScaler or default to 1080
            float screenHeight = 1080f;
            CanvasScaler scaler = GetComponentInParent<CanvasScaler>();
            if (scaler != null) screenHeight = scaler.referenceResolution.y;

            // 2. Adjust text height to content
            TextMeshProUGUI tmp = creditsTextRect.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.ForceMeshUpdate();
                float preferredHeight = tmp.preferredHeight;
                creditsTextRect.sizeDelta = new Vector2(creditsTextRect.sizeDelta.x, preferredHeight);
            }

            // 3. Set start position: top of text at bottom of screen - padding
            float halfTextHeight = creditsTextRect.rect.height / 2f;
            float startY = -(screenHeight / 2f) - halfTextHeight - 100f;
            creditsTextRect.anchoredPosition = new Vector2(creditsTextRect.anchoredPosition.x, startY);

            // 4. Calculate end position: top of text at top of screen + padding
            endYPosition = (screenHeight / 2f) + halfTextHeight + 100f;
        }
    }

    void Update()
    {
        // 1. Scroll Text
        if (isScrolling && creditsTextRect != null)
        {
            creditsTextRect.anchoredPosition += Vector2.up * scrollSpeed * Time.deltaTime;

            if (creditsTextRect.anchoredPosition.y > endYPosition)
            {
                ReturnToMenu();
            }
        }

        // 2. Skip Input
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            ReturnToMenu();
        }
    }

    void ReturnToMenu()
    {
        isScrolling = false;
        SceneManager.LoadScene(mainMenuScene);
    }
}
