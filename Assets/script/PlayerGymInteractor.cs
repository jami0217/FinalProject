using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerGymInteractor : MonoBehaviour
{
    public static string ReturnSceneName { get; private set; }
    public static Vector3 ReturnPosition { get; private set; }
    public static bool HasReturnPosition { get; private set; }

    private readonly HashSet<GymEquipmentInteractable> nearbyEquipment =
        new HashSet<GymEquipmentInteractable>();

    private GymEquipmentInteractable currentTarget;

    public static void ClearReturnPosition()
    {
        HasReturnPosition = false;
    }

    private void Update()
    {
        GymGameManager manager = GymGameManager.Instance;

        if (SceneManager.GetActiveScene().name != "gym")
        {
            if (manager != null)
                manager.SetInteractionPrompt(string.Empty);
            return;
        }

        if (manager == null || manager.IsMiniGameOpen)
            return;

        FinalProject.Gym.Core.GymGameBridge core =
            FinalProject.Gym.Core.GymGameBridge.Instance;

        if (manager.InteractionsBlocked ||
            (core != null && core.NPCUsesInteractionKey))
        {
            manager.SetInteractionPrompt(string.Empty);
            return;
        }

        currentTarget = FindNearestEquipment();

        manager.SetInteractionPrompt(
            currentTarget == null
                ? string.Empty
                : "按 E 開始：" + currentTarget.displayName + "訓練"
        );

        Keyboard keyboard = Keyboard.current;

        if (currentTarget == null ||
            keyboard == null ||
            !keyboard.eKey.wasPressedThisFrame)
            return;

        string equipmentName =
            (currentTarget.displayName ?? "").ToLowerInvariant();

        string equipmentId =
            (currentTarget.equipmentId ?? "").ToLowerInvariant();

        // Remember the actual gym scene and player position before the minigame replaces it.
        ReturnSceneName = SceneManager.GetActiveScene().name;
        ReturnPosition = transform.position;
        HasReturnPosition = true;

        // 啞鈴
        if (equipmentName.Contains("啞鈴") ||
            equipmentId.Contains("dumbbell") ||
            equipmentId.Contains("weightlifting"))
        {
            SceneManager.LoadScene("Weightlifting2");
            return;
        }

        // 深蹲
        if (equipmentName.Contains("深蹲") ||
            equipmentId == "squat")
        {
            SceneManager.LoadScene("Squat");
            return;
        }

        // 健身車
        if (equipmentName.Contains("健身車") ||
            equipmentName.Contains("飛輪") ||
            equipmentId.Contains("spinbike") ||
            equipmentId.Contains("spin bike"))
        {
            SceneManager.LoadScene("Spin Bike");
            return;
        }

        // 跑步機
        if (equipmentName.Contains("跑步機") ||
            equipmentId.Contains("treadmill"))
        {
            SceneManager.LoadScene("Treadmill");
            return;
        }

        // 引體向上
        if (equipmentName.Contains("引體向上") ||
            equipmentId.Contains("pullup") ||
            equipmentId.Contains("pull-up") ||
            equipmentId.Contains("pull up"))
        {
            SceneManager.LoadScene("Pull-up Balance");
            return;
        }

        ClearReturnPosition();
        manager.OpenMiniGame(
            currentTarget,
            GetComponent<Player>()
        );
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        GymEquipmentInteractable equipment =
            other.GetComponentInParent<GymEquipmentInteractable>();

        if (equipment != null)
            nearbyEquipment.Add(equipment);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        GymEquipmentInteractable equipment =
            other.GetComponentInParent<GymEquipmentInteractable>();

        if (equipment != null)
            nearbyEquipment.Remove(equipment);
    }

    private GymEquipmentInteractable FindNearestEquipment()
    {
        GymEquipmentInteractable nearest = null;
        float nearestDistance = float.PositiveInfinity;

        foreach (GymEquipmentInteractable equipment in nearbyEquipment)
        {
            if (equipment == null)
                continue;

            float distance =
                (equipment.transform.position - transform.position).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearest = equipment;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}
