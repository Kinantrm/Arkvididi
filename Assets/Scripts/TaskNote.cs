using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class TaskNote : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("References")]
    [FormerlySerializedAs("titleText")]
    public TMP_Text descriptionText;      // menampilkan deskripsi tugas
    public Image paperImage;
    public GameObject doneStamp;          // opsional: stempel/centang

    [Header("Decision (hanya tampil saat note jadi tawaran)")]
    [Tooltip("Object induk yang berisi tombol Terima & Tolak (taruh di bawah kertas)")]
    public GameObject decisionPanel;
    public Button acceptButton;
    public Button rejectButton;
    [Tooltip("Kalau tombol Tolak disembunyikan, geser tombol Terima ke tengah (X = 0 relatif ke induknya)")]
    public bool centerAcceptWhenAlone = true;

    [Header("Colors")]
    public Color normalColor = Color.white;
    public Color doneColor = new Color(0.75f, 0.9f, 0.75f);

    [Header("Slide Animation")]
    public float moveDuration = 0.8f;
    public AnimationCurve moveCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Complete Animation")]
    public float punchScale = 1.15f;
    public float punchDuration = 0.25f;

    [Header("Drag")]
    public bool draggable = true;
    public float dragScale = 1.08f;       // sedikit membesar saat diangkat

    [HideInInspector] public Vector2 jitter;
    [HideInInspector] public float restRotation;
    [HideInInspector] public float restScale = 1f;      // ukuran saat diam (diatur lewat MoveTo)
    [HideInInspector] public RectTransform container;   // diisi oleh DayTaskManager

    public string TaskID { get; private set; }
    public bool IsCompleted { get; private set; }
    public bool WasDragged { get; private set; }
    public bool IsOffer { get; private set; }

    RectTransform rect;
    Coroutine moveRoutine;
    Coroutine punchRoutine;
    Vector2 dragOffset;
    bool isDragging;
    Action<bool> onDecision;
    float acceptRestX;

    void Awake()
    {
        rect = GetComponent<RectTransform>();

        // Simpan posisi X tombol Terima (dipakai saat tombol Tolak disembunyikan)
        if (acceptButton != null)
            acceptRestX = acceptButton.GetComponent<RectTransform>().anchoredPosition.x;

        SetDecisionVisible(false);
    }

    public void Setup(string id, string description)
    {
        TaskID = id;
        if (descriptionText != null) descriptionText.text = description;
        ApplyVisual(false);
    }

    // ---------- TAWARAN (TERIMA / TOLAK) ----------

    // Ubah note ini jadi tawaran: tombol muncul, drag dimatikan.
    // callback dipanggil dengan true = terima, false = tolak.
    // allowReject = false -> hanya tombol Terima yang tampil (tawaran wajib)
    public void ShowOffer(Action<bool> callback, bool allowReject = true)
    {
        IsOffer = true;
        onDecision = callback;

        if (acceptButton != null)
        {
            acceptButton.onClick.RemoveAllListeners();
            acceptButton.onClick.AddListener(() => Decide(true));
        }

        if (rejectButton != null)
        {
            rejectButton.onClick.RemoveAllListeners();
            rejectButton.onClick.AddListener(() => Decide(false));
        }

        SetDecisionVisible(true);

        if (!allowReject && rejectButton != null)
            rejectButton.gameObject.SetActive(false);

        // Tombol Terima sendirian: taruh di tengah. Kalau ada Tolak: kembali ke posisi semula
        if (acceptButton != null)
        {
            RectTransform ar = acceptButton.GetComponent<RectTransform>();
            Vector2 p = ar.anchoredPosition;
            p.x = (!allowReject && centerAcceptWhenAlone) ? 0f : acceptRestX;
            ar.anchoredPosition = p;
        }
    }

    void Decide(bool accepted)
    {
        if (!IsOffer) return;   // cegah klik ganda

        Action<bool> cb = onDecision;
        HideOffer();
        cb?.Invoke(accepted);
    }

    // Sembunyikan tombol: note kembali jadi note biasa (hanya deskripsi)
    public void HideOffer()
    {
        IsOffer = false;
        onDecision = null;
        SetDecisionVisible(false);
    }

    void SetDecisionVisible(bool visible)
    {
        if (decisionPanel != null) decisionPanel.SetActive(visible);
        if (acceptButton != null) acceptButton.gameObject.SetActive(visible);
        if (rejectButton != null) rejectButton.gameObject.SetActive(visible);
    }

    // ---------- STATUS ----------

    public void SetCompleted(bool done)
    {
        if (done == IsCompleted) return;

        IsCompleted = done;
        ApplyVisual(done);

        if (done)
        {
            if (punchRoutine != null) StopCoroutine(punchRoutine);
            punchRoutine = StartCoroutine(Punch());
        }
    }

    void ApplyVisual(bool done)
    {
        if (paperImage != null) paperImage.color = done ? doneColor : normalColor;
        if (doneStamp != null) doneStamp.SetActive(done);

        if (descriptionText != null)
        {
            descriptionText.fontStyle = done
                ? FontStyles.Strikethrough
                : FontStyles.Normal;
        }
    }

    public void SetStart(Vector2 pos, float rotZ)
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.localRotation = Quaternion.Euler(0, 0, rotZ);
    }

    // targetScale: ukuran akhir note (1 = ukuran asli prefab, 0.25 = 25%)
    public void MoveTo(Vector2 targetPos, float targetRotZ, float delay, float targetScale = 1f)
    {
        StopMove();
        restScale = targetScale;
        moveRoutine = StartCoroutine(MoveRoutine(targetPos, targetRotZ, delay, targetScale));
    }

    void StopMove()
    {
        if (moveRoutine != null)
        {
            StopCoroutine(moveRoutine);
            moveRoutine = null;
        }
    }

    IEnumerator MoveRoutine(Vector2 targetPos, float targetRotZ, float delay, float targetScale)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        Vector2 startPos = rect.anchoredPosition;
        float startRot = rect.localEulerAngles.z;
        if (startRot > 180f) startRot -= 360f;

        Vector3 startScale = rect.localScale;
        Vector3 endScale = Vector3.one * targetScale;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, moveDuration);
            float k = moveCurve.Evaluate(Mathf.Clamp01(t));

            rect.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, k);
            rect.localRotation = Quaternion.Euler(
                0, 0, Mathf.LerpUnclamped(startRot, targetRotZ, k));
            rect.localScale = Vector3.LerpUnclamped(startScale, endScale, k);

            yield return null;
        }

        rect.anchoredPosition = targetPos;
        rect.localRotation = Quaternion.Euler(0, 0, targetRotZ);
        rect.localScale = endScale;
        moveRoutine = null;
    }

    IEnumerator Punch()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, punchDuration);
            float s = Mathf.Lerp(punchScale, 1f, Mathf.Clamp01(t));
            rect.localScale = Vector3.one * (s * restScale);
            yield return null;
        }
        rect.localScale = Vector3.one * restScale;
        punchRoutine = null;
    }

    // ---------- DRAG ----------

    bool PointerToLocal(PointerEventData e, out Vector2 local)
    {
        RectTransform space = container != null
            ? container
            : rect.parent as RectTransform;

        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            space, e.position, e.pressEventCamera, out local);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!draggable || IsOffer) return;   // tawaran tidak boleh digeser
        if (!PointerToLocal(eventData, out Vector2 local)) return;

        isDragging = true;
        WasDragged = true;

        StopMove();
        if (punchRoutine != null)
        {
            StopCoroutine(punchRoutine);
            punchRoutine = null;
        }

        transform.SetAsLastSibling();               // tampil paling depan
        dragOffset = rect.anchoredPosition - local;
        rect.localScale = Vector3.one * (dragScale * restScale);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        if (!PointerToLocal(eventData, out Vector2 local)) return;

        rect.anchoredPosition = local + dragOffset;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        isDragging = false;
        rect.localScale = Vector3.one * restScale;
    }
}