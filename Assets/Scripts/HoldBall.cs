using UnityEngine;
using UnityEngine.UI;

public class HoldBall : MonoBehaviour
{
    [Header("Task Manager")]
    public DayTaskManager dayTaskManager;
    [Tooltip("Harus sama dengan taskID di Daily Plans. Bola hanya muncul jika tugas ini sudah diterima")]
    public string taskID = "ball_airtime";

    [Header("Drag Settings")]
    private Rigidbody2D rb;
    private Camera mainCamera;
    private bool isDragging = false;
    private float originalGravity;
    private Vector2 offset;

    [Header("Airtime Settings")]
    public float targetAirtime = 30f;
    public float currentAirtime = 0f;

    private bool isGrounded = false;
    private bool hasWon = false;
    private bool isVisible = false;

    [Header("UI")]
    public Text airtimeText;
    public GameObject winPanel;

    [Header("Scale Animation")]
    public float dragScale = 1.3f;
    public float scaleSpeed = 8f;

    private Vector3 originalScale;
    private Vector3 targetScale;

    // Posisi awal bola (dipakai tiap kali bola muncul)
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Renderer[] renderers;

    // Bola berupa UI Image: Image bukan Renderer, jadi di-hide/show lewat komponen Graphic
    private Graphic[] graphics;
    private bool[] graphicWasEnabled;

    // Canvas Screen Space - Overlay: koordinat dunia = piksel layar
    private bool isOverlayCanvas;

    // Child bola (misal object text) ikut disembunyikan / ditampilkan
    private GameObject[] childObjects;
    private bool[] childWasActive;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;
        renderers = GetComponentsInChildren<Renderer>(true);

        // Simpan status awal tiap Graphic (Image / Text) supaya bisa dikembalikan saat bola muncul
        graphics = GetComponentsInChildren<Graphic>(true);
        graphicWasEnabled = new bool[graphics.Length];
        for (int i = 0; i < graphics.Length; i++)
            graphicWasEnabled[i] = graphics[i].enabled;

        Canvas canvas = GetComponentInParent<Canvas>();
        isOverlayCanvas = canvas != null &&
                          canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay;

        // Simpan status aktif awal tiap child supaya bisa dikembalikan saat bola muncul
        int childCount = transform.childCount;
        childObjects = new GameObject[childCount];
        childWasActive = new bool[childCount];
        for (int i = 0; i < childCount; i++)
        {
            childObjects[i] = transform.GetChild(i).gameObject;
            childWasActive[i] = childObjects[i].activeSelf;
        }

        originalGravity = rb.gravityScale;

        // Simpan ukuran & posisi awal bola
        originalScale = transform.localScale;
        targetScale = originalScale;
        startPosition = transform.position;
        startRotation = transform.rotation;

        // Bola disembunyikan sampai tugasnya diterima
        HideBall();
    }

    // Posisi pointer dalam koordinat dunia (Overlay: piksel layar)
    Vector2 GetPointerPosition()
    {
        if (isOverlayCanvas)
            return Input.mousePosition;

        return mainCamera.ScreenToWorldPoint(Input.mousePosition);
    }

    void Update()
    {
        // Pause: bola tidak bisa digerakkan
        if (PauseMenu.IsPaused)
        {
            if (Input.GetMouseButtonUp(0)) ReleaseBall();
            return;
        }

        // Hari berganti: bola hilang selama pemain memilih terima/tolak.
        // Bola muncul lagi lewat ResetForNewDay setelah pemain memilih.
        if (isVisible && dayTaskManager != null &&
            (dayTaskManager.IsAwaitingDecision || dayTaskManager.IsChangingDay))
        {
            HideBall();

            if (winPanel != null)
                winPanel.SetActive(false);

            return;
        }

        if (!isVisible || hasWon) return;

        // Smooth scale animation
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.deltaTime * scaleSpeed
        );

        // Start dragging
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePosition = GetPointerPosition();

            Collider2D hit = Physics2D.OverlapPoint(mousePosition);

            if (hit != null && hit.gameObject == gameObject)
            {
                isDragging = true;

                offset = (Vector2)transform.position - mousePosition;

                rb.gravityScale = 0;
                rb.velocity = Vector2.zero;

                // Bola membesar saat di-drag
                targetScale = originalScale * dragScale;
            }
        }

        // Release ball
        if (Input.GetMouseButtonUp(0))
        {
            ReleaseBall();
        }

        // Count airtime while dragging and airborne
        if (isDragging && !isGrounded)
        {
            currentAirtime += Time.deltaTime;
        }

        // Update UI
        if (airtimeText != null)
        {
            airtimeText.text =
                currentAirtime.ToString("F1") + "s";
        }

        // Win condition
        if (currentAirtime >= targetAirtime)
        {
            WinGame();
        }
    }

    void FixedUpdate()
    {
        if (isVisible && isDragging && !hasWon)
        {
            Vector2 mousePosition = GetPointerPosition();

            rb.MovePosition(mousePosition + offset);
        }
    }

    void ReleaseBall()
    {
        if (!isDragging) return;

        isDragging = false;

        rb.gravityScale = originalGravity;

        // Kembalikan ukuran bola
        targetScale = originalScale;
    }

    // ---------- MUNCUL / HILANG ----------

    void ShowBall()
    {
        isVisible = true;

        transform.position = startPosition;
        transform.rotation = startRotation;

        rb.simulated = true;
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.gravityScale = originalGravity;

        foreach (Renderer r in renderers)
            r.enabled = true;

        // Tampilkan Image / Text sesuai status awalnya
        for (int i = 0; i < graphics.Length; i++)
            graphics[i].enabled = graphicWasEnabled[i];

        // Tampilkan child sesuai status awalnya
        for (int i = 0; i < childObjects.Length; i++)
            childObjects[i].SetActive(childWasActive[i]);

        // Muncul dengan efek membesar dari nol
        transform.localScale = Vector3.zero;
        targetScale = originalScale;
    }

    void HideBall()
    {
        isVisible = false;
        isDragging = false;

        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.simulated = false;

        foreach (Renderer r in renderers)
            r.enabled = false;

        // Sembunyikan Image bola (dan Graphic lain di dalamnya)
        foreach (Graphic g in graphics)
            g.enabled = false;

        // Sembunyikan semua child (text, UI, dll)
        for (int i = 0; i < childObjects.Length; i++)
            childObjects[i].SetActive(false);
    }

    // Detect Ground collision
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = true;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = true;
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = false;
        }
    }

    // Reset bola next day
    void OnEnable()
    {
        if (dayTaskManager != null)
            dayTaskManager.OnDayStarted += ResetForNewDay;
    }

    void OnDisable()
    {
        if (dayTaskManager != null)
            dayTaskManager.OnDayStarted -= ResetForNewDay;
    }

    void ResetForNewDay(int day)
    {
        currentAirtime = 0;
        hasWon = false;
        isDragging = false;
        isGrounded = false;

        if (winPanel != null)
            winPanel.SetActive(false);

        // Bola hanya muncul kalau tugasnya sudah diterima
        if (dayTaskManager != null && dayTaskManager.IsTaskActive(taskID))
            ShowBall();
        else
            HideBall();
    }

    void WinGame()
    {
        if (hasWon) return;

        hasWon = true;
        isDragging = false;

        // Tidak bisa di-drag lagi (Update berhenti saat hasWon),
        // gravitasi dinyalakan supaya bola jatuh ke bawah.
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.gravityScale = originalGravity;

        // Kembalikan ukuran bola
        transform.localScale = originalScale;
        targetScale = originalScale;

        if (winPanel != null)
            winPanel.SetActive(true);

        if (dayTaskManager != null)
            dayTaskManager.CompleteTask(taskID);

        Debug.Log("BALL TASK COMPLETED!");
    }
}