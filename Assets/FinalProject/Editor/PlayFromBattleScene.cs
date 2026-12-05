#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

// Editor-only: pressing Play always starts the Battle scene, no matter which
// scene is open. When you stop, Unity returns to the scene you had open.
// Delete this file to go back to normal Unity behaviour.
[InitializeOnLoad]
public static class PlayFromBattleScene
{
    // GUID of Battle.unity (from Battle.unity.meta), so this keeps working if you move or rename the scene.
    const string BattleSceneGuid = "b029508bf7889b2b154fc28724dbaefd";

    static PlayFromBattleScene()
    {
        EditorApplication.delayCall += Apply;
    }

    static void Apply()
    {
        string path = AssetDatabase.GUIDToAssetPath(BattleSceneGuid);
        SceneAsset scene = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        EditorSceneManager.playModeStartScene = scene;
    }
}
#endif
