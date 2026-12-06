using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndingRules : MonoBehaviour
{
    // true begitu ending dipicu; dipakai script lain untuk berhenti
    public static bool Triggered { get; private set; }

    [Header("Referensi")]
    [SerializeField] private DayTaskManager dayTaskManager;
    [Tooltip("Image hitam full-screen untuk fade keluar")]
    [SerializeField] private Image fadeImage;

    [Header("Aturan Ending 2 (rentang hari, termasuk batasnya)")]
    [Tooltip("Menolak tugas ATAU HP habis di rentang hari ini = Ending 2")]
    [SerializeField] private int ending2StartDay = 3;
    [SerializeField] private int ending2EndDay = 4;

    [Header("Scene")]
    [SerializeField] private string endingSceneName = "Ending";
    [SerializeField] private float fadeDuration = 1f;

    private void Awake()
    {
        Triggered = false;
    }

    private void OnEnable()
    {
        if (dayTaskManager == null) return;
        dayTaskManager.OnOfferDecided += HandleOffer;
        dayTaskManager.OnAllDaysCompleted += HandleAllDays;
    }

    private void OnDisable()
    {
        if (dayTaskManager == null) return;
        dayTaskManager.OnOfferDecided -= HandleOffer;
        dayTaskManager.OnAllDaysCompleted -= HandleAllDays;
    }

    private bool IsEnding2Day(int day)
    {
        return day >= ending2StartDay && day <= ending2EndDay;
    }

    // Menolak tugas tambahan
    //  - hari 3-4  -> Ending 2
    //  - hari lain -> Ending 1 (hari 2; hari 1 dan hari 5+ tidak bisa menolak)
    private void HandleOffer(int day, bool accepted)
    {
        if (accepted) return;

        Trigger(IsEnding2Day(day)
            ? EndingType.Ending2_Dibully
            : EndingType.Ending1_TolakBiasa, true);
    }

    // Ending 4: semua hari selesai
    private void HandleAllDays()
    {
        Trigger(EndingType.Ending4_BudakKorporat, true);
    }

    // HP habis (dihubungkan dari PlayerHealth -> On Dead ())
    //  - hari 3-4  -> Ending 2
    //  - hari lain -> Ending 3
    public void OnPlayerDead()
    {
        int day = dayTaskManager != null ? dayTaskManager.currentDay : 0;

        Trigger(IsEnding2Day(day)
            ? EndingType.Ending2_Dibully
            : EndingType.Ending3_Dipecat, false);
    }

    private void Trigger(EndingType type, bool fade)
    {
        if (Triggered) return;
        Triggered = true;

        EndingData.Current = type;
        StartCoroutine(Run(fade));
    }

    private IEnumerator Run(bool fade)
    {
        if (fade && fadeImage != null)
        {
            fadeImage.enabled = true;
            fadeImage.raycastTarget = true;

            float start = fadeImage.color.a;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeDuration);
                Color c = fadeImage.color;
                c.a = Mathf.Lerp(start, 1f, t);
                fadeImage.color = c;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSecondsRealtime(0.5f);
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(endingSceneName);
    }
}