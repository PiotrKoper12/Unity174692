using UnityEditor;
using UnityEditor.SceneManagement;

// Play w edytorze zawsze zaczyna od ekranu głównego (scena Menu), niezależnie od otwartej sceny.
// W zbudowanej grze Menu i tak jest pierwszą sceną w Build Settings.
[InitializeOnLoad]
static class StartZMenu
{
    const string Scena = "Assets/Sceny/Menu.unity";

    static StartZMenu()
    {
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Scena);
    }
}
