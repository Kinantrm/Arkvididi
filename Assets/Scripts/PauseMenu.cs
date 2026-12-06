using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class PauseMenu : MonoBehaviour
{
    // Dibaca script lain (QTE, bola) supaya berhenti saat pause
    public static bool IsPaused { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Opsional: slider volume di dalam panel pause")]
    [SerializeField] private Slider volumeSlider;

    [Header("Input")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

    [Header("Opsional")]
    [Tooltip("Video background ikut berhenti saat pause")]
    [SerializeField] private VideoPlayer backgroundVideo;

    [Header("Nama Scene")]
    [SerializeField] private string gameSceneName = "Main";
    [SerializeField] private string menuSceneName = "Title";

    private const string VolumeKey = "MasterVolume";

    private void Awake()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    private void Start()
    {
        if (volumeSlider != null)
        {
            float saved = PlayerPrefs.GetFloat(VolumeKey, 1f);
            AudioListener.volume = saved;

            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.value = saved;
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(pauseKey))
            TogglePause();
    }

    private void OnDestroy()
    {
        // Jaga-jaga supaya scene berikutnya tidak macet
        IsPaused = false;
        Time.timeScale = 1f;
    }

    private bool CanPause()
    {
        if (EndingRules.Triggered) return false;
        if (PlayerHealth.Instance != null && PlayerHealth.Instance.IsDead) return false;
        return true;
    }

    // ---------- Dihubungkan ke tombol ----------

    public void TogglePause()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (IsPaused || !CanPause()) return;

        IsPaused = true;
        Time.timeScale = 0f;

        if (pausePanel != null) pausePanel.SetActive(true);
        if (backgroundVideo != null) backgroundVideo.Pause();
    }

    public void Resume()
    {
        if (!IsPaused) return;

        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (backgroundVideo != null) backgroundVideo.Play();
    }

    public void Restart()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void BackToMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
    }
}
