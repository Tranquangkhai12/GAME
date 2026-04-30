using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button quitButton;
    
    void Start()
    {
        if (playButton != null) 
            playButton.onClick.AddListener(OnPlayClicked);
            
        if (settingsButton != null) 
            settingsButton.onClick.AddListener(OnSettingsClicked);
            
        if (creditsButton != null) 
            creditsButton.onClick.AddListener(OnCreditsClicked);
            
        if (quitButton != null) 
            quitButton.onClick.AddListener(OnQuitClicked);
    }
    
    public void OnPlayClicked()
    {
        SceneManager.LoadScene(SceneIds.Level01);
    }
    
    public void OnSettingsClicked()
    {
        SceneManager.LoadScene(SceneIds.Settings);
    }
    
    public void OnCreditsClicked()
    {
        SceneManager.LoadScene(SceneIds.Credits);
    }
    
    public void OnQuitClicked()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
}
