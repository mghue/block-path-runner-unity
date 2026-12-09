using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlockPathRunner.EditorTools
{
    public static class SceneBuilder
    {
        [MenuItem("Block Path Runner/Create Play Scene")]
        public static void CreatePlayScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("Block Path Runner");
            game.AddComponent<BuildGameManager>();
            EditorSceneManager.SaveScene(scene, "Assets/BlockPathRunner.unity");
            AssetDatabase.Refresh();
            Debug.Log("Created Assets/BlockPathRunner.unity");
        }
    }
}
