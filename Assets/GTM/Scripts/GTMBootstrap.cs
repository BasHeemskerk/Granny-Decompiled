using UnityEngine;
using UnityEngine.SceneManagement;

namespace GTM
{
    // hooks the character stage into the menu and the avatar into the game scenes
    public static class GTMBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded += OnLoaded;
            OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

            GameObject keys = new GameObject("GTM Keys");
            keys.AddComponent<GTMKeys>();
            Object.DontDestroyOnLoad(keys);
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Menu")
            {
                GTMCharacterStage.Open();
            }
            else if (scene.name == "Scene" || scene.name == "ForestScene")
            {
                SpawnPlayerAvatar();
            }
        }

        static void SpawnPlayerAvatar()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            GTMAvatar avatar = GTMAvatar.Create(GTMCharacters.SelectedId, 1f);
            if (avatar == null)
            {
                return;
            }
            GTMHandTracker hands = GTMHandTracker.Create(cam.transform);
            avatar.headTarget = cam.transform;
            avatar.leftTarget = hands.left;
            avatar.rightTarget = hands.right;
            avatar.SetHeadVisible(false);
            if (GTMInput.VRActive)
            {
                GTMLocomotion.Attach(cam, hands.left, hands.right);
            }
        }
    }

    public class GTMKeys : MonoBehaviour
    {
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.C) && SceneManager.GetActiveScene().name == "Menu")
            {
                GTMCharacterStage.Open();
            }
        }
    }
}
