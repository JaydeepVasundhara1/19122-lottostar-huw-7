using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int CurrentScore { get; private set; }
    public int CurrentLevel { get; set; } = 1;
    
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            transform.parent = null;
            DontDestroyOnLoad(gameObject);
            gameObject.name = "GameManager (Persistent)";
            StartGame();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void StartGame()
    {
        CurrentLevel = 1;
        CurrentScore = 0;
    }

    public void AddScore(int points)
    {
        CurrentScore += points;
        Debug.Log($"Added {points} points. Total score: {CurrentScore}");
    }

    public void ResetScore()
    {
        CurrentScore = 0;
    }
} 