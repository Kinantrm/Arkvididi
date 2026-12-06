using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndingScreen : MonoBehaviour
{
    [Tooltip("Urutan harus sama dengan enum: 0 = Ending1, 1 = Ending2, 2 = Ending3, 3 = Ending4")]
    [SerializeField] private GameObject[] endingPanels;
    [SerializeField] private string gameSceneName = "Main";
    [SerializeField] private string menuSceneName = "Title";

    [Header("Fade")]
    [Tooltip("Image hitam full-screen, taruh paling bawah di Canvas (paling depan)")]
    [SerializeField] private Image fadeImage;
    [Tooltip("Layar dibiarkan hitam sebentar sebelum ending muncul")]
    [SerializeField] private float holdBlackDuration = 0.3f;
    [SerializeField] private float fadeInDuration = 1.2f;    // hitam -> ending tampil
    [SerializeField] private float fadeOutDuration = 0.8f;   // ending -> hitam saat Retry / Menu

    [Header("Teks Diketik")]
    [Tooltip("Jeda setelah fade in selesai sebelum teks mulai diketik")]
    [SerializeField] private float delayBeforeTyping = 0.4f;
    [Tooltip("Klik atau tekan Space / Enter untuk melewati animasi ketik")]
    [SerializeField] private bool allowSkip = true;

    private bool leaving;
    private GameObject activePanel;

    private void Awake()
    {
        Time.timeScale = 1f;

        // Mulai dari hitam penuh supaya tidak ada kedipan di frame pertama
        if (fadeImage != null)
        {
            fadeImage.enabled = true;
            fadeImage.raycastTarget = true;
            SetAlpha(1f);
        }
    }

    private void Start()
    {
        for (int i = 0; i < endingPanels.Length; i++)
        {
            if (endingPanels[i] != null)
                endingPanels[i].SetActive(false);
        }

        int index = (int)EndingData.Current;

        if (index >= 0 && index < endingPanels.Length && endingPanels[index] != null)
        {
            activePanel = endingPanels[index];
            activePanel.SetActive(true);
        }
        else
        {
            Debug.LogError("Panel untuk ending index " + index + " belum diisi.");
        }

        StartCoroutine(SequenceRoutine());
    }

    private IEnumerator SequenceRoutine()
    {
        // 1) Fade in dari hitam
        if (fadeImage != null)
        {
            if (holdBlackDuration > 0f)
                yield return new WaitForSecondsRealtime(holdBlackDuration);

            yield return Fade(1f, 0f, fadeInDuration);

            fadeImage.raycastTarget = false;
            fadeImage.enabled = false;
        }

        // 2) Ketik teks satu per satu (urutan sesuai Hierarchy, atas ke bawah)
        if (activePanel == null) yield break;

        TypewriterText[] texts = activePanel.GetComponentsInChildren<TypewriterText>(false);
        if (texts.Length == 0) yield break;

        if (delayBeforeTyping > 0f)
            yield return new WaitForSecondsRealtime(delayBeforeTyping);

        bool skipAll = false;

        foreach (TypewriterText t in texts)
        {
            if (skipAll)
            {
                t.Complete();
                continue;
            }

            t.Play();

            while (!t.IsDone)
            {
                if (allowSkip && SkipPressed())
                {
                    skipAll = true;
                    t.Complete();
                    break;
                }
                yield return null;
            }
        }
    }

    private static bool SkipPressed()
    {
        return Input.GetMouseButtonDown(0)
            || Input.GetKeyDown(KeyCode.Space)
            || Input.GetKeyDown(KeyCode.Return);
    }

    public void Retry()      => Leave(gameSceneName);
    public void BackToMenu() => Leave(menuSceneName);

    private void Leave(string sceneName)
    {
        if (leaving) return;
        leaving = true;
        StartCoroutine(LeaveRoutine(sceneName));
    }

    private IEnumerator LeaveRoutine(string sceneName)
    {
        if (fadeImage != null)
        {
            fadeImage.enabled = true;
            fadeImage.raycastTarget = true;
            yield return Fade(fadeImage.color.a, 1f, fadeOutDuration);
        }

        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duration);
            SetAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(t)));
            yield return null;
        }
        SetAlpha(to);
    }

    private void SetAlpha(float a)
    {
        if (fadeImage == null) return;
        Color c = fadeImage.color;
        c.a = a;
        fadeImage.color = c;
    }
}