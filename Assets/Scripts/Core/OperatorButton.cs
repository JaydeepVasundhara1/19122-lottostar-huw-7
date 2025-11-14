using UnityEngine;
using UnityEngine.UI;

public class OperatorButton : MonoBehaviour
{
    [SerializeField] private GameBoard.MathOperation operationType;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite pressedSprite;
    private Button button;
    private GameBoard gameBoard;
    private Image buttonImage;

    private void Awake()
    {
        button = GetComponent<Button>();
        gameBoard = FindObjectOfType<GameBoard>();
        buttonImage = GetComponent<Image>();

        if (button != null && gameBoard != null)
        {
            button.onClick.AddListener(OnOperatorClick);
            
            // Setup button sprite transition
            if (buttonImage != null && normalSprite != null && pressedSprite != null)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                SpriteState spriteState = new SpriteState
                {
                    pressedSprite = pressedSprite,
                    selectedSprite = pressedSprite,
                    highlightedSprite = normalSprite,
                    disabledSprite = normalSprite
                };
                button.spriteState = spriteState;
                buttonImage.sprite = normalSprite;
            }
        }
    }

    private void OnOperatorClick()
    {
        gameBoard.SelectOperation(operationType);
    }
} 