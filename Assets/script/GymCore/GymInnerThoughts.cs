using FinalProject.Gym.NPC;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    [DefaultExecutionOrder(50)]
    public sealed class GymInnerThoughts : MonoBehaviour, IAnxietyReflectionPresenter
    {
        [SerializeField, Range(0f, 100f)] private float anxietyThreshold = 30f;
        [SerializeField, Min(0f)] private float globalCooldown = 6f;
        [SerializeField, Min(0f)] private float sameNpcCooldown = 10f;
        [SerializeField, TextArea(1, 3), Tooltip("自行填寫內心話，每個元素一句。NPC 附近的內心話與高焦慮滿版文字共用此清單；空白會略過。")]
        private string[] thoughts =
        {
            "他為什麼一直看我？", "我是不是要被嘲笑了？", "他是不是覺得我做得不標準？",
            "我會不會擋到別人？", "大家是不是都比我厲害？"
        };
        [SerializeField, Tooltip("超過 Start Anxiety 開始跳出；到 Full Anxiety 填滿畫面。文字使用上方 Thoughts，可自行修改。")]
        private AnxietyThoughtFloodSettings screenThoughts = new AnxietyThoughtFloodSettings();
        [SerializeField, Tooltip("調整滿版內心話的文字顏色與每句外面的方框。字級在 Screen Thoughts / Font Size 設定。")]
        private AnxietyThoughtAppearance screenThoughtAppearance = new AnxietyThoughtAppearance();
        private readonly OverthinkingSession session = new OverthinkingSession();
        private GymGameBridge bridge;
        private ThoughtBubbleUI view;
        private GymVeteranNPC source;
        private AnxietyThoughtFloodView flood;
        private bool applicationPaused;
        // Finishing the last station must not pause a reflection that the queued growth effect waits for.
        public bool AllowModalReflection => bridge != null
            && AdamGrowthSession.ExistingOn(bridge.Game)?.AllowReflectionBeforeVictory == true;
        public void Bind(GymGameBridge context, ThoughtBubbleUI ui)
        {
            if (flood != null) { flood.Hide(); Destroy(flood.gameObject); flood = null; }
            if (bridge != null && bridge.Anxiety != null) bridge.Anxiety.UnbindReflectionPresenter(this);
            bridge = context; view = ui; session.ActivateStone(false);
            if (bridge.Anxiety != null) bridge.Anxiety.BindReflectionPresenter(this, view);
        }
        private void LateUpdate()
        {
            if (bridge == null || !bridge.isActiveAndEnabled || view == null)
            { if (flood != null) flood.Hide(); return; }
            if (bridge.Anxiety != null && bridge.Anxiety.HasReflection)
            { if (flood != null) flood.Hide(); source = null; bridge.Anxiety.PresentReflection(this); return; }
            if (applicationPaused || bridge.IsModal || bridge.IsMinigameActive || !view.CanDisplay)
            { if (flood != null) flood.Hide(); view.Hide(); source = null; return; }
            if (ShowScreenThoughts()) return;
            GymVeteranNPC nearest = bridge.NearestAnxietySource;
            if (nearest == null)
            { view.Hide(); source = null; return; }
            if (view.IsVisible)
            {
                if (source == null || !source.IsAnxietySource) { view.Hide(); source = null; }
                return;
            }
            // The initial notice may show a thought even below the recurring-anxiety threshold.
            if (nearest.State != VeteranState.Detected && bridge.Anxiety.Value < anxietyThreshold) return;
            if (!view.CanDisplay) return;
            if (session.TryThought(nearest.GetInstanceID(), Time.timeAsDouble, globalCooldown, sameNpcCooldown, thoughts, out string line))
            { source = nearest; view.Show(line); }
        }
        private bool ShowScreenThoughts()
        {
            if (screenThoughts == null || !screenThoughts.enabled || bridge.Anxiety == null || bridge.UI == null)
            { if (flood != null) flood.Hide(); return false; }
            // The model owns threshold/content validation; no NPC proximity is needed for high anxiety.
            if (flood == null) flood = AnxietyThoughtFloodView.Create(bridge.UI);
            flood.Tick(bridge.Anxiety.Value, Time.deltaTime, thoughts, screenThoughts, screenThoughtAppearance);
            if (!flood.IsVisible) { flood.Hide(); return false; }
            view.Hide(); source = null;
            flood.MaintainHeartbeat();
            return true;
        }
        public void ResetRound()
        {
            session.Reset(); session.ActivateStone(false); source = null;
            if (view != null) view.Hide(); if (flood != null) flood.Hide();
        }
        public void RestoreReflectionPresenter()
        { if (bridge != null && bridge.Anxiety != null) bridge.Anxiety.BindReflectionPresenter(this, view); }
        private void OnDisable()
        {
            if (flood != null) flood.Hide();
            if (bridge != null && bridge.Anxiety != null) bridge.Anxiety.UnbindReflectionPresenter(this);
            if (view != null) view.Hide(); source = null;
        }
        private void OnEnable()
        { if (Application.isPlaying && bridge != null && bridge.Anxiety != null) bridge.Anxiety.BindReflectionPresenter(this, view); }
        private void OnApplicationPause(bool value) { applicationPaused = value; if (value && flood != null) flood.Hide(); }
        private void OnDestroy() { if (flood != null) Destroy(flood.gameObject); }
    }
}
