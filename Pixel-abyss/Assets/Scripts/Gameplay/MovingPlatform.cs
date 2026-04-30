using UnityEngine;

/// <summary>
/// Bệ di chuyển qua lại. Gắn vào bất kỳ GameObject có Collider2D.
/// Người chơi đứng trên sẽ di chuyển theo bệ.
/// Hỗ trợ: Ngang, Dọc, hoặc tuỳ chỉnh 2 điểm A-B.
/// </summary>
public class MovingPlatform : MonoBehaviour
{
    public enum MoveDirection { Horizontal, Vertical, Custom }

    [Header("Cài đặt di chuyển")]
    [SerializeField] private MoveDirection direction = MoveDirection.Horizontal;
    [SerializeField] private float moveDistance = 5f;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float waitTime = 0.5f;

    [Header("Custom (chỉ dùng khi direction = Custom)")]
    [SerializeField] private Vector3 pointB = Vector3.zero;

    private Vector3 pointA;
    private Vector3 targetPoint;
    private float waitTimer = 0f;
    private bool waiting = false;
    private bool movingToB = true;

    // Tracking player parenting
    private Transform playerOnPlatform;

    void Start()
    {
        pointA = transform.position;

        if (direction == MoveDirection.Custom && pointB != Vector3.zero)
        {
            // pointB đã được set trong Inspector (world space offset)
            pointB = pointA + pointB;
        }
        else if (direction == MoveDirection.Horizontal)
        {
            pointB = pointA + Vector3.right * moveDistance;
        }
        else // Vertical
        {
            pointB = pointA + Vector3.up * moveDistance;
        }

        targetPoint = pointB;
    }

    void FixedUpdate()
    {
        if (waiting)
        {
            waitTimer -= Time.fixedDeltaTime;
            if (waitTimer <= 0f)
            {
                waiting = false;
                // Đổi hướng
                movingToB = !movingToB;
                targetPoint = movingToB ? pointB : pointA;
            }
            return;
        }

        // Di chuyển bệ
        Vector3 oldPos = transform.position;
        transform.position = Vector3.MoveTowards(transform.position, targetPoint, moveSpeed * Time.fixedDeltaTime);

        // Kéo nhân vật theo
        if (playerOnPlatform != null)
        {
            Vector3 delta = transform.position - oldPos;
            playerOnPlatform.position += delta;
        }

        // Đã đến nơi?
        if (Vector3.Distance(transform.position, targetPoint) < 0.01f)
        {
            waiting = true;
            waitTimer = waitTime;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            // Kiểm tra Player đứng TRÊN bệ (không phải va chạm ngang)
            if (collision.transform.position.y > transform.position.y)
            {
                playerOnPlatform = collision.transform;
            }
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            playerOnPlatform = null;
        }
    }

    void OnDrawGizmos()
    {
        Vector3 a = Application.isPlaying ? pointA : transform.position;
        Vector3 b;

        if (direction == MoveDirection.Custom && pointB != Vector3.zero && !Application.isPlaying)
        {
            b = a + pointB;
        }
        else if (direction == MoveDirection.Horizontal)
        {
            b = a + Vector3.right * moveDistance;
        }
        else if (direction == MoveDirection.Vertical)
        {
            b = a + Vector3.up * moveDistance;
        }
        else
        {
            b = Application.isPlaying ? pointB : a;
        }

        Gizmos.color = new Color(0f, 0.8f, 1f, 0.6f);
        Gizmos.DrawLine(a, b);
        Gizmos.DrawSphere(a, 0.2f);
        Gizmos.DrawSphere(b, 0.2f);

#if UNITY_EDITOR
        UnityEditor.Handles.Label(a + Vector3.up * 0.5f, "A");
        UnityEditor.Handles.Label(b + Vector3.up * 0.5f, "B");
#endif
    }
}
