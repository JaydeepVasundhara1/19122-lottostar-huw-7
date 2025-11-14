using UnityEngine;

public class GameCell
{
    public int Value { get; set; }
    public GameBoard.CellType CellType { get; private set; }
    public bool isSelected { get; set; }

    public GameCell(int value, GameBoard.CellType type)
    {
        Value = value;
        CellType = type;
        isSelected = false;
    }
} 