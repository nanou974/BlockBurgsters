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
            // Si le code change pendant qu'on joue (mise à jour récupérée par Claude),
            // Unity attend la fin de la partie pour recompiler au lieu de casser le jeu en cours.
            // 1 = « Recompile After Finished Playing » (Preferences > General > Script Changes While Playing).
            EditorPrefs.SetInt("ScriptCompilationDuringPlay", 1);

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

        [MenuItem("BlockBurgsters/Effacer la sauvegarde (argent, armes, garage)", priority = 20)]
        public static void EraseSave()
        {
            BlockBurgsters.SaveGame.Erase();
            EditorUtility.DisplayDialog("BlockBurgsters", "Sauvegarde effacée : tu repars avec $" + BlockBurgsters.SaveGame.StartMoney + ", sans arme et avec un garage vide.", "OK");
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
