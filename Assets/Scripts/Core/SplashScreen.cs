using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class SplashScreen : MonoBehaviour
{
    [SerializeField] private CanvasGroup splashCanvasGroup;
    [SerializeField] private TMP_Text tapText;
    [SerializeField] private float transitionDuration = 1f;
    [SerializeField] private float tapTextPulseDuration = 1f;
    [SerializeField] private GameObject gameCanvas;  // The main game UI to enable after splash
    [SerializeField] private Image fadeOverlay;  // Black image for fade to black
    
    private bool canTap = false;
    private bool hasStarted = false;

    private void Awake()
    {
        // Create fade overlay if it doesn't exist
        if (fadeOverlay == null)
        {
            GameObject overlayObj = new GameObject("FadeOverlay");
            overlayObj.transform.SetParent(transform, false);
            fadeOverlay = overlayObj.AddComponent<Image>();
            fadeOverlay.color = Color.black;
            fadeOverlay.raycastTarget = false;
            
            // Make it cover the entire screen
            RectTransform rt = fadeOverlay.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            
            // Ensure it's at the top of the hierarchy
            overlayObj.transform.SetAsLastSibling();
        }
    }

    private void Start()
    {
        // Check for required components
        if (tapText == null)
        {
            Debug.LogError("SplashScreen: Tap Text reference is missing!");
            return;
        }

        if (gameCanvas == null)
        {
            Debug.LogError("SplashScreen: Game Canvas reference is missing!");
            return;
        }

        // Ensure game canvas is disabled
        gameCanvas.SetActive(false);
            
        // Start with everything visible
        if (splashCanvasGroup != null)
            splashCanvasGroup.alpha = 1;
            
        fadeOverlay.color = new Color(0, 0, 0, 0);  // Start fully transparent
            
        // Enable tapping and start text pulse
        canTap = true;
        StartCoroutine(PulseTapText());
    }

    private void Update()
    {
        if (canTap && !hasStarted && (Input.GetMouseButtonDown(0) || Input.touchCount > 0))
        {
            hasStarted = true;
            StartCoroutine(StartGame());
        }
    }

    private IEnumerator PulseTapText()
    {
        while (canTap)
        {
            // Pulse the text
            float elapsed = 0;
            while (elapsed < tapTextPulseDuration / 2)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(1f, 0.2f, elapsed / (tapTextPulseDuration / 2));
                tapText.alpha = alpha;
                yield return null;
            }
            
            elapsed = 0;
            while (elapsed < tapTextPulseDuration / 2)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(0.2f, 1f, elapsed / (tapTextPulseDuration / 2));
                tapText.alpha = alpha;
                yield return null;
            }
        }
    }

    private IEnumerator StartGame()
    {
        canTap = false;
        
        // Fade to black
        float elapsed = 0;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / transitionDuration;
            fadeOverlay.color = new Color(0, 0, 0, progress);  // Fade to black
            yield return null;
        }
        
        // Once fully black, switch canvases and start the game
        if (gameCanvas != null)
        {
            gameCanvas.SetActive(true);
            // Start the game timer
            GameBoard gameBoard = FindObjectOfType<GameBoard>();
            if (gameBoard != null)
            {
                gameBoard.StartTimer();
            }
        }
            
        gameObject.SetActive(false);
    }
} 