using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
internal static class PlayModeStartScene
{
    static PlayModeStartScene()
    {
        EditorApplication.delayCall += SetStartScene;
    }

    private static void SetStartScene()
    {
        var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/StartMenu.unity");
        if (menu != null)
            EditorSceneManager.playModeStartScene = menu;
    }
}
