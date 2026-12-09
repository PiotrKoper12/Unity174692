using UnityEditor;
using UnityEditor.SceneManagement;

// Play w edytorze uruchamia aktualnie otwartą scenę (np. Rozgrywka.unity od razu na planszy!).
[InitializeOnLoad]
static class StartZMenu
{
    static StartZMenu()
    {
        EditorSceneManager.playModeStartScene = null;
    }
}
