using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UtilityButton : MonoBehaviour, IPointerUpHandler, IPointerDownHandler
{
    public enum ButtonType
    {
        Undo,
        Restart
    }

    [SerializeField] private ButtonType buttonType;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite pressedSprite;
    private Button button;
    private GameBoard gameBoard;
    private Image buttonImage;

    private void OnValidate()
    {
        // This ensures the sprite is set in the editor
        if (normalSprite != null)
        {
            var image = GetComponent<Image>();
            if (image != null)
            {
                image.sprite = normalSprite;
            }
        }
    }

    private void Awake()
    {
        // Ensure we have a Button component
        button = GetComponent<Button>();
        if (button == null)
        {
            button = gameObject.AddComponent<Button>();
            Debug.Log($"Added Button component to {gameObject.name}");
        }

        // Ensure we have an Image component
        buttonImage = GetComponent<Image>();
        if (buttonImage == null)
        {
            buttonImage = gameObject.AddComponent<Image>();
            Debug.Log($"Added Image component to {gameObject.name}");
        }

        // Setup button immediately
        SetupButton();
    }

    private void Start()
    {
        // Find GameBoard in Start to ensure it exists
        gameBoard = FindObjectOfType<GameBoard>();
        if (gameBoard == null)
        {
            Debug.LogError($"UtilityButton: Could not find GameBoard! Button type: {buttonType}");
        }
    }

    private void SetupButton()
    {
        if (button != null)
        {
            // Clear existing listeners to prevent duplicates
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnButtonClick);
            
            // Set initial sprite
            if (buttonImage != null && normalSprite != null)
            {
                buttonImage.sprite = normalSprite;
            }

            Debug.Log($"Button {gameObject.name} setup completed with type: {buttonType}");
        }
        else
        {
            Debug.LogError($"Failed to setup button on {gameObject.name}");
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (buttonImage != null && pressedSprite != null)
        {
            buttonImage.sprite = pressedSprite;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (buttonImage != null && normalSprite != null)
        {
            buttonImage.sprite = normalSprite;
        }
    }

    private void OnButtonClick()
    {
        Debug.Log($"UtilityButton: {buttonType} clicked");
        
        if (gameBoard == null)
        {
            gameBoard = FindObjectOfType<GameBoard>();
            if (gameBoard == null)
            {
                Debug.LogError($"UtilityButton: GameBoard reference is missing! Button type: {buttonType}");
                return;
            }
        }

        switch (buttonType)
        {
            case ButtonType.Undo:
                gameBoard.UndoLastMove();
                break;
            case ButtonType.Restart:
                gameBoard.RestartGame();
                break;
        }
    }
} 