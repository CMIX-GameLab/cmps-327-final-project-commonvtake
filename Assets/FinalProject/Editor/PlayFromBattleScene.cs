#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

// Editor-only setup (no menus):
//  - Pressing Play always starts the game from the title screen (MainMenu), whichever scene is open.
//    When you stop, Unity returns to the scene you had open.
//  - Keeps MainMenu (first), Overworld and Battle in the build's scene list so loading between them works.
// To test another scene directly, change StartScene below (Overworld or Battle).
[InitializeOnLoad]
public static class PlayModeStartup
{
    enum Start { MainMenu, Overworld, Battle }
    const Start StartScene = Start.MainMenu;

    // GUIDs from the .unity.meta files, so this keeps working if the scenes are moved or renamed.
    const string MainMenuSceneGuid = "ee3f2c146c1a8511f20ce206cd761ccf";
    const string OverworldSceneGuid = "acf1dce8b24967ac7527a25f11f34983";
    const string BattleSceneGuid = "b029508bf7889b2b154fc28724dbaefd";

    static PlayModeStartup()
    {
        EditorApplication.delayCall += Apply;
    }

    static void Apply()
    {
        string menu = AssetDatabase.GUIDToAssetPath(MainMenuSceneGuid);
        string overworld = AssetDatabase.GUIDToAssetPath(OverworldSceneGuid);
        string battle = AssetDatabase.GUIDToAssetPath(BattleSceneGuid);

        string start = StartScene == Start.MainMenu ? menu : StartScene == Start.Overworld ? overworld : battle;
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(start) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(start);

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        if (!string.IsNullOrEmpty(menu)) scenes.Add(new EditorBuildSettingsScene(menu, true));
        if (!string.IsNullOrEmpty(overworld)) scenes.Add(new EditorBuildSettingsScene(overworld, true));
        if (!string.IsNullOrEmpty(battle)) scenes.Add(new EditorBuildSettingsScene(battle, true));
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (s.path == menu || s.path == overworld || s.path == battle || !File.Exists(s.path)) continue;
            scenes.Add(s);
        }

        bool changed = scenes.Count != EditorBuildSettings.scenes.Length;
        for (int i = 0; !changed && i < scenes.Count; i++)
            changed = scenes[i].path != EditorBuildSettings.scenes[i].path || scenes[i].enabled != EditorBuildSettings.scenes[i].enabled;
        if (changed) EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
