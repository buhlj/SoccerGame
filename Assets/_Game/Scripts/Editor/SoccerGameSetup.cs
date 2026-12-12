using System.IO;
using SoccerGame.Gameplay;
using SoccerGame.Match;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SoccerGame.EditorTools
{
    /// <summary>
    /// Menuen "SoccerGame" i Unity. Gør opsætningen med ét klik, så man ikke skal finde rundt i indstillinger.
    /// </summary>
    public static class SoccerGameSetup
    {
        const string ScenePath = "Assets/_Game/Scenes/Prototype.unity";
        const string MatchScenePath = "Assets/_Game/Scenes/Match.unity";

        [MenuItem("SoccerGame/1. Indstil projektet til Android")]
        public static void ConfigureAndroid()
        {
            PlayerSettings.productName = "SoccerGame";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.soccergame.prototype");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            EditorUtility.DisplayDialog("SoccerGame",
                "Android-indstillinger er sat: liggende skærm, IL2CPP og ARM64.\n\n" +
                "Husk at skifte platform til Android under File > Build Profiles.", "OK");
        }

        [MenuItem("SoccerGame/2. Opret prototype-scene")]
        public static void CreatePrototypeScene()
        {
            if (CreateScene<PenaltyPrototype>(ScenePath, "PenaltyPrototype"))
                EditorUtility.DisplayDialog("SoccerGame", "Prototype-scenen er oprettet. Tryk på Play for at prøve den.", "OK");
        }

        [MenuItem("SoccerGame/3. Opret kamp-scene")]
        public static void CreateMatchScene()
        {
            if (CreateScene<MatchSession>(MatchScenePath, "MatchSession"))
                EditorUtility.DisplayDialog("SoccerGame", "Kamp-scenen er oprettet. Tryk på Play, og vælg en position.", "OK");
        }

        /// <summary>Laver en scene med ét objekt, der har komponenten T, og lægger den først i build-listen.</summary>
        static bool CreateScene<T>(string path, string objectName) where T : Component
        {
            if (File.Exists(path) &&
                !EditorUtility.DisplayDialog("SoccerGame", "Scenen findes allerede. Vil du lave den om?", "Ja", "Nej"))
                return false;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject(objectName).AddComponent<T>();
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.Refresh();

            // Læg scenen først i build-listen, så den starter på telefonen.
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(path, true) };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != path) scenes.Add(new EditorBuildSettingsScene(s.path, false));
            EditorBuildSettings.scenes = scenes.ToArray();
            return true;
        }
    }
}
