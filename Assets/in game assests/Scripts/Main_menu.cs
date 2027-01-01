using UnityEngine;
using UnityEngine.SceneManagement;

// Put on an empty object called MainMenu in the MainMenu scene.
public class MainMenu : MonoBehaviour
{
    // Level buttons: OnClick -> MainMenu -> LoadLevel, and type 1, 2 or 3 in the number box.
    // The number is the scene's position in Build Profiles (MainMenu = 0, Level 1 = 1, ...).
    public void LoadLevel(int buildIndex)
    {
        SceneManager.LoadScene(buildIndex);
    }

    // Quit button: OnClick -> MainMenu -> Quit. Closes the app on the phone (does nothing in the editor).
    public void Quit()
    {
        Application.Quit();
    }
}