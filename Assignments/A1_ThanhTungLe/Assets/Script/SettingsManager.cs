using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI; // Required for controlling standard UI elements like Scrollbars

public class SettingsManager : MonoBehaviour
{
    [Header("UI Elements")]
    public Scrollbar soundFXScrollbar;
    public Scrollbar bgMusicScrollbar;

    // This method wipes saved data and resets the sliders
    public void ResetStats()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();


        if (soundFXScrollbar != null)
        {
            soundFXScrollbar.value = 0.5f;
        }
        
        if (bgMusicScrollbar != null)
        {
            bgMusicScrollbar.value = 0.5f;
        }
    }

    // This method loads the Home scene
    public void GoBack()
    {
        SceneManager.LoadScene("Home scene");
    }
}