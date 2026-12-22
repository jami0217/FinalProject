using System.Collections;
using FinalProject.Gym.NPC;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    // Authored only on gym's existing core. Does not change shared prefabs, floor layers, UI or physics.
    [DisallowMultipleComponent]
    public sealed class GymDepthSortingSetup : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private SpriteRenderer playerFootVisual;
        [SerializeField] private GameObject roomArtwork;
        [SerializeField] private GameObject[] additionalProps = new GameObject[0];

        private IEnumerator Start()
        {
            if (player != null) GymDepthSort2D.Configure(player.gameObject, playerFootVisual);
            if (roomArtwork != null)
                foreach (Transform prop in roomArtwork.transform)
                {
                    // Each existing direct child is a complete prop; any of its sprite parts stay together.
                    // floor-layer mats and the merged room/floor image remain outside depth sorting.
                    bool hasWorldArt = false;
                    foreach (SpriteRenderer sprite in prop.GetComponentsInChildren<SpriteRenderer>(true))
                        if (sprite.sortingLayerName == "playarea" && sprite.enabled && sprite.sprite != null)
                        { hasWorldArt = true; break; }
                    if (hasWorldArt) GymDepthSort2D.Configure(prop.gameObject);
                }
            foreach (GameObject prop in additionalProps)
                if (prop != null) GymDepthSort2D.Configure(prop);

            // The existing spawner creates all five NPCs in Start, after the scene's authored objects load.
            yield return null;
            foreach (NPCWander2D npc in FindObjectsByType<NPCWander2D>(FindObjectsSortMode.None))
                if (npc.gameObject.scene == gameObject.scene) GymDepthSort2D.Configure(npc.gameObject);
        }
    }
}
