#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

// Editor-only setup (no menus):
//  - Pressing Play always starts the game from the title screen (MainMenu), whichever scene is open.
//    When you stop, Unity returns to the scene you had open.
//  - Keeps MainMenu (first), Intro, Catacombs and Battle in the build's scene list so loading between them works.
//  - If the editor has the old Tiny Swords Overworld scene open, it opens the
//    Catacombs scene instead and points the Scene view at the entrance, so the Scene/Game tabs show the current game.
//    Any other scene you open yourself is left alone.
// To test another scene directly, change StartScene below.
[InitializeOnLoad]
public static class PlayModeStartup
{
    enum Start { MainMenu, Intro, Catacombs, Battle }
    const Start StartScene = Start.MainMenu;

    // GUIDs from the .unity.meta files, so this keeps working if the scenes are moved or renamed.
    const string MainMenuSceneGuid = "ee3f2c146c1a8511f20ce206cd761ccf";
    const string IntroSceneGuid = "9bdb9b3ab60d2220d2c8b5ad9b0f3540";
    const string CatacombsSceneGuid = "0edca3100f2b097758757a2164b0e2d2";
    const string BattleSceneGuid = "b029508bf7889b2b154fc28724dbaefd";
    const string OldOverworldSceneGuid = "acf1dce8b24967ac7527a25f11f34983"; // the old Tiny Swords field (no longer used)

    static PlayModeStartup()
    {
        EditorApplication.delayCall += Apply;
        EditorApplication.delayCall += OpenCurrentSceneIfOutdated;
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += OpenCurrentSceneIfOutdated;
        };
    }

    // Swap the old field scene for the Catacombs scene in the editor.
    static void OpenCurrentSceneIfOutdated()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        string old = AssetDatabase.GUIDToAssetPath(OldOverworldSceneGuid);
        string catacombs = AssetDatabase.GUIDToAssetPath(CatacombsSceneGuid);
        if (string.IsNullOrEmpty(catacombs)) return;

        UnityEngine.SceneManagement.Scene active = EditorSceneManager.GetActiveScene();
        bool isOld = !string.IsNullOrEmpty(old) && active.path == old;
        if (!isOld) return;
        if (active.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EditorSceneManager.OpenScene(catacombs, OpenSceneMode.Single);

        SceneView view = SceneView.lastActiveSceneView;
        if (view == null && SceneView.sceneViews.Count > 0) view = (SceneView)SceneView.sceneViews[0];
        if (view != null)
        {
            view.in2DMode = true;
            view.LookAt(new UnityEngine.Vector3(12f, 6f, 0f), UnityEngine.Quaternion.identity, 9f, true, true);
            view.Repaint();
        }
        UnityEngine.Debug.Log("[Will of Fire] Opened the Catacombs scene (the old Overworld scene is no longer used and can be deleted).");
    }

    static void Apply()
    {
        string[] paths =
        {
            AssetDatabase.GUIDToAssetPath(MainMenuSceneGuid),
            AssetDatabase.GUIDToAssetPath(IntroSceneGuid),
            AssetDatabase.GUIDToAssetPath(CatacombsSceneGuid),
            AssetDatabase.GUIDToAssetPath(BattleSceneGuid),
        };
        string old = AssetDatabase.GUIDToAssetPath(OldOverworldSceneGuid);

        string start = paths[(int)StartScene];
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(start) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(start);

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        foreach (string p in paths)
            if (!string.IsNullOrEmpty(p)) scenes.Add(new EditorBuildSettingsScene(p, true));
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (System.Array.IndexOf(paths, s.path) >= 0 || s.path == old || !File.Exists(s.path)) continue;
            scenes.Add(s);
        }

        bool changed = scenes.Count != EditorBuildSettings.scenes.Length;
        for (int i = 0; !changed && i < scenes.Count; i++)
            changed = scenes[i].path != EditorBuildSettings.scenes[i].path || scenes[i].enabled != EditorBuildSettings.scenes[i].enabled;
        if (changed) EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
