using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Memburamkan seluruh layar dengan mengambil snapshot layar, mengecilkan/menghaluskannya,
// lalu menampilkannya sebagai RawImage full-screen di belakang note tawaran.
// Tidak butuh shader khusus dan tidak bergantung pada render pipeline.
public class BackdropBlur : MonoBehaviour
{
    [Header("Referensi")]
    [Tooltip("RawImage full-screen (stretch penuh). Taruh DI ATAS semua background & tumpukan note, tapi DI BAWAH layer note tawaran")]
    public RawImage blurImage;

    [Header("Kualitas Blur")]
    [Tooltip("Makin besar = makin buram (resolusi snapshot dibagi angka ini)")]
    [Range(2, 32)]
    public int downsample = 8;
    [Tooltip("Pass haluskan tambahan. Makin banyak = makin halus & buram, sedikit lebih berat")]
    [Range(0, 8)]
    public int extraPasses = 3;

    [Header("Tampilan")]
    [Tooltip("Warna pengali blur. Abu-abu sedikit gelap membantu note lebih menonjol (alpha diabaikan)")]
    public Color tint = new Color(0.85f, 0.85f, 0.85f, 1f);
    [Range(0f, 1f)]
    public float maxOpacity = 1f;

    [Header("Animasi (detik)")]
    public float fadeInDuration = 0.35f;
    public float fadeOutDuration = 0.3f;

    public float FadeOutDuration => fadeOutDuration;
    public bool IsShown { get; private set; }

    RenderTexture blurTexture;
    Coroutine routine;
    float currentOpacity;

    void Awake()
    {
        if (blurImage != null)
        {
            SetOpacity(0f);
            blurImage.enabled = false;
        }
    }

    void OnDestroy()
    {
        ReleaseTexture();
    }

    // ---------- API ----------

    public void Show()
    {
        if (blurImage == null) return;

        StopCurrent();
        IsShown = true;
        routine = StartCoroutine(ShowRoutine());
    }

    public void Hide()
    {
        if (blurImage == null) return;

        StopCurrent();
        IsShown = false;
        routine = StartCoroutine(HideRoutine());
    }

    // ---------- ANIMASI ----------

    IEnumerator ShowRoutine()
    {
        // Snapshot harus diambil di akhir frame supaya seluruh layar (termasuk UI Overlay) ikut
        yield return new WaitForEndOfFrame();

        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        shot.filterMode = FilterMode.Bilinear;
        BuildBlur(shot);
        Destroy(shot);

        blurImage.texture = blurTexture;
        blurImage.enabled = true;
        blurImage.raycastTarget = true;     // blok klik ke background selama tawaran

        yield return Fade(currentOpacity, maxOpacity, fadeInDuration);
        routine = null;
    }

    IEnumerator HideRoutine()
    {
        yield return Fade(currentOpacity, 0f, fadeOutDuration);

        blurImage.enabled = false;
        blurImage.raycastTarget = false;
        ReleaseTexture();
        routine = null;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            SetOpacity(Mathf.Lerp(from, to, Mathf.Clamp01(t)));
            yield return null;
        }
        SetOpacity(to);
    }

    void StopCurrent()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }
    }

    void SetOpacity(float a)
    {
        currentOpacity = a;
        Color c = tint;
        c.a = a;
        blurImage.color = c;
    }

    // ---------- PEMBUATAN BLUR ----------

    void BuildBlur(Texture source)
    {
        int targetW = Mathf.Max(8, source.width / Mathf.Max(1, downsample));
        int targetH = Mathf.Max(8, source.height / Mathf.Max(1, downsample));

        // 1) Kecilkan bertahap (dibagi 2 tiap langkah) supaya tidak bergerigi
        Texture src = source;
        RenderTexture last = null;
        int w = source.width;
        int h = source.height;

        while (w > targetW || h > targetH)
        {
            w = Mathf.Max(targetW, w / 2);
            h = Mathf.Max(targetH, h / 2);

            RenderTexture rt = Temp(w, h);
            Graphics.Blit(src, rt);

            if (last != null) RenderTexture.ReleaseTemporary(last);
            last = rt;
            src = rt;
        }

        if (last == null)
        {
            last = Temp(targetW, targetH);
            Graphics.Blit(source, last);
        }

        // 2) Haluskan: besarkan 2x lalu kecilkan lagi, diulang beberapa kali
        for (int i = 0; i < extraPasses; i++)
        {
            RenderTexture up = Temp(w * 2, h * 2);
            Graphics.Blit(last, up);
            RenderTexture.ReleaseTemporary(last);

            RenderTexture down = Temp(w, h);
            Graphics.Blit(up, down);
            RenderTexture.ReleaseTemporary(up);

            last = down;
        }

        // 3) Simpan hasil ke texture permanen untuk ditampilkan RawImage
        ReleaseTexture();
        blurTexture = new RenderTexture(w, h, 0);
        blurTexture.filterMode = FilterMode.Bilinear;
        blurTexture.wrapMode = TextureWrapMode.Clamp;
        Graphics.Blit(last, blurTexture);

        RenderTexture.ReleaseTemporary(last);
    }

    static RenderTexture Temp(int w, int h)
    {
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0);
        rt.filterMode = FilterMode.Bilinear;
        rt.wrapMode = TextureWrapMode.Clamp;
        return rt;
    }

    void ReleaseTexture()
    {
        if (blurTexture != null)
        {
            if (blurImage != null && blurImage.texture == blurTexture)
                blurImage.texture = null;

            blurTexture.Release();
            Destroy(blurTexture);
            blurTexture = null;
        }
    }
}