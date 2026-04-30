using UnityEngine;

public class MusicSetter : MonoBehaviour
{
    public AudioClip mapMusic; // Ô này để kéo nhạc riêng của Map đó vào

    void Start()
    {
        // Khi Map load xong, nó sẽ bảo AudioManager đổi nhạc
        if (AudioManager.Instance != null && mapMusic != null)
        {
            AudioManager.Instance.PlayMusic(mapMusic);
        }
    }
}