using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class HomeManager : MonoBehaviour
{
    [Header("UI Text Elements")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI bestTimeText;
    public TextMeshProUGUI playsText;

    void Start()
    {
        // Load saved stats using PlayerPrefs
        float totalScore = PlayerPrefs.GetFloat("TotalScore", 0f);
        float bestTime = PlayerPrefs.GetFloat("BestTime", 0f);
        int totalPlays = PlayerPrefs.GetInt("TotalPlays", 0);

        // Update the UI text to display the loaded stats
        scoreText.text = "Total accumulated score time: " + Mathf.Round(totalScore).ToString();
        bestTimeText.text = "Best run time: " + Mathf.Round(bestTime).ToString();
        playsText.text = "Number of game plays: " + totalPlays.ToString();
    }

    // Function linked to the Play Button
    public void PlayGame()
    {
        SceneManager.LoadScene("Game scene");
    }

    // Function linked to the Settings Button
    public void OpenSettings()
    {
        SceneManager.LoadScene("Settings scene");
    }
}