using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

namespace Core.Visual
{
    public class CellVisual : MonoBehaviour
    {
        private TMP_Text valueText;
        private GameCell cell;
        private Button button;
        public Image background;
        public ParticleSystem destroyEffect;
        private int currentSpriteIndex = -1;
        private static Sprite[] lottoSprites;

        private void Awake()
        {
            // Load sprites if not loaded
            if (lottoSprites == null || lottoSprites.Length == 0)
            {
                lottoSprites = new Sprite[30];
                for (int i = 1; i <= 30; i++)
                {
                    lottoSprites[i-1] = Resources.Load<Sprite>($"Lotto Balls Assets/lotto balls/{i}");
                }
            }

            valueText = GetComponentInChildren<TMP_Text>();
            if (GetComponent<Button>() == null)
            {
                button = gameObject.AddComponent<Button>();
                button.onClick.AddListener(OnCellClicked);
            }
            background = GetComponent<Image>();

            // Add CanvasGroup if missing
            if (GetComponent<CanvasGroup>() == null)
            {
                gameObject.AddComponent<CanvasGroup>();
            }
        }

        private void SetRandomSprite(bool excludeCurrent = true)
        {
            if (background == null || lottoSprites == null) return;

            int newIndex;
            do
            {
                newIndex = Random.Range(0, lottoSprites.Length);
            } while (excludeCurrent && newIndex == currentSpriteIndex);

            currentSpriteIndex = newIndex;
            background.sprite = lottoSprites[currentSpriteIndex];
        }

        public void Initialize(GameCell newCell)
        {
            cell = newCell;
            
            // Reset selection state
            if (cell != null)
            {
                cell.isSelected = false;
            }
            
            button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(OnCellClicked);
            }
            
            valueText = GetComponentInChildren<TMP_Text>();
            if (valueText != null)
            {
                UpdateCellValue(cell.Value, cell.CellType);
            }
            
            ResetVisualColor();
        }

        private void OnCellClicked()
        {
            GameBoard gameBoard = FindObjectOfType<GameBoard>();
            if (gameBoard == null) return;

            Vector2 clickPosition = Input.mousePosition;
            if (Input.touchCount > 0)
            {
                clickPosition = Input.GetTouch(0).position;
            }

            if (cell.isSelected)
            {
                gameBoard.ShowFeedbackMessage("Cell already selected!", 2f, clickPosition);
                return;  // Prevent selecting already selected cells
            }
            
            if (gameBoard.SelectCell(cell))
            {
                cell.isSelected = true;
                if (background != null)
                {
                    // Instead of changing color, we'll make it brighter and larger
                    background.color = Color.white;
                    transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
                }
            }
        }

        private void UpdateVisual()
        {
            if (valueText != null && cell != null)
            {
                valueText.text = cell.Value.ToString();
            }
        }

        public GameCell GetCell()
        {
            return cell;
        }

        public void ResetVisualColor()
        {
            if (background != null)
            {
                SetRandomSprite();
                // Reset the color to white but keep the random sprite
                background.color = Color.white;
            }
            else
            {
                Debug.LogWarning($"Cell {gameObject.name} missing background component");
            }
        }

        public void ResetVisualState()
        {
            if (background != null)
            {
                // Only reset color and scale, don't change sprite
                background.color = Color.white;
                transform.localScale = Vector3.one;  // Reset scale back to 1
            }
            else
            {
                Debug.LogWarning($"Cell {gameObject.name} missing background component");
            }
        }

        public void PlayDestroyAnimation()
        {
            StartCoroutine(FadeOutAndDestroy());
        }

        private IEnumerator FadeOutAndDestroy()
        {
            //Debug.Log($"Starting FadeOutAndDestroy for {gameObject.name}");
            
            CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                Debug.LogWarning($"CanvasGroup missing on {gameObject.name}, adding it now");
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            float duration = 0.3f;
            float elapsed = 0;

            while (elapsed < duration)
            {
                if (canvasGroup == null)
                {
                    Debug.LogError($"CanvasGroup became null during fade on {gameObject.name}");
                    yield break;
                }

                elapsed += Time.deltaTime;
                canvasGroup.alpha = 1 - (elapsed / duration);
                yield return null;
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0;
            }
            
            //Debug.Log($"Finished FadeOutAndDestroy for {gameObject.name}");
        }

        public void UpdateCellValue(int value, GameBoard.CellType type)
        {
            if (valueText != null)
            {
                valueText.text = value.ToString();
            }
            
            // Update the cell's value but not its type
            if (cell != null)
            {
                cell.Value = value;
            }
        }

        public IEnumerator UpdateCellAnimation()
        {
            Debug.Log($"Starting UpdateCellAnimation for {gameObject.name}");
            yield return StartCoroutine(FadeOutAndDestroy());
            UpdateVisual();
            SetRandomSprite(); // Set new random sprite after fade out
            yield return StartCoroutine(FadeIn());
        }

        private IEnumerator FadeIn()
        {
            CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                Debug.LogWarning($"CanvasGroup missing on {gameObject.name}, adding it now");
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            float duration = 0.3f;
            float elapsed = 0;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = elapsed / duration;
                yield return null;
            }

            canvasGroup.alpha = 1;
        }
    }
}
