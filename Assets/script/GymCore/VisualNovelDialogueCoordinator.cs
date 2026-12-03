using System;
using System.Collections.Generic;
using FinalProject.Gym.NPC;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace FinalProject.Gym.Core
{
    // A component on the EXISTING persistent GymGameManager, not a new singleton/root.
    [DisallowMultipleComponent]
    public sealed class VisualNovelDialogueCoordinator : MonoBehaviour
    {
        public const string DefaultScenePath = "Assets/Scenes/DialogueScene.unity";
        private VisualNovelDialogueRequest request;
        private VisualNovelDialogueView view;
        private Scene originScene, activeBeforeDialogue, dialogueScene;
        private AsyncOperation loading, unloading;
        private string pendingPath;
        private string originPath;
        private bool returning, abandoned, quitting;
        private int resumeFrame = -1;
        private readonly List<Canvas> canvases = new List<Canvas>();
        private readonly List<bool> canvasEnabled = new List<bool>();
        private readonly List<NPCWander2D> wanderers = new List<NPCWander2D>();
        private readonly List<bool> wanderEnabled = new List<bool>();
        private Player player;
        private Vector3 playerPosition, playerScale;
        private Quaternion playerRotation;
        private bool playerEnabled, previousBlocked;
        private SpriteRenderer[] playerSprites;
        private bool[] playerFacing;
        private GameObject previousSelection;
        public bool IsBusy => request != null;
        public VisualNovelDialogueRequest Request => request;
        public static VisualNovelDialogueCoordinator Current => GymGameManager.Instance != null
            ? GymGameManager.Instance.GetComponent<VisualNovelDialogueCoordinator>() : null;
        public static VisualNovelDialogueCoordinator EnsureOn(GymGameManager game)
        {
            VisualNovelDialogueCoordinator existing = game.GetComponent<VisualNovelDialogueCoordinator>();
            return existing != null ? existing : game.gameObject.AddComponent<VisualNovelDialogueCoordinator>();
        }
        public bool OwnsContext(GymGameBridge context) => request != null && request.bridge == context;
        private void OnEnable()
        {
            SceneManager.sceneLoaded -= SceneLoaded; SceneManager.sceneLoaded += SceneLoaded;
            SceneManager.sceneUnloaded -= SceneUnloaded; SceneManager.sceneUnloaded += SceneUnloaded;
        }
        public bool TryBegin(VisualNovelDialogueRequest dialogue)
        {
            if (quitting || !isActiveAndEnabled || IsBusy || loading != null || dialogue == null || dialogue.owner == null
                || dialogue.npc == null || dialogue.bridge == null || dialogue.bridge.Anxiety == null) return false;
            if (!Application.CanStreamedLevelBeLoaded(dialogue.scenePath))
            {
                Debug.LogError("DialogueScene is not in the active build scene list. Run Tools/Gym/Visual Novel/Create or Repair DialogueScene.", dialogue.owner);
                return false;
            }
            Scene already = SceneManager.GetSceneByPath(dialogue.scenePath);
            if (already.IsValid() && already.isLoaded)
            { Debug.LogError("DialogueScene is already loaded. Close its preview before starting a gym conversation.", dialogue.owner); return false; }
            request = dialogue; originScene = dialogue.bridge.gameObject.scene;
            activeBeforeDialogue = SceneManager.GetActiveScene();
            originPath = originScene.path;
            returning = abandoned = false; resumeFrame = -1; pendingPath = dialogue.scenePath;
            CaptureWorld();
            dialogue.bridge.RefreshInteractionLock();
            try { loading = SceneManager.LoadSceneAsync(dialogue.scenePath, LoadSceneMode.Additive); }
            catch (Exception error) { Debug.LogError("DialogueScene could not load: " + error.Message); RestoreWorld(); return false; }
            if (loading == null) { RestoreWorld(); return false; }
            return true;
        }
        private void CaptureWorld()
        {
            player = request.bridge.Player;
            previousBlocked = request.bridge.Game != null && request.bridge.Game.InteractionsBlocked;
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (player != null)
            {
                playerPosition = player.transform.position; playerRotation = player.transform.rotation;
                playerScale = player.transform.localScale; playerEnabled = player.enabled;
                playerSprites = player.GetComponentsInChildren<SpriteRenderer>(true);
                playerFacing = new bool[playerSprites.Length];
                for (int i = 0; i < playerSprites.Length; i++) playerFacing[i] = playerSprites[i].flipX;
            }
            foreach (GameObject root in originScene.GetRootGameObjects())
            {
                foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                { canvases.Add(canvas); canvasEnabled.Add(canvas.enabled); canvas.enabled = false; }
                foreach (NPCWander2D wander in root.GetComponentsInChildren<NPCWander2D>(true))
                { wanderers.Add(wander); wanderEnabled.Add(wander.enabled); wander.enabled = false; }
            }
        }
        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != pendingPath) return;
            loading = null; pendingPath = null;
            if (abandoned || request == null || this == null || !isActiveAndEnabled)
            {
                ActivateOrigin(); UnloadOrRecover(scene);
                if (this == null || !isActiveAndEnabled) SceneManager.sceneLoaded -= SceneLoaded;
                return;
            }
            dialogueScene = scene;
            if (returning) { ActivateOrigin(); UnloadOrRecover(scene); return; }
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (VisualNovelDialogueView candidate in root.GetComponentsInChildren<VisualNovelDialogueView>(true))
                {
                    if (view != null) { Debug.LogError("DialogueScene contains multiple dialogue views; cancelling safely."); RequestReturn(); return; }
                    view = candidate;
                }
            }
            if (view == null || !view.Bind(this, request))
            { Debug.LogError("DialogueScene has no usable VisualNovelDialogueView. Run the DialogueScene repair tool."); RequestReturn(); return; }
            if (!returning) SceneManager.SetActiveScene(scene);
        }
        private void SceneUnloaded(Scene scene)
        {
            if (!IsBusy) return;
            if (scene == originScene) RequestReturn();
            else if (scene == dialogueScene) { returning = true; resumeFrame = Time.frameCount + 1; }
        }
        private void Update()
        {
            if (!IsBusy) return;
            if (!returning && (request.owner == null || !request.owner.isActiveAndEnabled || request.npc == null || !request.npc.isActiveAndEnabled))
                RequestReturn();
            if (!returning && loading == null && view == null) RequestReturn();
            if (returning && loading == null && (unloading == null || unloading.isDone))
            {
                if (resumeFrame < 0) resumeFrame = Time.frameCount + 1;
                if (Time.frameCount >= resumeFrame) RestoreWorld();
            }
        }
        public bool CommitFriendly()
        {
            if (!IsBusy || returning || request.owner == null || view == null || view.Model == null
                || !view.Model.FriendlyCommitted || view.Model.Stage != VisualNovelStage.Reflecting) return false;
            return request.owner.CommitSceneFriendlyDialogue();
        }
        public void RequestReturn()
        {
            if (!IsBusy || returning) return;
            returning = true;
            if (view != null) view.HideForReturn();
            if (quitting) { RestoreWorld(); return; }
            ActivateOrigin();
            if (dialogueScene.IsValid() && dialogueScene.isLoaded)
                UnloadOrRecover(dialogueScene);
            // A pending load cannot be cancelled. Its sceneLoaded callback unloads it below.
        }
        public void CancelFor(NPCDialogueController owner) { if (request != null && request.owner == owner) RequestReturn(); }
        public void ViewStopped(VisualNovelDialogueView stopped) { if (view == stopped && !returning) RequestReturn(); }
        private void UnloadOrRecover(Scene scene)
        {
            if (SceneManager.sceneCount > 1) { unloading = SceneManager.UnloadSceneAsync(scene); return; }
            // Only for an external script forcibly unloading the retained gym. Normal return
            // never reloads it; recover shared progress rather than strand an empty screen.
            string fallback = Application.CanStreamedLevelBeLoaded(originPath) ? originPath : "Assets/Scenes/gym.unity";
            if (Application.CanStreamedLevelBeLoaded(fallback))
            {
                Debug.LogWarning("The originating gym was externally unloaded. Recovering a gym scene with the existing shared progress.");
                unloading = SceneManager.LoadSceneAsync(fallback, LoadSceneMode.Single);
            }
        }
        private void ActivateOrigin()
        {
            if (activeBeforeDialogue.IsValid() && activeBeforeDialogue.isLoaded)
            { SceneManager.SetActiveScene(activeBeforeDialogue); return; }
            if (originScene.IsValid() && originScene.isLoaded) { SceneManager.SetActiveScene(originScene); return; }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene other = SceneManager.GetSceneAt(i);
                if (other.isLoaded && other != dialogueScene) { SceneManager.SetActiveScene(other); return; }
            }
        }
        private void RestoreWorld()
        {
            VisualNovelDialogueRequest closing = request;
            if (closing == null) return;
            request = null;
            for (int i = 0; i < canvases.Count; i++) if (canvases[i] != null) canvases[i].enabled = canvasEnabled[i];
            for (int i = 0; i < wanderers.Count; i++) if (wanderers[i] != null) wanderers[i].enabled = wanderEnabled[i];
            canvases.Clear(); canvasEnabled.Clear(); wanderers.Clear(); wanderEnabled.Clear();
            if (player != null)
            {
                player.transform.SetPositionAndRotation(playerPosition, playerRotation); player.transform.localScale = playerScale;
                Rigidbody2D body = player.GetComponent<Rigidbody2D>();
                if (body != null) { body.position = playerPosition; body.rotation = playerRotation.eulerAngles.z; }
                if (playerSprites != null) for (int i = 0; i < playerSprites.Length; i++) if (playerSprites[i] != null) playerSprites[i].flipX = playerFacing[i];
            }
            if (closing != null && closing.owner != null) closing.owner.EndSceneDialogue();
            else if (GymGameManager.Instance != null) GymGameManager.Instance.InteractionsBlocked = previousBlocked;
            if (player != null) player.enabled = playerEnabled;
            if (closing?.bridge != null && closing.bridge.isActiveAndEnabled)
            {
                closing.bridge.GetComponent<GymInnerThoughts>()?.RestoreReflectionPresenter();
                closing.bridge.RefreshInteractionLock();
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
            player = null; view = null; returning = false; unloading = null; dialogueScene = default; resumeFrame = -1;
            if (loading == null) pendingPath = null;
            // Time.timeScale is intentionally never changed: external pause state stays authoritative.
        }
        private void OnDisable()
        {
            abandoned = true;
            if (view != null) view.HideForReturn();
            if (!quitting && (IsBusy || loading != null)) ActivateOrigin();
            if (!quitting && dialogueScene.IsValid() && dialogueScene.isLoaded) UnloadOrRecover(dialogueScene);
            RestoreWorld();
            SceneManager.sceneUnloaded -= SceneUnloaded;
            if (quitting || loading == null) SceneManager.sceneLoaded -= SceneLoaded;
        }
        private void OnApplicationQuit() { quitting = true; }
    }
}
