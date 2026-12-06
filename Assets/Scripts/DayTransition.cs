using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Data satu transisi. Atur di Inspector lewat daftar "Transitions" pada DayTransition.
[System.Serializable]
public class TransitionEntry
{
    [Tooltip("Label bebas untuk memudahkan kamu di Inspector (tidak dipakai game)")]
    public string label;

    [Tooltip("Gambar transisi ini. Kosong = pakai sprite bawaan Image")]
    public Sprite image;

    [TextArea(2, 6)]
    [Tooltip("Teks transisi ini. Boleh pakai {day} untuk nomor hari. Kosong = tanpa teks")]
    public string text;

    [Tooltip("Lama layar tertutup penuh untuk transisi ini (detik). 0 = pakai Hold Duration default")]
    public float holdDurationOverride = 0f;
}

// Transisi antar hari: gambar + teks fade in menutup layar, tahan sebentar, lalu fade out kembali ke scene.
public class DayTransition : MonoBehaviour
{
    [Header("Komponen Visual")]
    [Tooltip("Image yang menutup seluruh layar (stretch penuh, taruh di Canvas paling atas / paling depan)")]
    public Image fadeImage;
    [Tooltip("Teks yang tampil di atas gambar (taruh sebagai child dari Image)")]
    public TMP_Text transitionText;
    [Tooltip("Opsional: CanvasGroup di object induk Image + Teks supaya keduanya fade bersama. Kosong = Image dan Teks di-fade satu per satu")]
    public CanvasGroup canvasGroup;

    [Header("Daftar Transisi")]
    [Tooltip("Element 0 = transisi awal game (menuju hari 1), Element 1 = menuju hari 2, dst. " +
             "Hari yang tidak ada di daftar memakai sprite dan teks bawaan.")]
    public TransitionEntry[] transitions;

    [Header("Animasi Default (detik)")]
    public float fadeInDuration = 0.6f;
    [Tooltip("Lama gambar menutup layar penuh sebelum fade out (bisa diubah per transisi)")]
    public float holdDuration = 1.5f;
    public float fadeOutDuration = 0.6f;
    public AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Awal Game")]
    [Tooltip("Centang kalau saat game mulai layar sudah tertutup gambar, lalu langsung fade out (tanpa fade in)")]
    public bool startCovered = false;

    public bool IsPlaying { get; private set; }

    // Dipakai GameAudio: volume ambient mengecil saat layar menutup, naik saat layar membuka
    public event Action OnCoverStart;
    public event Action OnRevealStart;

    Sprite defaultSprite;
    string defaultText;

    void Awake()
    {
        if (fadeImage == null) return;

        // Simpan tampilan bawaan, dipakai untuk hari yang tidak punya entry
        defaultSprite = fadeImage.sprite;
        defaultText = transitionText != null ? transitionText.text : "";

        // Gunakan enabled pada komponen (bukan SetActive) supaya script ini tidak ikut mati
        // kalau script ini berada di object yang sama dengan Image.
        SetAlpha(startCovered ? 1f : 0f);
        SetVisible(startCovered);

        if (startCovered) ApplyEntry(1);
    }

    // Jalankan dengan: yield return transition.Play(day, OnCovered);
    // onCovered dipanggil saat layar tertutup penuh (saat tepat untuk mengganti kondisi scene).
    public IEnumerator Play(int day, Action onCovered = null, bool skipFadeIn = false)
    {
        if (fadeImage == null)
        {
            onCovered?.Invoke();
            yield break;
        }

        IsPlaying = true;
        OnCoverStart?.Invoke();

        float hold = ApplyEntry(day);

        SetVisible(true);
        fadeImage.raycastTarget = true;     // blok klik selama transisi

        if (skipFadeIn)
        {
            SetAlpha(1f);
        }
        else
        {
            SetAlpha(0f);
            yield return Fade(0f, 1f, fadeInDuration);
        }

        onCovered?.Invoke();

        if (hold > 0f)
            yield return new WaitForSeconds(hold);

        OnRevealStart?.Invoke();
        yield return Fade(1f, 0f, fadeOutDuration);

        SetVisible(false);
        IsPlaying = false;
    }

    // Pasang gambar & teks untuk hari ini. Mengembalikan lama tahan (hold) yang dipakai.
    float ApplyEntry(int day)
    {
        int index = day - 1;
        TransitionEntry entry = (transitions != null && index >= 0 && index < transitions.Length)
            ? transitions[index]
            : null;

        fadeImage.sprite = (entry != null && entry.image != null) ? entry.image : defaultSprite;

        if (transitionText != null)
        {
            string raw = entry != null ? entry.text : defaultText;
            transitionText.text = (raw ?? "").Replace("{day}", day.ToString());
        }

        return (entry != null && entry.holdDurationOverride > 0f)
            ? entry.holdDurationOverride
            : holdDuration;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            SetAlpha(Mathf.Lerp(from, to, fadeCurve.Evaluate(Mathf.Clamp01(t))));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetVisible(bool visible)
    {
        if (fadeImage != null) fadeImage.enabled = visible;
        if (transitionText != null) transitionText.enabled = visible;

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = visible;
            canvasGroup.interactable = false;
        }
    }

    void SetAlpha(float a)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = a;
            return;
        }

        if (fadeImage != null)
        {
            Color c = fadeImage.color;
            c.a = a;
            fadeImage.color = c;
        }

        if (transitionText != null)
            transitionText.alpha = a;
    }
}