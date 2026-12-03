using System;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    [CreateAssetMenu(menuName = "Gym/Visual Novel Dialogue", fileName = "NPCDialogue")]
    public sealed class VisualNovelDialogueData : ScriptableObject
    {
        public Sprite gymBackground;
        public Sprite defaultPortrait;
        public Sprite playerPortrait;
        [Tooltip("Choose one NPC entry per conversation instead of playing Entries as a sequence. Its Friendly Reply stays paired with that line.")]
        public bool randomizeEntries;
        public VisualNovelDialogueEntry[] entries = new VisualNovelDialogueEntry[0];
        [TextArea(1, 4)] public string friendlyReply = "謝謝你，我會慢慢來。";
        [TextArea(1, 4)] public string declineReply = "沒問題，祝你訓練順利，我先去練了。";
    }

    [Serializable]
    public sealed class NPCDialogueExpression
    {
        public string expression = "neutral";
        public Sprite portrait;
    }

    [Serializable]
    public sealed class NPCDialogueAppearance
    {
        public string displayName;
        public Sprite portrait;
        public NPCDialogueExpression[] expressions = new NPCDialogueExpression[0];
        public VisualNovelDialogueData dialogue;
    }

    public sealed class VisualNovelDialogueRequest
    {
        public NPCDialogueController owner;
        public GymGameBridge bridge;
        public GymVeteranNPC npc;
        public VisualNovelDialogueData data;
        public VisualNovelDialogueEntry[] entries;
        public string npcName, playerName, scenePath;
        public Sprite Portrait(string expression) => npc != null ? npc.PortraitForExpression(expression)
            : data != null ? data.defaultPortrait : null;
    }
}
