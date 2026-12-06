using System.IO;
using SoccerGame.Gameplay;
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
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("SoccerGame", "Scenen findes allerede. Vil du lave den om?", "Ja", "Nej"))
                return;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("PenaltyPrototype").AddComponent<PenaltyPrototype>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            // Læg scenen først i build-listen, så den starter på telefonen.
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != ScenePath) scenes.Add(new EditorBuildSettingsScene(s.path, false));
            EditorBuildSettings.scenes = scenes.ToArray();

            EditorUtility.DisplayDialog("SoccerGame", "Prototype-scenen er oprettet. Tryk på Play for at prøve den.", "OK");
        }
    }
}
