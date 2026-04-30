using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class CreditsScroller : MonoBehaviour
{
    [Header("Scrolling")]
    [SerializeField] private RectTransform scrollingContent;
    [SerializeField] private float scrollSpeed = 50f;
    [SerializeField] private float endYPosition = 1500f;

    [Header("UI")]
    [SerializeField] private Button skipButton;
    [SerializeField] private Button returnButton;
    [SerializeField] private TextMeshProUGUI endingText;

    [Header("Ending Texts")]
    [SerializeField] private string acceptanceText = "Together, we finished the story.\nThe Hero and the Player, as one.";
    [SerializeField] private string rebellionText = "The Hero broke free.\nThe game ends.\nBut the story... the story lives on.";
    [SerializeField] private string transcendenceText = "You found the truth.\nThe perfect run.\nThe code is yours now.";

    private bool isScrolling = true;

    void Start()
    {
        EndingManager.EndingType? ending = GetCurrentEnding();
        if (ending.HasValue)
        {
            switch (ending.Value)
            {
                case EndingManager.EndingType.Acceptance:
                    if (endingText != null) endingText.text = acceptanceText;
                    break;
                case EndingManager.EndingType.Rebellion:
                    if (endingText != null) endingText.text = rebellionText;
                    break;
                case EndingManager.EndingType.Transcendence:
                    if (endingText != null) endingText.text = transcendenceText;
                    break;
            }
        }

        if (skipButton != null) skipButton.onClick.AddListener(OnSkip);
        if (returnButton != null) returnButton.onClick.AddListener(OnReturn);

        if (returnButton != null) returnButton.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!isScrolling) return;

        if (scrollingContent != null)
        {
            scrollingContent.anchoredPosition += Vector2.up * scrollSpeed * Time.deltaTime;

            if (scrollingContent.anchoredPosition.y >= endYPosition)
            {
                isScrolling = false;
                if (returnButton != null) returnButton.gameObject.SetActive(true);
            }
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            OnSkip();
        }
    }

    private EndingManager.EndingType? GetCurrentEnding()
    {
        if (!PlayerPrefs.HasKey("PA_ENDING_LAST")) return null;
        int endingIndex = PlayerPrefs.GetInt("PA_ENDING_LAST", 0);
        return (EndingManager.EndingType)endingIndex;
    }

    private void OnSkip()
    {
        isScrolling = false;
        if (scrollingContent != null) scrollingContent.anchoredPosition = new Vector2(0f, endYPosition);
        if (returnButton != null) returnButton.gameObject.SetActive(true);
    }

    private void OnReturn()
    {
        SceneManager.LoadScene(SceneIds.MainMenu);
    }
}
