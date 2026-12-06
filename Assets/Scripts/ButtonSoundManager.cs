using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Satu object untuk semua tombol: otomatis membunyikan suara saat tombol di-klik
// (dan saat di-hover, kalau Hover Sound diisi). Tidak perlu memasang apa pun di tiap tombol.
// Tombol yang muncul saat game berjalan (misalnya Terima / Tolak) juga ikut terdeteksi.
public class ButtonSoundManager : MonoBehaviour
{
    public static ButtonSoundManager Instance { get; private set; }

    [Header("Suara")]
    [SerializeField] private AudioClip clickSound;
    [Tooltip("Opsional. Kosongkan kalau tidak mau suara saat kursor menyentuh tombol")]
    [SerializeField] private AudioClip hoverSound;

    [Header("Pengaturan")]
    [Range(0f, 1f)] [SerializeField] private float clickVolume = 0.7f;
    [Range(0f, 1f)] [SerializeField] private float hoverVolume = 0.4f;
    [Tooltip("Variasi nada acak. 1 dan 1 = tanpa variasi")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.97f, 1.03f);
    [Tooltip("Tetap hidup saat pindah scene, supaya suara klik tidak terpotong saat tombol memuat scene baru")]
    [SerializeField] private bool persistAcrossScenes = true;

    private AudioSource source;
    private PointerEventData pointer;
    private EventSystem pointerOwner;
    private readonly List<RaycastResult> results = new List<RaycastResult>();
    private Button lastHovered;

    private void Awake()
    {
        // Kalau sudah ada satu di scene sebelumnya, yang baru dihapus
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (persistAcrossScenes)
        {
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
    }

    private void Update()
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;

        Button hovered = GetButtonUnderPointer(es);

        if (hovered != lastHovered)
        {
            if (hovered != null)
                Play(hoverSound, hoverVolume);
            lastHovered = hovered;
        }

        if (hovered != null && Input.GetMouseButtonDown(0))
            Play(clickSound, clickVolume);
    }

    // Hanya tombol yang paling depan di bawah kursor (tidak tertutup panel lain)
    private Button GetButtonUnderPointer(EventSystem es)
    {
        if (pointer == null || pointerOwner != es)
        {
            pointer = new PointerEventData(es);
            pointerOwner = es;
        }

        pointer.position = Input.mousePosition;
        results.Clear();
        es.RaycastAll(pointer, results);

        if (results.Count == 0) return null;

        Button b = results[0].gameObject.GetComponentInParent<Button>();
        if (b != null && b.isActiveAndEnabled && b.IsInteractable())
            return b;

        return null;
    }

    private void Play(AudioClip clip, float volume)
    {
        if (clip == null || source == null) return;

        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.PlayOneShot(clip, volume);
    }
}
