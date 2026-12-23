using UnityEngine;

public class GymEquipmentInteractable : MonoBehaviour
{
    public string equipmentId;
    public string displayName;
    [TextArea] public string description;

    [Header("器材名稱字級")]
    [SerializeField, Min(1), Tooltip("器材上方名稱的字體大小，包含「已完成」狀態文字。")]
    private int labelFontSize = 35;

    private void OnGUI()
    {
        GymGameManager manager = GymGameManager.Instance;
        FinalProject.Gym.Core.GymGameBridge core = FinalProject.Gym.Core.GymGameBridge.Instance;
        Transform introStory = core != null && core.UI != null ? core.UI.transform.Find("IntroStory") : null;
        if (manager == null || core == null || manager.IsMiniGameOpen || manager.InteractionsBlocked || core.IsModal
            || (introStory != null && introStory.gameObject.activeInHierarchy))
        {
            return;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return;
        }

        Vector3 screenPosition = mainCamera.WorldToScreenPoint(transform.position);
        if (screenPosition.z <= 0f)
        {
            return;
        }

        if (screenPosition.x < 0f || screenPosition.x > Screen.width || screenPosition.y < 0f || screenPosition.y > Screen.height) return;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            font = FinalProject.Gym.Core.ChineseFontProvider.SourceFont,
            fontSize = Mathf.Max(1, labelFontSize),
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            normal = { textColor = Color.white }
        };

        string status = manager.IsCompleted(equipmentId)
            ? " (已完成)"
            : string.Empty;
        GUIContent label = new GUIContent(displayName + status);
        Vector2 textSize = style.CalcSize(label);
        float labelWidth = Mathf.Min(Mathf.Max(200f, textSize.x + 16f), Mathf.Max(1f, Screen.width - 16f));
        float labelHeight = Mathf.Min(Mathf.Max(28f, style.CalcHeight(label, labelWidth) + 8f), Mathf.Max(1f, Screen.height - 16f));
        Rect labelRect = new Rect(Mathf.Clamp(screenPosition.x - labelWidth * 0.5f, 8f, Mathf.Max(8f, Screen.width - labelWidth - 8f)),
            Mathf.Clamp(Screen.height - screenPosition.y - 14f - labelHeight, 8f, Mathf.Max(8f, Screen.height - labelHeight - 8f)),
            labelWidth, labelHeight);
        if (core != null && core.UI != null && core.UI.OccludesScreenRect(labelRect)) return;
        GUI.Label(labelRect, label, style);
    }
}
