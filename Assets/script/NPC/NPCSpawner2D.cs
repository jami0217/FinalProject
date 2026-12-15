using System.Collections.Generic;
using UnityEngine;

namespace FinalProject.Gym.NPC
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(OverthinkingManager))]
    public sealed class NPCSpawner2D : MonoBehaviour
    {
        [SerializeField] private OverthinkingManager manager;
        [SerializeField, Range(0, 30)] private int npcCount = 5;
        [SerializeField, Tooltip("Optional prefab with NPCWander2D on its root; empty uses the existing placeholder.")]
        private GameObject npcPrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField, Tooltip("A trigger defining the floor, not a wall collider.")]
        private Collider2D walkableArea;
        [SerializeField] private LayerMask obstacleLayers = Physics2D.DefaultRaycastLayers;
        [SerializeField, Min(0.3f)] private float minimumSpawnSpacing = 1f;
        [SerializeField, Min(0.1f)] private float wanderRadius = 1.6f;
        [SerializeField, Min(0.05f)] private float moveSpeed = 0.65f;
        [SerializeField, Min(0.1f)] private float perceptionRadius = 1.5f;
        [SerializeField] private bool createStoneIfMissing = true;
        [Header("Distribution (runtime only; authored objects stay in place)")]
        [SerializeField, Tooltip("Use the camera viewport as a runtime floor. Prevents an offset root shifting all NPCs right. Disable to use the exact authored collider, including PolygonCollider2D.")]
        private bool useCameraCenteredArea = true;
        [SerializeField] private Camera distributionCamera;
        [SerializeField, Min(0f)] private float viewportPadding = 0.5f;
        [SerializeField, Tooltip("Left / center / right counts. All zero: distribute NPC Count evenly. Otherwise these counts replace NPC Count (maximum total 30).")]
        private Vector3Int regionCounts = Vector3Int.zero;
        [SerializeField] private bool reuseExistingSceneNpcs = true;
        [Header("Animated NPC visuals (array order: down, left, right, up)")]
        [SerializeField] private GameObject[] ameliaIdlePrefabs = new GameObject[4];
        [SerializeField] private GameObject[] ameliaRunPrefabs = new GameObject[4];
        [SerializeField] private GameObject[] bobIdlePrefabs = new GameObject[4];
        [SerializeField] private GameObject[] bobRunPrefabs = new GameObject[4];
        private readonly Collider2D[] overlaps = new Collider2D[64];
        private readonly List<Vector2> occupiedSpawns = new List<Vector2>();
        private readonly List<SpriteRenderer> equipmentVisuals = new List<SpriteRenderer>();
        private readonly System.Random random = new System.Random();
        private Transform player;
        private Collider2D activeArea;
        private Rect floorBounds;
        public Sprite[] desireSprites;

        public void Configure(OverthinkingManager value, Collider2D area, Transform[] points)
        { manager = value; walkableArea = area; spawnPoints = points; }

        private void Start()
        {
            if (manager == null) manager = GetComponent<OverthinkingManager>();
            Player existingPlayer = FindFirstObjectByType<Player>();
            if (existingPlayer != null) player = existingPlayer.transform;
            if (walkableArea == null) walkableArea = NPCOverthinkingFactory.CreateDefaultArea(transform);
            Physics2D.SyncTransforms();
            activeArea = walkableArea;
            floorBounds = DistributionBounds();
            if (useCameraCenteredArea && ResolveCamera() != null && ResolveCamera().orthographic)
            {
                GameObject area = new GameObject("NPC_RuntimeDistributedFloor", typeof(BoxCollider2D));
                area.transform.SetParent(transform, false);
                area.transform.position = new Vector3(floorBounds.center.x, floorBounds.center.y, transform.position.z);
                area.transform.rotation = Quaternion.identity;
                // Keep dimensions in world units even when the authoring root is scaled.
                Vector3 scale = area.transform.lossyScale;
                area.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(scale.x)),
                    1f / Mathf.Max(0.001f, Mathf.Abs(scale.y)), 1f);
                BoxCollider2D collider = area.GetComponent<BoxCollider2D>();
                collider.size = floorBounds.size; collider.isTrigger = true;
                activeArea = collider;
            }
            if (!activeArea.isTrigger) Debug.LogWarning("NPC Walkable Area should be a separate trigger collider; its settings were not changed.", this);
            Physics2D.SyncTransforms();
            foreach (GymEquipmentInteractable equipment in FindObjectsByType<GymEquipmentInteractable>(FindObjectsSortMode.None))
                if (equipment.gameObject.scene == gameObject.scene)
                    equipmentVisuals.AddRange(equipment.GetComponentsInChildren<SpriteRenderer>());
            int[] counts = NPCSpawnDistribution.Counts(npcCount, regionCounts.x, regionCounts.y, regionCounts.z);
            int desired = counts[0] + counts[1] + counts[2];
            int[] existingCounts = new int[3];
            int existingTotal = 0;
            if (reuseExistingSceneNpcs)
                foreach (NPCWander2D npc in FindObjectsByType<NPCWander2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    NPCSpawner2D owner = npc.GetComponentInParent<NPCSpawner2D>();
                    if (npc.gameObject.scene != gameObject.scene || (owner != null && owner != this)) continue;
                    occupiedSpawns.Add(npc.transform.position);
                    existingCounts[NPCSpawnDistribution.Region(npc.transform.position.x, floorBounds.xMin, floorBounds.width)]++;
                    existingTotal++;
                }
            if (existingTotal > desired) Debug.LogWarning("More fixed NPCs than the requested count: preserved all fixed NPCs and skipped extra spawning.", this);
            if (createStoneIfMissing && GetComponentInChildren<StoneSurpriseTrigger2D>(true) == null)
            {
                if (TryFindSpot(-1, 0.75f, -1, out Vector2 position)) NPCOverthinkingFactory.CreateStone(transform, manager, position);
                else Debug.LogWarning("No safe stone position found; the existing scene was not changed.", this);
            }
            float bodyRadius = PrefabRadius();
            if (bodyRadius <= 0f) return;
            int created = 0;
            int index = 0;
            for (int pass = 0; pass < 30 && existingTotal + created < desired; pass++)
                for (int region = 0; region < 3 && existingTotal + created < desired; region++)
                {
                    if (existingCounts[region] >= counts[region]) continue;
                    if (!TryFindSpot(index++, bodyRadius + 0.03f, region, out Vector2 position)) continue;
                    NPCWander2D wander;
                    if (npcPrefab == null) wander = NPCOverthinkingFactory.CreateNPC(transform, position, created, desireSprites[created % desireSprites.Length]);
                    else wander = Instantiate(npcPrefab, new Vector3(position.x, position.y, transform.position.z),
                        Quaternion.identity, transform).GetComponent<NPCWander2D>();
                    bool useAmelia = created % 2 == 0;
                    wander.SetAnimationPrefabs(useAmelia ? ameliaIdlePrefabs : bobIdlePrefabs,
                        useAmelia ? ameliaRunPrefabs : bobRunPrefabs, useAmelia ? "Amelia" : "Bob");
                    wander.Configure(manager, activeArea, obstacleLayers, wanderRadius, moveSpeed);
                    wander.AvoidActorsAndEquipment = true;
                    wander.SetPatrolBounds(RegionBounds(region));
                    NPCThoughtTrigger2D sensor = wander.GetComponentInChildren<NPCThoughtTrigger2D>(true);
                    if (sensor == null) sensor = NPCOverthinkingFactory.CreateDetectionZone(wander.transform);
                    sensor.Configure(manager, perceptionRadius);
                    occupiedSpawns.Add(position);
                    existingCounts[region]++; created++;
                }
            if (existingTotal + created < desired)
                Debug.LogWarning($"NPC distribution {existingTotal + created}/{desired}: left {existingCounts[0]}/{counts[0]}, center {existingCounts[1]}/{counts[1]}, right {existingCounts[2]}/{counts[2]}. Blocked regions were skipped rather than crowding another region. Check Gizmos, colliders and spacing.", this);
        }

        private Camera ResolveCamera() => distributionCamera != null ? distributionCamera : Camera.main;
        private Rect DistributionBounds()
        {
            Bounds authored = walkableArea != null ? walkableArea.bounds : new Bounds(transform.position, new Vector3(12f, 7f, 0f));
            Camera camera = ResolveCamera();
            if (!useCameraCenteredArea || camera == null || !camera.orthographic)
                return new Rect(authored.min, authored.size);
            float height = Mathf.Max(0.5f, camera.orthographicSize * 2f - viewportPadding * 2f);
            float width = Mathf.Max(0.5f, camera.orthographicSize * 2f * camera.aspect - viewportPadding * 2f);
            Vector2 center = camera.transform.position;
            return new Rect(center - new Vector2(width, height) * 0.5f, new Vector2(width, height));
        }
        private Rect RegionBounds(int region) => new Rect(floorBounds.xMin + floorBounds.width * region / 3f,
            floorBounds.yMin, floorBounds.width / 3f, floorBounds.height);

        private float PrefabRadius()
        {
            float parentScale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
            if (npcPrefab == null) return 0.22f * parentScale;
            CircleCollider2D collider = npcPrefab.GetComponent<CircleCollider2D>();
            NPCWander2D movement = npcPrefab.GetComponent<NPCWander2D>();
            Rigidbody2D prefabBody = npcPrefab.GetComponent<Rigidbody2D>();
            if (movement == null || !movement.enabled || collider == null || !collider.enabled
                || prefabBody == null || !prefabBody.simulated || !npcPrefab.activeSelf)
            {
                Debug.LogWarning("NPC Prefab needs an active root, enabled NPCWander2D / CircleCollider2D and simulated Rigidbody2D. No NPCs were spawned from this prefab.", this);
                return 0f;
            }
            return (collider.radius + collider.offset.magnitude) * parentScale
                * Mathf.Max(Mathf.Abs(npcPrefab.transform.localScale.x), Mathf.Abs(npcPrefab.transform.localScale.y));
        }

        private bool TryFindSpot(int index, float radius, int region, out Vector2 position)
        {
            Rect bounds = region < 0 ? floorBounds : RegionBounds(region);
            if (index >= 0 && spawnPoints != null)
                foreach (Transform point in spawnPoints)
                {
                    if (point == null) continue;
                    position = point.position;
                    if (position.x >= bounds.xMin + radius && position.x <= bounds.xMax - radius
                        && position.y >= bounds.yMin + radius && position.y <= bounds.yMax - radius && ValidSpot(position, radius)) return true;
                }
            for (int attempt = 0; attempt < 100; attempt++)
            {
                position = new Vector2(Mathf.Lerp(bounds.xMin + radius, bounds.xMax - radius, (float)random.NextDouble()),
                    Mathf.Lerp(bounds.yMin + radius, bounds.yMax - radius, (float)random.NextDouble()));
                if (bounds.width > radius * 2f && bounds.height > radius * 2f && ValidSpot(position, radius)) return true;
            }
            position = default; return false;
        }
        private bool ValidSpot(Vector2 position, float radius)
        {
            if (!NPCPhysics2D.CanStand(position, radius, activeArea, obstacleLayers, overlaps, null, true)) return false;
            // Some merged equipment is artwork with no collider. Still avoid spawning on its visible footprint.
            foreach (SpriteRenderer visual in equipmentVisuals)
                if (visual != null && visual.enabled && visual.gameObject.activeInHierarchy)
                {
                    Bounds bounds = visual.bounds;
                    Vector2 nearest = new Vector2(Mathf.Clamp(position.x, bounds.min.x, bounds.max.x),
                        Mathf.Clamp(position.y, bounds.min.y, bounds.max.y));
                    if ((nearest - position).sqrMagnitude < radius * radius) return false;
                }
            float spacing = Mathf.Max(minimumSpawnSpacing, radius * 2f + 0.05f);
            foreach (Vector2 existing in occupiedSpawns)
                if ((existing - position).sqrMagnitude < spacing * spacing) return false;
            float playerClearance = Mathf.Max(0.8f, radius + 0.5f);
            return player == null || ((Vector2)player.position - position).sqrMagnitude >= playerClearance * playerClearance;
        }
        private void OnValidate()
        {
            npcCount = Mathf.Clamp(npcCount, 0, 30); minimumSpawnSpacing = Mathf.Max(0.3f, minimumSpawnSpacing);
            wanderRadius = Mathf.Max(0.1f, wanderRadius); moveSpeed = Mathf.Max(0.05f, moveSpeed);
            perceptionRadius = Mathf.Max(0.1f, perceptionRadius); viewportPadding = Mathf.Max(0f, viewportPadding);
            regionCounts.x = Mathf.Clamp(regionCounts.x, 0, 30);
            regionCounts.y = Mathf.Clamp(regionCounts.y, 0, 30); regionCounts.z = Mathf.Clamp(regionCounts.z, 0, 30);
        }
        private void OnDrawGizmosSelected()
        {
            if (walkableArea == null) return;
            Rect bounds = Application.isPlaying ? floorBounds : DistributionBounds();
            Color[] colors = { Color.cyan, Color.green, Color.yellow };
            for (int i = 0; i < 3; i++)
            {
                Gizmos.color = colors[i];
                Gizmos.DrawWireCube(new Vector3(bounds.xMin + bounds.width * (i + 0.5f) / 3f, bounds.center.y, transform.position.z),
                    new Vector3(bounds.width / 3f, bounds.height, 0f));
            }
        }
    }
}
