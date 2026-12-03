using UnityEngine;

public class HoldBall : MonoBehaviour
{
private Rigidbody2D rb;
private Camera mainCamera;

private bool isDragging = false;

private float originalGravity;
private Vector2 offset;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;

        originalGravity = rb.gravityScale;
    }

    void Update()
    {
        //Klik kiri diklik
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePosition = mainCamera.ScreenToWorldPoint(Input.mousePosition);

            Collider2D hit = Physics2D.OverlapPoint(mousePosition);

            if (hit != null && hit.gameObject == gameObject)
            {
                isDragging = true;

                offset = (Vector2)transform.position - mousePosition;

                rb.gravityScale = 0;
                rb.velocity = Vector2.zero;
            }
        }

        //Klik kiri dilepas
        if (Input.GetMouseButtonUp(0))
        {
            ReleaseBall();
        }
    }

    void FixedUpdate()
    {
        if (isDragging)
        {
            Vector2 mousePosition = mainCamera.ScreenToWorldPoint(Input.mousePosition);

            rb.MovePosition(mousePosition + offset);
        }
    }

    void ReleaseBall()
    {
        if (!isDragging) return;

        isDragging = false;

        rb.gravityScale = originalGravity;
    }
}
