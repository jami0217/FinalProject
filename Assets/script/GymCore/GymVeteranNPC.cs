using FinalProject.Gym.NPC;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class GymVeteranNPC : MonoBehaviour
    {
        [SerializeField] private string displayName = "健身老手";
        [SerializeField, Tooltip("Optional head transform; otherwise the top of the NPC sprite is used.")]
        private Transform dialogueAnchor;
        [SerializeField] private Vector3 dialogueOffset = new Vector3(0f, 0.25f, 0f);
        [SerializeField, TextArea(1, 4), Tooltip("Optional NPC-specific lines. Empty uses the existing dialogue controller pool.")]
        private string[] friendlyDialogueLines = new string[0];
        [Header("Visual Novel")]
        [SerializeField] private Sprite dialoguePortrait;
        [SerializeField] private NPCDialogueExpression[] dialogueExpressions = new NPCDialogueExpression[0];
        [SerializeField] private VisualNovelDialogueData visualNovelDialogue;
        private NPCDialogueAppearance automaticAppearance;
        [SerializeField] private VeteranApproachSettings settings = new VeteranApproachSettings();
        [SerializeField, Min(0.05f)] private float approachSpeed = 0.8f;
        [SerializeField] private Collider2D walkableArea;
        [SerializeField] private LayerMask obstacleLayers = Physics2D.DefaultRaycastLayers;
        [SerializeField, Tooltip("Walls in Obstacle Layers block discovery and conversation.")]
        private bool requireLineOfSight = true;
        [SerializeField, Min(1), Tooltip("Completed stations needed before this NPC approaches. At least one is always required, including old scenes saved with zero.")]
        private int minimumCompletedStations = 1;
        private GymGameBridge bridge;
        private VeteranApproachModel model;
        private Rigidbody2D body;
        private CircleCollider2D bodyCollider;
        private Collider2D playerBodyCollider;
        private NPCWander2D wander;
        private SpriteRenderer visual;
        private Vector2 home;
        private bool originalWanderEnabled;
        private bool ownsMovement;
        private bool previousAvoidActors;
        private string automaticDisplayName;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[48];
        public string DisplayName => !string.IsNullOrWhiteSpace(displayName) && displayName.Trim() != "健身老手"
            ? displayName.Trim() : automaticDisplayName ?? "健身老手";
        public string VisualCharacterId => wander != null ? wander.VisualCharacterId : string.Empty;
        public Vector3 DialogueOffset => dialogueOffset;
        public System.Collections.Generic.IReadOnlyList<string> FriendlyDialogueLines => friendlyDialogueLines;
        public VisualNovelDialogueData VisualNovelDialogue => visualNovelDialogue != null ? visualNovelDialogue : automaticAppearance?.dialogue;
        public Color PortraitPlaceholderColor => Color.HSVToRGB(Mathf.Repeat(GetInstanceID() * 0.173f, 1f), 0.3f, 0.8f);
        public Sprite PortraitForExpression(string expression)
        {
            Sprite Find(NPCDialogueExpression[] options)
            {
                if (options != null) foreach (NPCDialogueExpression item in options)
                    if (item != null && item.portrait != null && string.Equals(item.expression, expression, System.StringComparison.OrdinalIgnoreCase)) return item.portrait;
                return null;
            }
            Sprite result = Find(dialogueExpressions);
            if (result != null) return result;
            if (dialoguePortrait != null) return dialoguePortrait;
            result = Find(automaticAppearance?.expressions);
            if (result != null) return result;
            if (automaticAppearance?.portrait != null) return automaticAppearance.portrait;
            return VisualNovelDialogue != null ? VisualNovelDialogue.defaultPortrait : null;
        }
        public void AssignAutomaticDialogueAppearance(NPCDialogueAppearance appearance)
        {
            if (automaticAppearance != null || appearance == null) return;
            automaticAppearance = appearance;
            if (!string.IsNullOrWhiteSpace(appearance.displayName)) automaticDisplayName = appearance.displayName.Trim();
        }
        public Vector3 DialogueHeadPosition
        {
            get
            {
                if (dialogueAnchor != null) return dialogueAnchor.position;
                if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
                if (visual != null) return new Vector3(visual.bounds.center.x, visual.bounds.max.y, transform.position.z);
                return transform.position + Vector3.up * 0.35f;
            }
        }
        public void AssignAutomaticDisplayName(int ordinal)
        {
            if (automaticDisplayName != null) return;
            automaticDisplayName = "健身老手 " + (ordinal < 26 ? ((char)('A' + Mathf.Max(0, ordinal))).ToString() : (ordinal + 1).ToString());
        }
        public VeteranState State => model != null ? model.State : VeteranState.Wandering;
        private Vector2 BodyPosition => bodyCollider != null ? (Vector2)bodyCollider.bounds.center : (Vector2)transform.position;
        // The gym player's feet/collider are offset from its root. All encounter checks and
        // movement must target the same physical position, otherwise the player blocks arrival.
        private Vector2 PlayerPosition => playerBodyCollider != null && playerBodyCollider.enabled
            && playerBodyCollider.gameObject.activeInHierarchy
                ? (Vector2)playerBodyCollider.bounds.center : (Vector2)bridge.Player.transform.position;
        public float PlayerDistance => bridge != null && bridge.Player != null
            ? Vector2.Distance(BodyPosition, PlayerPosition) : float.PositiveInfinity;
        private bool HasRequiredProgress => bridge != null && bridge.Progress != null
            && NPCWorkoutGate.IsUnlocked(bridge.Progress.CompletedCount, minimumCompletedStations);
        public bool IsAnxietySource => isActiveAndEnabled && HasRequiredProgress && (State == VeteranState.Detected
            || State == VeteranState.Approaching || State == VeteranState.Waiting)
            && PlayerDistance <= settings.detectionRadius;
        public bool CanTalk => isActiveAndEnabled && HasRequiredProgress && bridge.EncounterOwner == this
            && State == VeteranState.Waiting && PlayerDistance <= settings.stopDistance + 1.2f && HasLineOfSight();
        public bool CanDiscoverPlayer => isActiveAndEnabled && model != null && HasRequiredProgress
            && model.CanDiscover(PlayerDistance, Vector2.Distance(body.position, home)) && HasLineOfSight();

        public void ConfigureApproach(VeteranApproachSettings configuration, float speed, int minimumStations = 1)
        {
            if (model != null) return;
            settings = (configuration ?? new VeteranApproachSettings()).NormalizedCopy();
            approachSpeed = Mathf.Max(0.05f, speed);
            minimumCompletedStations = Mathf.Max(1, minimumStations);
        }

        public void Initialize(GymGameBridge context)
        {
            if (context == null || !isActiveAndEnabled) return;
            if (bridge == context && model != null) return;
            bridge = context;
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CircleCollider2D>();
            playerBodyCollider = bridge.Player != null ? bridge.Player.GetComponent<Collider2D>() : null;
            wander = GetComponent<NPCWander2D>();
            visual = GetComponentInChildren<SpriteRenderer>();
            settings = (settings ?? new VeteranApproachSettings()).NormalizedCopy();
            model = new VeteranApproachModel(settings);
            home = wander != null ? wander.HomePosition : body.position;
            originalWanderEnabled = wander != null && wander.enabled;
            if (wander != null)
            {
                previousAvoidActors = wander.AvoidActorsAndEquipment;
                wander.AvoidActorsAndEquipment = true;
                if (walkableArea == null) walkableArea = wander.WalkableArea;
                obstacleLayers = wander.ObstacleLayers;
            }
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            context.RegisterVeteran(this);
        }

        private void Start()
        {
            if (bridge == null && GymGameBridge.Instance != null) Initialize(GymGameBridge.Instance);
        }

        private void FixedUpdate()
        {
            // Also binds NPCs re-enabled or spawned after the initial scene scan.
            if (bridge == null && GymGameBridge.Instance != null) Initialize(GymGameBridge.Instance);
            if (bridge == null || !bridge.isActiveAndEnabled || bridge.Player == null || model == null) return;
            if (bridge.ShouldFreezeVeterans)
            {
                TakeMovement();
                body.linearVelocity = Vector2.zero;
                return;
            }
            bool allowDiscovery = State != VeteranState.Wandering || bridge.TryReserveEncounter(this);
            if ((State == VeteranState.Detected || State == VeteranState.Approaching || State == VeteranState.Waiting)
                && !HasLineOfSight()) Dismiss();
            model.Tick(Time.fixedDeltaTime, PlayerDistance, Vector2.Distance(body.position, home), false, allowDiscovery);
            if (State == VeteranState.Leaving) bridge.BeginEncounterQuietPeriod(this);
            if (State == VeteranState.Wandering || State == VeteranState.Cooldown)
            {
                bridge.ReleaseEncounter(this);
                ReleaseMovement();
                return;
            }
            TakeMovement();
            body.linearVelocity = Vector2.zero;
            Vector2 player = PlayerPosition;
            Vector2 bodyPosition = BodyPosition;
            Face(player - bodyPosition);
            if (State == VeteranState.Approaching)
            {
                Vector2 away = (bodyPosition - player).normalized;
                if (away.sqrMagnitude < 0.01f) away = Vector2.left;
                MoveTowards(player + away * settings.stopDistance - (bodyPosition - body.position));
            }
            else if (State == VeteranState.Leaving) MoveTowards(home);
        }

        public bool BeginTalk() => CanTalk && model.BeginTalk();
        public void Dismiss()
        {
            if (model == null) return;
            model.Dismiss();
            if (State == VeteranState.Leaving && bridge != null) bridge.BeginEncounterQuietPeriod(this);
        }
        public void ResetForNewRound()
        {
            if (bridge != null) bridge.ReleaseEncounter(this);
            if (model != null) { model.Reset(); ReleaseMovement(); }
        }

        private bool HasLineOfSight()
        {
            if (!requireLineOfSight) return true;
            if (bridge == null || bridge.Player == null || body == null) return false;
            ContactFilter2D filter = NPCPhysics2D.ObstacleFilter(obstacleLayers);
            int count = Physics2D.Linecast(BodyPosition, PlayerPosition, filter, hits);
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = hits[i].collider;
                if (hit != null && hit != walkableArea && hit.attachedRigidbody != body
                    && !NPCPhysics2D.TryGetPlayer(hit, out _)) return false;
            }
            return true;
        }

        public void Unbind()
        {
            if (body != null && ownsMovement) body.linearVelocity = Vector2.zero;
            ReleaseMovement();
            if (wander != null) wander.AvoidActorsAndEquipment = previousAvoidActors;
            if (bridge != null) bridge.UnregisterVeteran(this);
            bridge = null;
            model = null;
        }

        private void TakeMovement()
        {
            if (ownsMovement) return;
            ownsMovement = true;
            if (wander != null) wander.enabled = false;
        }
        private void ReleaseMovement()
        {
            if (!ownsMovement) return;
            ownsMovement = false;
            if (wander != null)
            {
                // Resume in the original patrol, including a gradual return after a timed-out approach.
                wander.RestartWanderingAtCurrentPosition();
                wander.enabled = originalWanderEnabled;
            }
        }

        private void MoveTowards(Vector2 target)
        {
            Vector2 difference = target - body.position;
            if (difference.sqrMagnitude < 0.0025f) return;
            Vector2 direction = difference.normalized;
            float distance = Mathf.Min(approachSpeed * Time.fixedDeltaTime, difference.magnitude);
            float radius = bodyCollider.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
            Vector2 offset = (Vector2)bodyCollider.bounds.center - body.position;
            ContactFilter2D filter = NPCPhysics2D.ObstacleFilter(obstacleLayers);
            filter.useTriggers = true;
            int count = Physics2D.CircleCast(body.position + offset, radius, direction, filter, hits, distance + 0.03f);
            if (count == hits.Length) return;
            for (int i = 0; i < count; i++)
                if (Blocks(hits[i].collider)) distance = Mathf.Min(distance, Mathf.Max(0f, hits[i].distance - 0.03f));
            Vector2 next = body.position + direction * distance;
            if (distance <= 0.001f || !NPCPhysics2D.InsideArea(walkableArea, next + offset, radius)) return;
            Face(direction);
            body.MovePosition(next);
        }

        private bool Blocks(Collider2D collider)
        {
            if (collider == null || collider == walkableArea || collider.attachedRigidbody == body) return false;
            if (!collider.isTrigger || NPCPhysics2D.TryGetPlayer(collider, out _)) return true;
            // Sensors are ignored, while actual NPC bodies and equipment interaction volumes are avoided.
            return collider.GetComponent<NPCWander2D>() != null || collider.GetComponent<GymVeteranNPC>() != null
                || collider.GetComponentInParent<GymEquipmentInteractable>() != null;
        }
        private void Face(Vector2 direction) { if (visual != null && Mathf.Abs(direction.x) > 0.01f) visual.flipX = direction.x < 0f; }
        private void OnDisable() { Unbind(); }
        private void OnValidate()
        {
            settings = (settings ?? new VeteranApproachSettings()).NormalizedCopy();
            approachSpeed = Mathf.Max(0.05f, approachSpeed);
            minimumCompletedStations = Mathf.Max(1, minimumCompletedStations);
        }
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, settings != null ? settings.detectionRadius : 4f);
        }
    }
}
