using UnityEngine;

namespace FinalProject.Gym.NPC
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class NPCWander2D : MonoBehaviour
    {
        [SerializeField] private OverthinkingManager manager;
        [SerializeField] private Collider2D walkableArea;
        [SerializeField] private LayerMask obstacleLayers = Physics2D.DefaultRaycastLayers;
        [SerializeField] private Transform areaCenter;
        [SerializeField, Min(0.1f)] private float wanderRadius = 1.6f;
        [SerializeField, Min(0.05f)] private float moveSpeed = 0.65f;
        [SerializeField, Min(0f)] private float minimumPause = 0.7f;
        [SerializeField, Min(0f)] private float maximumPause = 2.2f;
        [SerializeField] private Vector2 initialFacing = Vector2.right;
        [SerializeField] private SpriteRenderer characterRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private string speedParameter = "Speed";
        [SerializeField] private bool avoidActorsAndEquipment = true;

        [Header("腳底碰撞圓微調")]
        [SerializeField] private Vector2 footColliderOffset = new Vector2(0f, -0.35f);
        [SerializeField, Min(0.05f)] private float footColliderRadius = 0.2f;

        private readonly Collider2D[] overlaps = new Collider2D[32];
        private readonly RaycastHit2D[] hits = new RaycastHit2D[32];
        private readonly System.Random random = new System.Random(System.Guid.NewGuid().GetHashCode());

        private Rigidbody2D body;
        private CircleCollider2D bodyCollider;
        private Vector2 origin;
        private Vector2 target;
        private float waitRemaining;
        private bool hasTarget;
        private bool hasSpeedParameter;
        private Rect? patrolBounds;
        private Sprite generatedSprite;

        private GameObject[] idlePrefabs;
        private GameObject[] runPrefabs;
        private GameObject[] idleInstances;
        private GameObject[] runInstances;
        private GameObject activeVisual;
        private Vector2 facingDirection = Vector2.down;

        public string VisualCharacterId { get; private set; }
        private const float Skin = 0.03f;
        private Vector2 Center => areaCenter != null ? (Vector2)areaCenter.position : origin;
        private float Radius => bodyCollider.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
        private Vector2 BodyOffset => (Vector2)bodyCollider.bounds.center - body.position;
        public Collider2D WalkableArea => walkableArea;
        public LayerMask ObstacleLayers => obstacleLayers;
        public bool AvoidActorsAndEquipment { get => avoidActorsAndEquipment; set => avoidActorsAndEquipment = value; }
        public Vector2 HomePosition => Center;
        public void SetPatrolBounds(Rect bounds) { patrolBounds = bounds; }

        public void RestartWanderingAtCurrentPosition()
        {
            if (body == null) return;
            EnsureSafePositionFromWall();
            Pause();
        }

        public void Configure(OverthinkingManager value, Collider2D area, LayerMask obstacles,
            float radius, float speed, SpriteRenderer visual = null, Sprite ownedPlaceholder = null)
        {
            manager = value; walkableArea = area; obstacleLayers = obstacles;
            wanderRadius = Mathf.Max(0.1f, radius); moveSpeed = Mathf.Max(0.05f, speed);
            if (visual != null) characterRenderer = visual;
            if (ownedPlaceholder != null) generatedSprite = ownedPlaceholder;
            EnsureSafePositionFromWall();
        }

        public void SetAnimationPrefabs(GameObject[] idle, GameObject[] run, string characterId)
        {
            if (idle == null || run == null || idle.Length < 4 || run.Length < 4) return;
            for (int i = 0; i < 4; i++) if (idle[i] == null || run[i] == null) return;

            ClearVisualInstances();

            idlePrefabs = idle;
            runPrefabs = run;
            VisualCharacterId = characterId;
            if (characterRenderer != null) characterRenderer.enabled = false;

            idleInstances = new GameObject[4];
            runInstances = new GameObject[4];

            for (int i = 0; i < 4; i++)
            {
                idleInstances[i] = CreateVisualInstance(idle[i]);
                runInstances[i] = CreateVisualInstance(run[i]);
            }

            UpdateAnimatedVisual(false);
        }

        private GameObject CreateVisualInstance(GameObject prefab)
        {
            GameObject instance = Instantiate(prefab, transform, false);
            instance.name = prefab.name;
            foreach (SpriteRenderer renderer in instance.GetComponentsInChildren<SpriteRenderer>(true))
            {
                renderer.sortingLayerName = "playarea";
                renderer.sortingOrder = 0;
                renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            }
            instance.SetActive(false);
            return instance;
        }

        private void ClearVisualInstances()
        {
            if (idleInstances != null)
            {
                for (int i = 0; i < idleInstances.Length; i++)
                    if (idleInstances[i] != null) Destroy(idleInstances[i]);
            }
            if (runInstances != null)
            {
                for (int i = 0; i < runInstances.Length; i++)
                    if (runInstances[i] != null) Destroy(runInstances[i]);
            }
            idleInstances = null;
            runInstances = null;
            activeVisual = null;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CircleCollider2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            // Movement casts stop at walls, while the NPC body never pushes or traps the player.
            bodyCollider.isTrigger = true;
            bodyCollider.offset = footColliderOffset;
            bodyCollider.radius = footColliderRadius;

            origin = body.position;
            EnsureSafePositionFromWall();

            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            if (characterRenderer != null && characterRenderer.sprite == null)
            {
                generatedSprite = NPCOverthinkingFactory.CreatePlaceholderSprite();
                characterRenderer.sprite = generatedSprite;
            }
            if (characterRenderer != null && Mathf.Abs(initialFacing.x) > 0.01f) characterRenderer.flipX = initialFacing.x < 0f;
            if (animator != null)
                foreach (AnimatorControllerParameter parameter in animator.parameters)
                    if (parameter.name == speedParameter && parameter.type == AnimatorControllerParameterType.Float) hasSpeedParameter = true;
            Pause();
        }

        /// <summary>
        /// 如果生成點太靠近牆壁導致腳底碰撞圓重疊，自動往周圍安全地板推開，避免一出生就卡死。
        /// </summary>
        private void EnsureSafePositionFromWall()
        {
            if (body == null || bodyCollider == null || walkableArea == null) return;

            Vector2 currentFoot = body.position + BodyOffset;
            if (NPCPhysics2D.CanStand(currentFoot, Radius + Skin, walkableArea, obstacleLayers, overlaps, body, AvoidActorsAndEquipment))
                return;

            // 依序往 8 個方向（優先往上離開下牆）搜尋最近的安全點
            Vector2[] directions =
            {
                Vector2.up,
                new Vector2(0.7f, 0.7f),
                new Vector2(-0.7f, 0.7f),
                Vector2.right,
                Vector2.left,
                new Vector2(0.7f, -0.7f),
                new Vector2(-0.7f, -0.7f),
                Vector2.down
            };

            for (float dist = 0.15f; dist <= 2.0f; dist += 0.15f)
            {
                foreach (Vector2 dir in directions)
                {
                    Vector2 candidateFoot = currentFoot + dir * dist;
                    if (NPCPhysics2D.CanStand(candidateFoot, Radius + Skin, walkableArea, obstacleLayers, overlaps, body, AvoidActorsAndEquipment))
                    {
                        Vector2 safeBodyPos = candidateFoot - BodyOffset;
                        body.position = safeBodyPos;
                        transform.position = safeBodyPos;
                        origin = safeBodyPos;
                        return;
                    }
                }
            }
        }

        private void FixedUpdate()
        {
            body.linearVelocity = Vector2.zero;
            if (manager != null && manager.IsSuppressed) { Animate(0f); return; }
            if (waitRemaining > 0f) { waitRemaining -= Time.fixedDeltaTime; Animate(0f); return; }
            if (!hasTarget && !ChooseTarget()) { Pause(); return; }

            Vector2 difference = target - body.position;
            if (difference.sqrMagnitude < 0.0025f) { Pause(); return; }
            Vector2 direction = difference.normalized;
            float distance = Mathf.Min(moveSpeed * Time.fixedDeltaTime, difference.magnitude);
            ContactFilter2D filter = NPCPhysics2D.ObstacleFilter(obstacleLayers);
            filter.useTriggers = AvoidActorsAndEquipment;
            int count = Physics2D.CircleCast(body.position + BodyOffset, Radius, direction,
                filter, hits, distance + Skin);
            if (count == hits.Length) { Pause(); return; }
            for (int i = 0; i < count; i++)
                if (BlocksMovement(hits[i].collider))
                    distance = Mathf.Min(distance, Mathf.Max(0f, hits[i].distance - Skin));

            Vector2 next = body.position + direction * distance;
            if (distance < 0.001f || !CanProgressWithinPatrol(next + BodyOffset)
                || !NPCPhysics2D.CanStand(next + BodyOffset, Radius, walkableArea, obstacleLayers, overlaps, body, AvoidActorsAndEquipment))
            { Pause(); return; }
            body.MovePosition(next);
            facingDirection = direction;
            if (characterRenderer != null && idlePrefabs == null && Mathf.Abs(direction.x) > 0.01f)
                characterRenderer.flipX = direction.x < 0f;
            Animate(moveSpeed);
        }

        private bool ChooseTarget()
        {
            float travelRadius = Mathf.Max(0f, wanderRadius - Radius);
            for (int attempt = 0; attempt < 20; attempt++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float distance = Mathf.Sqrt((float)random.NextDouble()) * travelRadius;
                Vector2 candidate = Center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                if ((candidate - (body.position + BodyOffset)).sqrMagnitude < 0.04f) continue;
                if (patrolBounds.HasValue && !InsidePatrol(candidate)) continue;
                if (!NPCPhysics2D.CanStand(candidate, Radius + Skin, walkableArea, obstacleLayers, overlaps, body, AvoidActorsAndEquipment)) continue;
                target = candidate - BodyOffset;
                hasTarget = true;
                return true;
            }
            return false;
        }

        private bool BlocksMovement(Collider2D collider)
        {
            if (collider == null || collider == walkableArea || collider.attachedRigidbody == body) return false;
            if (NPCPhysics2D.BlocksMovement(collider, walkableArea, body)) return true;
            return AvoidActorsAndEquipment && NPCPhysics2D.BlocksActorOrEquipment(collider, walkableArea, body);
        }

        private bool WithinWanderArea(Vector2 point)
        {
            float allowedRadius = Mathf.Max(0f, wanderRadius - Radius);
            return (point - Center).sqrMagnitude <= allowedRadius * allowedRadius;
        }

        private bool InsidePatrol(Vector2 point)
        {
            if (!patrolBounds.HasValue) return true;
            Rect bounds = patrolBounds.Value;
            return point.x >= bounds.xMin + Radius && point.x <= bounds.xMax - Radius
                && point.y >= bounds.yMin + Radius && point.y <= bounds.yMax - Radius;
        }

        private bool CanProgressWithinPatrol(Vector2 point)
        {
            if (WithinWanderArea(point) && InsidePatrol(point)) return true;
            Vector2 current = body.position + BodyOffset;
            return (!WithinWanderArea(current) || !InsidePatrol(current))
                && (point - Center).sqrMagnitude < (current - Center).sqrMagnitude;
        }

        private void Pause()
        {
            hasTarget = false;
            waitRemaining = Mathf.Max(0.05f, minimumPause + (maximumPause - minimumPause) * (float)random.NextDouble());
            Animate(0f);
        }

        private void Animate(float speed)
        {
            if (animator != null && hasSpeedParameter) animator.SetFloat(speedParameter, speed);
            UpdateAnimatedVisual(speed > 0f);
        }

        private void UpdateAnimatedVisual(bool running)
        {
            GameObject[] pool = running ? runInstances : idleInstances;
            if (pool == null) return;

            int directionIndex = Mathf.Abs(facingDirection.x) > Mathf.Abs(facingDirection.y)
                ? (facingDirection.x < 0f ? 1 : 2)
                : (facingDirection.y > 0f ? 3 : 0);

            GameObject targetVisual = pool[directionIndex];
            if (targetVisual == null || activeVisual == targetVisual) return;

            if (activeVisual != null) activeVisual.SetActive(false);
            activeVisual = targetVisual;
            activeVisual.SetActive(true);

            Animator visualAnim = activeVisual.GetComponentInChildren<Animator>(true);
            if (visualAnim != null)
            {
                visualAnim.enabled = true;
                visualAnim.speed = 1f;
                visualAnim.Play(0, -1, 0f);
            }

            characterRenderer = activeVisual.GetComponentInChildren<SpriteRenderer>(true);
        }

        private void OnDisable() { if (body != null) body.linearVelocity = Vector2.zero; Animate(0f); }
        private void OnDestroy()
        {
            ClearVisualInstances();
            if (generatedSprite != null) Destroy(generatedSprite);
        }

        private void OnValidate()
        {
            wanderRadius = Mathf.Max(0.1f, wanderRadius); moveSpeed = Mathf.Max(0.05f, moveSpeed);
            minimumPause = Mathf.Max(0f, minimumPause); maximumPause = Mathf.Max(minimumPause, maximumPause);
            footColliderRadius = Mathf.Max(0.05f, footColliderRadius);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = areaCenter != null ? areaCenter.position : Application.isPlaying ? (Vector3)origin : transform.position;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(center, wanderRadius);
            if (patrolBounds.HasValue)
            {
                Rect bounds = patrolBounds.Value;
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(bounds.center, bounds.size);
            }
        }
    }
}
