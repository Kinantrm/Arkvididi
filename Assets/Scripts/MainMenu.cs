using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Nama Scene")]
    [SerializeField] private string gameSceneName = "Game";

    [Header("UI")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private GameObject creditPanel;

    private const string VolumeKey = "MasterVolume";

    private void Start()
    {
        
        float savedVolume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        AudioListener.volume = savedVolume;

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.value = savedVolume;
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (creditPanel != null)
            creditPanel.SetActive(false);
    }

  
    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    
    public void ShowCredit()
    {
        if (creditPanel != null)
            creditPanel.SetActive(true);
        else
            SceneManager.LoadScene("Credit");
    }

    public void CloseCredit()
    {
        if (creditPanel != null)
            creditPanel.SetActive(false);
    }

    
    public void ExitGame()
    {
        Debug.Log("Exit Game");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }


    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
    }
}