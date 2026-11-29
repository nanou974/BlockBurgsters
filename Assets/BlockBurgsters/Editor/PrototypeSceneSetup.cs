using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlockBurgsters.EditorTools
{
    /// <summary>
    /// Crée automatiquement la scène du prototype la première fois que le projet s'ouvre,
    /// et ajoute le menu « BlockBurgsters » en haut de l'éditeur.
    /// </summary>
    [InitializeOnLoad]
    public static class PrototypeSceneSetup
    {
        const string ScenePath = "Assets/BlockBurgsters/Scenes/Prototype.unity";

        static PrototypeSceneSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode)
                    CreateAndOpenScene();
            };
        }

        [MenuItem("BlockBurgsters/Ouvrir la scène du prototype", priority = 0)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { CreateAndOpenScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("BlockBurgsters/Recréer la scène du prototype", priority = 1)]
        public static void CreateAndOpenScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var go = new GameObject("Prototype (lance tout au Play)");
            go.AddComponent<PrototypeBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            Debug.Log("BlockBurgsters : scène du prototype prête. Appuie sur Play !");
        }

        static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == ScenePath)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
