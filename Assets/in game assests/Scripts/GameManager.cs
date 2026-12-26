using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Put on an empty object called GameManager in every level scene.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public TMPro.TMP_Text starText;    // UI text that shows the star count

    private readonly List<Collectable> stars = new List<Collectable>();

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // Save every star now, while they are all active (inactive objects can't be found later)
        foreach (Collectable c in FindObjectsByType<Collectable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.kind == Collectable.Kind.Star)
                stars.Add(c);
        }

        RefreshText();
    }

    // Count = how many stars are switched off right now
    public void RefreshText()
    {
        if (starText == null) return;

        int collected = 0;
        foreach (Collectable s in stars)
        {
            if (!s.gameObject.activeSelf)
                collected++;
        }

        starText.text = "Stars: " + collected + " / " + stars.Count;
    }

    // Switch all stars back on. Called when the egg respawns.
    public void ResetStars()
    {
        foreach (Collectable s in stars)
            s.gameObject.SetActive(true);

        RefreshText();
    }

    // Called by the Goal. Levels load in Build Settings order. After the last one, it goes back to the first.
    public void NextLevel()
    {
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next >= SceneManager.sceneCountInBuildSettings)
            next = 0;

        SceneManager.LoadScene(next);
    }
}