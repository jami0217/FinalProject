using UnityEngine;

public class GymEquipmentInteractable : MonoBehaviour
{
    public string equipmentId;
    public string displayName;
    [TextArea] public string description;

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

        float labelWidth = Mathf.Min(200f, Mathf.Max(1f, Screen.width - 16f));
        Rect labelRect = new Rect(Mathf.Clamp(screenPosition.x - labelWidth * 0.5f, 8f, Mathf.Max(8f, Screen.width - labelWidth - 8f)),
            Mathf.Clamp(Screen.height - screenPosition.y - 42f, 8f, Mathf.Max(8f, Screen.height - 36f)), labelWidth, 28f);
        if (core != null && core.UI != null && core.UI.OccludesScreenRect(labelRect)) return;
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            font = FinalProject.Gym.Core.ChineseFontProvider.SourceFont,
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        string status = manager.IsCompleted(equipmentId)
            ? " (已完成)"
            : string.Empty;
        GUI.Label(labelRect, displayName + status, style);
    }
}
