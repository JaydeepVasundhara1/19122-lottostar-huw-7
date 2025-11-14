using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Core.Visual;
using TMPro;
using System.Linq;
using UnityEngine.UI;

public class GameBoard : MonoBehaviour
{
    private const int GRID_SIZE = 4;
    private GameCell[,] grid;
    private List<GameCell> selectedCells = new List<GameCell>();
    private List<MathOperation> operations = new List<MathOperation>();
    
    [SerializeField] private GameObject cellPrefab;
    [SerializeField] private Transform gridContainer;
    [SerializeField] private Transform targetSumsPanel;
    [SerializeField] private TMP_Text calculationText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private TMP_Text gameOverText;
    [SerializeField] private Slider timerSlider;
    [SerializeField] private Image timerFillImage;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text solvesText;
    [SerializeField] private TMP_Text levelTitleText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private GameObject rulesPanel;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private RectTransform feedbackPanel;
    [SerializeField] private float feedbackPadding = 20f;
    
    private float levelDuration = 120f; 
    private float currentTime;
    private int currentSolves = 0;
    private bool canSubmit = false;
    private List<int> targetSums = new List<int>();
    private const int MAX_NUMBER = 99;  // Maximum allowed number
    private Coroutine currentFeedbackCoroutine;  // To track feedback message
    private bool isTimerRunning = false;

    private int SolvesNeeded => 4 + GameManager.Instance.CurrentLevel;
    
    public enum MathOperation
    {
        None,
        Add,
        Subtract,
        Multiply,
        Divide,
        Equals
    }

    public enum CellType
    {
        Grid,
        Target
    }

    private void Start()
    {
        if (cellPrefab == null || gridContainer == null || targetSumsPanel == null || timerSlider == null)
        {
            Debug.LogError("GameBoard: Missing required references. Please check Inspector.");
            return;
        }
        
        // Pre-warm the feedback text to prevent first-time rendering issues
        if (feedbackText != null)
        {
            feedbackText.ForceMeshUpdate();
            feedbackPanel.gameObject.SetActive(false);
        }
        
        // Initialize everything but don't start the timer yet
        InitializeTimer(false);
        InitializeGrid();
        GenerateTargetSums();
        UpdateUITexts();
    }

    private void InitializeTimer(bool startRunning = true)
    {
        currentTime = levelDuration;
        timerSlider.maxValue = levelDuration;
        timerSlider.value = levelDuration;
        timerFillImage.color = Color.yellow;
        isTimerRunning = startRunning;
    }

    public void StartTimer()
    {
        isTimerRunning = true;
    }

    private void InitializeGrid()
    {
        if (grid == null)
        {
            grid = new GameCell[GRID_SIZE, GRID_SIZE];
        }
        
        // Generate a pool of numbers that ensures achievable target sums
        List<int> numberPool = GenerateNumberPool();
        
        // Create/update all cells first
        for (int x = 0; x < GRID_SIZE; x++)
        {
            for (int y = 0; y < GRID_SIZE; y++)
            {
                int index = Random.Range(0, numberPool.Count);
                int value = numberPool[index];
                numberPool.RemoveAt(index);
                
                if (grid[x, y] == null)
                {
                    grid[x, y] = new GameCell(value, GameBoard.CellType.Grid);
                    CreateCellVisual(x, y);
                }
                else
                {
                    grid[x, y].Value = value;
                    var cellVisual = FindCellVisual(grid[x, y]);
                    if (cellVisual != null)
                    {
                        cellVisual.UpdateCellValue(value, GameBoard.CellType.Grid);
                    }
                }
            }
        }
        
        // Start the sequential fade-in animation
        StartCoroutine(AnimateGridCellsSequentially());
    }

    private List<int> GenerateNumberPool()
    {
        List<int> pool = new List<int>();
        int level = GameManager.Instance.CurrentLevel;
        int minValue = 1;
        int maxValue = Mathf.Min(9 + (level * 2), MAX_NUMBER);  // Cap at MAX_NUMBER
        
        // Create a balanced distribution of numbers
        int poolSize = GRID_SIZE * GRID_SIZE;
        
        // Ensure some small numbers
        for (int i = 0; i < poolSize / 3; i++)
        {
            pool.Add(Random.Range(minValue, Mathf.Min(minValue + 5, MAX_NUMBER)));
        }
        
        // Add medium numbers
        for (int i = 0; i < poolSize / 3; i++)
        {
            pool.Add(Random.Range(minValue + 5, Mathf.Min(maxValue - 3, MAX_NUMBER)));
        }
        
        // Add larger numbers
        for (int i = pool.Count; i < poolSize; i++)
        {
            pool.Add(Random.Range(maxValue - 3, Mathf.Min(maxValue + 1, MAX_NUMBER)));
        }
        
        return pool;
    }

    private void CreateCellVisual(int x, int y)
    {
        Vector3 position = new Vector3(x, y, 0);
        GameObject cellObject = Instantiate(cellPrefab, position, Quaternion.identity, gridContainer);
        cellObject.name = $"Cell_{x}_{y}";
        
        CellVisual cellVisual = cellObject.GetComponent<CellVisual>();
        if (cellVisual != null)
        {
            cellVisual.Initialize(grid[x, y]);
        }
        else
        {
            Debug.LogError($"CellVisual component missing from cell prefab at position ({x}, {y})");
        }
    }

    // Add methods for cell selection and operation handling here
    public bool SelectCell(GameCell cell)
    {
        Vector2 clickPosition = Input.mousePosition;
        if (Input.touchCount > 0)
        {
            clickPosition = Input.GetTouch(0).position;
        }

        if (cell.CellType == CellType.Target)
        {
            ShowFeedbackMessage("Target cells cannot be selected!", 2f, clickPosition);
            return false;
        }

        // Only allow selecting a new cell if:
        // 1. This is the first number, OR
        // 2. We have an operation pending (operations.Count == selectedCells.Count)
        if (selectedCells.Count == 0 || operations.Count == selectedCells.Count)
        {
            selectedCells.Add(cell);
            UpdateCalculationDisplay();
            
            // Enable submission when we have at least 2 cells and matching number of operations
            canSubmit = selectedCells.Count >= 2 && operations.Count == selectedCells.Count - 1;
            return true;
        }
        else
        {
            ShowFeedbackMessage("Choose an operator first!", 2f, clickPosition);
            return false;
        }
    }

    public void SelectOperation(MathOperation operation)
    {
        Vector2 clickPosition = Input.mousePosition;
        if (Input.touchCount > 0)
        {
            clickPosition = Input.GetTouch(0).position;
        }

        // If it's the equals operation, treat it as submission
        if (operation == MathOperation.Equals)
        {
            // Only submit if we have a complete equation (number operator number)
            if (selectedCells.Count >= 2 && operations.Count == selectedCells.Count - 1)
            {
                SubmitCalculation();
            }
            else
            {
                ShowFeedbackMessage("Complete the equation first!", 2f, clickPosition);
            }
            return;
        }

        // Only allow operator selection if we have at least one number
        if (selectedCells.Count == 0)
        {
            ShowFeedbackMessage("Select a number first!", 2f, clickPosition);
            return;
        }

        if (selectedCells.Count > operations.Count)
        {
            operations.Add(operation);
            UpdateCalculationDisplay(); // Show operator immediately
        }
        else
        {
            ShowFeedbackMessage("Select another number!", 2f, clickPosition);
        }
    }

    private void UpdateCalculationDisplay()
    {
        if (calculationText == null) return;

        string calculation = "";
        
        // Build the calculation string
        for (int i = 0; i < selectedCells.Count; i++)
        {
            // Add the number
            calculation += selectedCells[i].Value.ToString();
            
            // Add operator if we have one (but not for the last number)
            if (i < operations.Count)
            {
                calculation += " " + GetOperatorSymbol(operations[i]) + " ";
            }
        }
        
        calculationText.text = calculation;
    }

    private string GetOperatorSymbol(MathOperation operation)
    {
        return operation switch
        {
            MathOperation.Add => "+",
            MathOperation.Subtract => "-",
            MathOperation.Multiply => "×",
            MathOperation.Divide => "÷",
            MathOperation.Equals => "=",
            _ => ""
        };
    }

    private int CalculateResult()
    {
        if (selectedCells.Count == 0) return 0;

        Stack<int> values = new Stack<int>();
        Stack<MathOperation> ops = new Stack<MathOperation>();

        for (int i = 0; i < selectedCells.Count; i++)
        {
            values.Push(selectedCells[i].Value);

            if (i < operations.Count)
            {
                while (ops.Count > 0 && Precedence(ops.Peek()) >= Precedence(operations[i]))
                {
                    int right = values.Pop();
                    int left = values.Pop();
                    values.Push(ApplyOperation(ops.Pop(), left, right));
                }
                ops.Push(operations[i]);
            }
        }

        while (ops.Count > 0)
        {
            int right = values.Pop();
            int left = values.Pop();
            values.Push(ApplyOperation(ops.Pop(), left, right));
        }
        
        int calculatedResult = values.Pop();
        
        StartCoroutine(ShowCalculationResult(calculatedResult));

        return calculatedResult;
    }

    private int Precedence(MathOperation op)
    {
        switch (op)
        {
            case MathOperation.Multiply:
            case MathOperation.Divide:
                return 2;
            case MathOperation.Add:
            case MathOperation.Subtract:
                return 1;
            default:
                return 0;
        }
    }

    private int ApplyOperation(MathOperation op, int left, int right)
    {
        switch (op)
        {
            case MathOperation.Add:
                return left + right;
            case MathOperation.Subtract:
                return left - right;
            case MathOperation.Multiply:
                return left * right;
            case MathOperation.Divide:
                return right != 0 ? left / right : 0;
            default:
                return 0;
        }
    }

    private void SubmitCalculation()
    {
        Vector2 clickPosition = Input.mousePosition;
        if (Input.touchCount > 0)
        {
            clickPosition = Input.GetTouch(0).position;
        }

        int result = CalculateResult();
        
        if (targetSums.Contains(result))
        {
            currentSolves++;
            GameManager.Instance.AddScore(result);
            StartCoroutine(ReplaceUsedCellsCoroutine(result));
            ShowFeedbackMessage("Great job!", 1f, clickPosition);
        }
        else
        {
            ShowFeedbackMessage("Try a different combination!", 2f, clickPosition);
            // Just reset selections if no match
            ResetAllSelectedCellColors();
            selectedCells.Clear();
            operations.Clear();
            UpdateCalculationDisplay();
        }
    }

    private void ClearSelection()
    {
        selectedCells.Clear();
        operations.Clear();
        UpdateCalculationDisplay();
    }

    public void UndoLastMove()
    {
        Vector2 clickPosition = Input.mousePosition;
        if (Input.touchCount > 0)
        {
            clickPosition = Input.GetTouch(0).position;
        }

        if (selectedCells.Count == 0 && operations.Count == 0)
        {
            ShowFeedbackMessage("Nothing to undo!", 2f, clickPosition);
            return;
        }

        // Rest of the undo code...
        Debug.Log($"Undo - Before: Cells: {selectedCells?.Count ?? 0}, Ops: {operations?.Count ?? 0}");
        
        try
        {
            // If we have more numbers than operations, remove the last number
            if (selectedCells.Count > operations.Count)
            {
                // Get the last cell and reset its visual state before removing it
                GameCell lastCell = selectedCells[selectedCells.Count - 1];
                var cellVisual = FindCellVisual(lastCell);
                if (cellVisual != null)
                {
                    cellVisual.ResetVisualState();
                    lastCell.isSelected = false;  // Reset the selection state
                }
                
                selectedCells.RemoveAt(selectedCells.Count - 1);
                Debug.Log($"Removed last number, remaining cells: {selectedCells.Count}");
            }
            // If we have equal numbers and operations, remove the last operation
            else if (selectedCells.Count == operations.Count)
            {
                operations.RemoveAt(operations.Count - 1);
                Debug.Log($"Removed last operation, remaining ops: {operations.Count}");
            }
            
            UpdateCalculationDisplay();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error in UndoLastMove: {e.Message}");
            // Reset to known good state
            selectedCells.Clear();
            operations.Clear();
            UpdateCalculationDisplay();
        }
        
        // Update submission state
        canSubmit = selectedCells.Count >= 2 && operations.Count == selectedCells.Count - 1;
    }

    public void RestartGame()
    {
        Debug.Log("Restarting game");
        ResetAllSelectedCellColors();
        selectedCells.Clear();
        operations.Clear();
        targetSums.Clear();
        
        // Reset game state
        currentSolves = 0;
        GameManager.Instance.CurrentLevel = 1;
        GameManager.Instance.ResetScore();
        
        // Regenerate everything
        InitializeTimer();
        InitializeGrid();
        GenerateTargetSums();
        
        // Hide game over panel if visible
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
        
        UpdateUITexts();
        UpdateCalculationDisplay();
    }

    private void GenerateTargetSums()
    {
        targetSums.Clear();
        Debug.Log($"Target panel child count: {targetSumsPanel.childCount}");
        
        for (int i = 0; i < targetSumsPanel.childCount; i++)
        {
            int targetSum = GenerateNewTargetSum();
            targetSums.Add(targetSum);
            
            Transform targetCell = targetSumsPanel.GetChild(i);
            CellVisual cellVisual = targetCell.GetComponent<CellVisual>();
            
            if (cellVisual != null)
            {
                GameCell newCell = new GameCell(targetSum, CellType.Target);
                cellVisual.Initialize(newCell);
                //Debug.Log($"Updated target cell {i} with value: {targetSum}");
            }
            else
            {
                Debug.LogError($"CellVisual missing on target cell {i}");
            }
        }
    }

    private int GenerateNewTargetSum()
    {
        int newSum;
        do
        {
            int minValue = 5 * GameManager.Instance.CurrentLevel;
            int maxValue = Mathf.Min(20 + (GameManager.Instance.CurrentLevel * 5), MAX_NUMBER);
            newSum = Random.Range(minValue, maxValue + 1);
        } while (targetSums.Contains(newSum) || newSum > MAX_NUMBER);
        return newSum;
    }

    public bool IsTargetSum(int sum)
    {
        return targetSums.Contains(sum);
    }

    public void ReplaceTargetSum(int sum)
    {
        int index = targetSums.IndexOf(sum);
        if (index != -1)
        {
            int newSum = GenerateNewTargetSum();
            targetSums[index] = newSum;
            UpdateTargetCell(index, newSum);
        }
    }

    public void UpdateTargetCell(int index, int newValue)
    {
        if (index < 0 || index >= targetSumsPanel.childCount) return;
        
        Transform targetCell = targetSumsPanel.GetChild(index);
        CellVisual cellVisual = targetCell.GetComponent<CellVisual>();
        
        if (cellVisual != null)
        {
            GameCell newCell = new GameCell(newValue, CellType.Target);
            cellVisual.Initialize(newCell);
        }
        else
        {
            Debug.LogError($"CellVisual missing on target cell {index}");
        }
    }

    private IEnumerator ReplaceUsedCellsCoroutine(int calculatedResult)
    {
        List<GameCell> cellsToReplace = new List<GameCell>(selectedCells);
        List<Coroutine> runningCoroutines = new List<Coroutine>();
        
        // Reset selection state for all selected cells
        foreach (var cell in selectedCells)
        {
            cell.isSelected = false;
        }
        
        Debug.Log($"About to start cell replacements. Cells to replace: {cellsToReplace.Count}");
        
        // Start animations for used cells
        foreach (var cell in cellsToReplace)
        {
            var cellVisual = FindCellVisual(cell);
            if (cellVisual != null)
            {
                runningCoroutines.Add(StartCoroutine(AnimateReplacementCell(cell, cellVisual)));
            }
        }
        
        // Clear UI AFTER starting the animations
        selectedCells.Clear();
        operations.Clear();
        UpdateCalculationDisplay();
        
        // Start target cell animation
        int targetIndex = targetSums.IndexOf(calculatedResult);
        if (targetIndex != -1)
        {
            Transform targetCell = targetSumsPanel.GetChild(targetIndex);
            CellVisual targetCellVisual = targetCell.GetComponent<CellVisual>();
            if (targetCellVisual != null)
            {
                runningCoroutines.Add(StartCoroutine(AnimateTargetCell(targetCell, targetCellVisual, calculatedResult)));
            }
        }
        
        // Wait for ALL animations to complete
        foreach (var coroutine in runningCoroutines)
        {
            yield return coroutine;
        }
        
        // Check for level up without incrementing solves again
        if (currentSolves >= SolvesNeeded)
        {
            yield return new WaitForSeconds(0.2f);
            LevelUp();
        }
        
        UpdateUITexts();
    }

    private IEnumerator AnimateTargetCell(Transform targetCell, CellVisual cellVisual, int calculatedResult)
    {
        Vector3 originalScale = targetCell.localScale;
        Vector3 targetScale = originalScale * 2.5f;  // Scale up to 2.5x
        float animDuration = 1f;  // Slower animation
        
        // Scale up
        float elapsed = 0f;
        while (elapsed < animDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / animDuration;
            // Use smooth step for more natural animation
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);
            targetCell.localScale = Vector3.Lerp(originalScale, targetScale, smoothProgress);
            yield return null;
        }
        
        // Generate new value while we're big
        int newTargetValue = GenerateNewTargetSum();
        int index = targetSums.IndexOf(calculatedResult);
        targetSums[index] = newTargetValue;
        
        // Scale back down
        elapsed = 0f;
        while (elapsed < animDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / animDuration;
            // Use smooth step for more natural animation
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);
            targetCell.localScale = Vector3.Lerp(targetScale, originalScale, smoothProgress);
            yield return null;
        }
        
        // Update value
        cellVisual.UpdateCellValue(newTargetValue, CellType.Target);
    }

    private IEnumerator AnimateReplacementCell(GameCell cell, CellVisual cellVisual)
    {
        // Single fade out and in sequence
        int newValue = Random.Range(1, 12);
        
        // Reset selection state
        cell.isSelected = false;
        
        // Get the CanvasGroup
        CanvasGroup canvasGroup = cellVisual.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = cellVisual.gameObject.AddComponent<CanvasGroup>();
        }
        
        // Fade out
        float duration = 0.3f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = 1 - (elapsed / duration);
            yield return null;
        }
        
        // Update value while invisible
        cell.Value = newValue;
        cellVisual.UpdateCellValue(newValue, cell.CellType);
        cellVisual.ResetVisualState();  // Changed from ResetVisualColor
        
        // Fade in
        elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = elapsed / duration;
            yield return null;
        }
        
        canvasGroup.alpha = 1;
    }

    // Helper method to find CellVisual component
    private CellVisual FindCellVisual(GameCell cell)
    {
        var cellVisuals = FindObjectsOfType<CellVisual>();
        foreach (var visual in cellVisuals)
        {
            if (visual.GetCell() == cell)
                return visual;
        }
        return null;
    }

    private void ResetAllSelectedCellColors()
    {
        var cellVisuals = FindObjectsOfType<CellVisual>();
        foreach (var visual in cellVisuals)
        {
            if (selectedCells.Contains(visual.GetCell()))
            {
                visual.ResetVisualState();  // Changed from ResetVisualColor
                visual.GetCell().isSelected = false;  // Reset selection state
            }
        }
        // Clear the selected cells list after resetting colors
        selectedCells.Clear();
    }

    private IEnumerator ShowCalculationResult(int result)
    {
        if (resultText != null)
        {
            resultText.text = result.ToString();
            resultText.gameObject.SetActive(true);
            
            // Get or add CanvasGroup
            CanvasGroup canvasGroup = resultText.gameObject.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = resultText.gameObject.AddComponent<CanvasGroup>();
            
            canvasGroup.alpha = 1f;
            
            // Just fade out, no movement
            float duration = 2.5f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float normalizedTime = elapsed / duration;
                
                // Smooth fade out
                canvasGroup.alpha = 1 - normalizedTime;
                
                yield return null;
            }
            
            // Don't disable, just ensure it's fully transparent
            canvasGroup.alpha = 0f;
        }
    }

    private void Update()
    {
        if (isTimerRunning && currentTime > 0)
        {
            currentTime -= Time.deltaTime;
            timerSlider.value = currentTime;
            
            // Change color to red in last 10 seconds
            if (currentTime <= 10f)
            {
                timerFillImage.color = Color.red;
            }
            
            if (currentTime <= 0)
            {
                CheckLevelProgress();
            }
        }
    }

    private void CheckLevelProgress()
    {
        if (currentSolves >= SolvesNeeded)
        {
            LevelUp();
        }
        else
        {
            GameOver();
        }
    }

    private void LevelUp()
    {
        GameManager.Instance.CurrentLevel++;
        currentSolves = 0;
        
        ShowFeedbackMessage($"Level {GameManager.Instance.CurrentLevel}! Target: {SolvesNeeded} solves", 3f);
        
        // Show the level up animation
        StartCoroutine(ShowLevelUpAnimation());
        
        // Reset and regenerate game state
        InitializeTimer();
        InitializeGrid();
        GenerateTargetSums();
        UpdateUITexts();
    }

    private IEnumerator ShowLevelUpAnimation()
    {
        // Create a temporary UI text for level up message
        GameObject levelUpText = new GameObject("LevelUpText");
        levelUpText.transform.SetParent(transform, false);
        TMP_Text tmpText = levelUpText.AddComponent<TextMeshProUGUI>();
        
        // Setup text
        tmpText.text = $"LEVEL {GameManager.Instance.CurrentLevel}!";
        tmpText.fontSize = 72;
        tmpText.color = new Color(1f, 0.84f, 0f); // Gold color
        tmpText.alignment = TextAlignmentOptions.Center;
        
        // Position in center of screen
        RectTransform rectTransform = levelUpText.GetComponent<RectTransform>();
        rectTransform.anchoredPosition = Vector2.zero;
        
        // Animation
        float duration = 1.5f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = 1f - (elapsed / duration);
            float scale = 1f + (elapsed / duration);
            
            tmpText.color = new Color(1f, 0.84f, 0f, alpha);
            rectTransform.localScale = Vector3.one * scale;
            
            yield return null;
        }
        
        Destroy(levelUpText);
    }

    private void GameOver()
    {
        // Show game over panel
        ShowGameOverPanel();
    }

    private void ShowGameOverPanel()
    {
        gameOverPanel.SetActive(true);
        StartCoroutine(AnimateScore());
    }

    private IEnumerator AnimateScore()
    {
        TMP_Text scoreText = gameOverText;
        int displayScore = 0;
        int targetScore = GameManager.Instance.CurrentScore;
        float duration = 3f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            displayScore = (int)(targetScore * progress);
            scoreText.text = "Score: " + displayScore.ToString();
            yield return null;
        }
        
        scoreText.text = "Score: " + targetScore.ToString() + "\nLEVEL " + GameManager.Instance.CurrentLevel;
    }

    private void UpdateUITexts()
    {
        if (solvesText != null)
        {
            solvesText.text = $"Solves {currentSolves}/{SolvesNeeded}";
        }
        else
        {
            Debug.LogWarning("SolvesText reference is missing!");
        }
        
        if (levelTitleText != null)
        {
            levelTitleText.text = $"LEVEL {GameManager.Instance.CurrentLevel}";
        }
        else
        {
            Debug.LogWarning("LevelTitleText reference is missing!");
        }

        if (scoreText != null)
        {
            scoreText.text = $"Score: {GameManager.Instance.CurrentScore}";
        }
        else
        {
            Debug.LogWarning("ScoreText reference is missing!");
        }
    }

    private IEnumerator AnimateGridCellsSequentially()
    {
        var cellVisuals = gridContainer.GetComponentsInChildren<CellVisual>();
        
        // Set all cells initially transparent
        foreach (var cell in cellVisuals)
        {
            var canvasGroup = cell.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = cell.gameObject.AddComponent<CanvasGroup>();
            }
            canvasGroup.alpha = 0;
        }
        
        // Fade in each cell sequentially
        float delayBetweenCells = 0.03f; // Quick animation
        float fadeDuration = 0.1f;
        
        foreach (var cell in cellVisuals)
        {
            var canvasGroup = cell.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                // Fade in
                float elapsed = 0f;
                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    canvasGroup.alpha = elapsed / fadeDuration;
                    yield return null;
                }
                canvasGroup.alpha = 1f;
            }
            yield return new WaitForSeconds(delayBetweenCells);
        }
    }

    public void ToggleRulesPanel()
    {
        if (rulesPanel != null)
        {
            rulesPanel.SetActive(!rulesPanel.activeSelf);
        }
    }

    public void ShowFeedbackMessage(string message, float duration = 2f, Vector2? position = null)
    {
        if (feedbackText != null && feedbackPanel != null)
        {
            // Stop any existing feedback animation
            if (currentFeedbackCoroutine != null)
                StopCoroutine(currentFeedbackCoroutine);

            // Set the text and force update
            feedbackText.text = message;
            feedbackText.ForceMeshUpdate();
            
            // Calculate text bounds
            Vector2 textSize = feedbackText.GetRenderedValues(false);
            
            // Add padding and set panel size
            feedbackPanel.sizeDelta = new Vector2(
                Mathf.Max(textSize.x + feedbackPadding * 2, 100f),  // Minimum width of 100
                Mathf.Max(textSize.y + feedbackPadding * 2, 40f)    // Minimum height of 40
            );

            // Position the panel at click position if provided
            if (position.HasValue)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas != null)
                {
                    // Convert screen position to canvas position   
                    Vector2 screenPoint = position.Value;
                    Vector2 canvasPoint;
                    
                    // Convert screen point to local point in canvas
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        (RectTransform)canvas.transform,
                        screenPoint,
                        null,
                        out canvasPoint
                    );
                    
                    // Add offset to position above click point
                    canvasPoint.y += feedbackPanel.sizeDelta.y;
                    
                    // Set the position
                    feedbackPanel.position = new Vector3(screenPoint.x, screenPoint.y + feedbackPanel.sizeDelta.y, 0);
                }
            }
            else
            {
                // Default to center position if no click position provided
                feedbackPanel.anchoredPosition = Vector2.zero;
            }
                
            currentFeedbackCoroutine = StartCoroutine(ShowFeedbackCoroutine(message, duration));
        }
    }

    private IEnumerator ShowFeedbackCoroutine(string message, float duration)
    {
        feedbackPanel.gameObject.SetActive(true);
        
        // Get or add CanvasGroup
        CanvasGroup canvasGroup = feedbackPanel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = feedbackPanel.gameObject.AddComponent<CanvasGroup>();
        
        // Fade in
        float fadeInTime = 0.2f;
        float elapsed = 0f;
        while (elapsed < fadeInTime)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = elapsed / fadeInTime;
            yield return null;
        }
        
        // Wait
        yield return new WaitForSeconds(duration - fadeInTime * 2);
        
        // Fade out
        elapsed = 0f;
        while (elapsed < fadeInTime)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = 1 - (elapsed / fadeInTime);
            yield return null;
        }
        
        feedbackPanel.gameObject.SetActive(false);
    }
} 