using System.Collections.Generic;
using System.IO;
using SoccerGame.Career;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SoccerGame.EditorTools
{
    /// <summary>
    /// Menupunkt til karrierens intro, hvor man laver sin egen spiller.
    /// Ligger i sin egen fil, så den ikke rører SoccerGameSetup.cs.
    /// </summary>
    public static class CareerSetup
    {
        const string ScenePath = "Assets/_Game/Scenes/PlayerCreator.unity";

        [MenuItem("SoccerGame/4. Opret spiller-intro-scene")]
        public static void CreatePlayerCreatorScene()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("SoccerGame", "Spiller-intro-scenen findes allerede. Vil du lave den om?", "Ja", "Nej"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("PlayerCreator").AddComponent<PlayerCreator>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            // Læg introen først i build-listen, så den starter på telefonen. De andre scener bliver i listen.
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != ScenePath) scenes.Add(s);
            EditorBuildSettings.scenes = scenes.ToArray();

            EditorUtility.DisplayDialog("SoccerGame",
                "Spiller-intro-scenen er oprettet og ligger først i build-listen. Tryk på Play for at lave din spiller.", "OK");
        }

        [MenuItem("SoccerGame/Slet gemt spiller (test)")]
        public static void DeleteSavedPlayer()
        {
            PlayerProfile.Delete();
            EditorUtility.DisplayDialog("SoccerGame", "Den gemte spiller er slettet. Næste gang starter introen forfra.", "OK");
        }
    }
}
