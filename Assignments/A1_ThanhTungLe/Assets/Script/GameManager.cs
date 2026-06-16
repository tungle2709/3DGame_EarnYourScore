using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public float timeRemaining = 60f;
    public TextMeshProUGUI timerText;
    
    [Header("Finish Screen UI")]
    public GameObject finishPanel; // The pop-up background
    public TextMeshProUGUI finalScoreText; // The text showing your score on the pop-up

    private bool isGameActive = true;

    void Start()
    {
        // Ensure the panel is off when the game starts
        if (finishPanel != null)
        {
            finishPanel.SetActive(false);
        }
    }

    void Update()
    {
        if (!isGameActive) return;

        timeRemaining -= Time.deltaTime;
        timerText.text = "Time: " + Mathf.Round(timeRemaining).ToString();

        if (timeRemaining < 0)
        {
            timerText.color = Color.red; 
        }
    }

    public void ReachFinishLine()
    {
        if (!isGameActive) return; 
        isGameActive = false;
        
        float finalScore = Mathf.Round(timeRemaining);
        
        // --- NEW: Trigger the UI Panel ---
        if (finishPanel != null)
        {
            finishPanel.SetActive(true); // Turn on the pop-up
            finalScoreText.text = "Final Time Score: " + finalScore + " seconds"; // Update the text
        }
        
        // Save Stats
        float currentTotal = PlayerPrefs.GetFloat("TotalScore", 0f);
        PlayerPrefs.SetFloat("TotalScore", currentTotal + finalScore);
        
        float currentBest = PlayerPrefs.GetFloat("BestTime", 0f);
        if (finalScore > currentBest)
        {
            PlayerPrefs.SetFloat("BestTime", finalScore);
        }
        
        int totalPlays = PlayerPrefs.GetInt("TotalPlays", 0);
        PlayerPrefs.SetInt("TotalPlays", totalPlays + 1);
        
        PlayerPrefs.Save(); 

        StartCoroutine(TransitionToHome());
    }

    IEnumerator TransitionToHome()
    {
        yield return new WaitForSeconds(5);
        SceneManager.LoadScene("Home scene");
    }
}