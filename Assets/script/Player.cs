using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    public int playerCount = 3;
    public string playerName = "Eva";
    public string playerLevel = "初級";
    public float playerSpeed = 3f; // 原本沒乘到速度，這裡幫你補上了，可在 Inspector 自由調整
    public float jumpForce = 5f;
    public Vector3 targetPosition;
    public Camera playerCamera;

    private Rigidbody2D rb;
    private Vector2 moveInput;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f; // 2.5D 俯視視角不需要重力
        rb.constraints = RigidbodyConstraints2D.FreezeRotation; // 防止撞牆後角色旋轉
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // 防止高速移動穿牆
    }

    void Update()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");
        moveInput = new Vector2(moveX, moveY).normalized; // normalized 防止斜走變快
    }

    void FixedUpdate()
    {
        // 改用物理速度移動，牆壁與器材的 Box Collider 2D 就會正常擋住主角
        rb.linearVelocity = moveInput * playerSpeed;
    }
}
