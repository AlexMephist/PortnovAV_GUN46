using System.Collections.Generic;
using UnityEngine;

public class SelectCommand : IGameplayCommand
{
    private readonly PlayerController _playerController;
    private readonly Battlefield _battlefield;
    private readonly MoveCommand _moveCommand;

    private Cell _selectedCell;
    private Cell _pendingCell; // клетка назначения: ход подготовлен, ждёт Confirm
    private readonly List<Cell> _availableMoves = new List<Cell>();
    private bool _chaining;

    private string _lastLoggedMessage;

    public SelectCommand(PlayerController playerController, Battlefield battlefield, MoveCommand moveCommand)
    {
        _playerController = playerController;
        _battlefield = battlefield;
        _moveCommand = moveCommand;

        _moveCommand.OnChainAvailable += OnChainAvailable;
        _moveCommand.OnTurnCompleted += OnTurnCompleted;
    }

    public void Interact(Cell cell)
    {
        if (_playerController.IsInputBlocked) return;

        // во время цепочки боя клики вне боёв игнорируем — бой обязателен
        if (_chaining)
        {
            if (_availableMoves.Contains(cell))
            {
                Unit movingUnit = _selectedCell.Unit;
                ClearSelection();
                _moveCommand.Execute(movingUnit, cell);
            }
            else
            {
                LogUnique("[Select] Цепочка боя не завершена — фишка обязана прыгать дальше");
            }

            return;
        }

        // клик по своей фишке — выбрать (перевыбрать, отменяя подготовленный ход)
        if (cell.Unit != null && cell.Unit.Team == _playerController.ActiveTeam)
        {
            Select(cell);
            return;
        }

        // клик по подсвеченной клетке — подготовить ход (ждёт подтверждения Space)
        if (_selectedCell != null && _availableMoves.Contains(cell))
        {
            StageMove(cell);
            return;
        }

        // прочий клик — сброс
        ClearSelection();
        LogUnique("[Select] Выбор сброшен");
    }

    // Space: подтверждение подготовленного хода
    public void Confirm()
    {
        if (_playerController.IsInputBlocked) return;
        if (_chaining) return; // в цепочке ходы выполняются кликами

        if (_selectedCell == null || _pendingCell == null)
        {
            LogUnique("[Select] Нечего подтверждать — сначала выбираем фишку и клетку хода");
            return;
        }

        Unit movingUnit = _selectedCell.Unit;
        Cell destination = _pendingCell;

        ClearSelection();
        _moveCommand.Execute(movingUnit, destination);
    }

    // Esc: сначала отменяем подготовленный ход, затем сам выбор фишки
    public void Cancel()
    {
        if (_playerController.IsInputBlocked) return;

        if (_chaining)
        {
            // П. 7.3 ТЗ: из рекурсивной атаки выйти насильно нельзя
            LogUnique("[Select] Из цепочки боя выйти нельзя — бой обязателен");
            return;
        }

        if (_pendingCell != null)
        {
            _pendingCell = null;
            RedrawHighlights();
            Debug.Log("[Select] Подготовленный ход отменён — фишка остаётся выбранной");
            return;
        }

        if (_selectedCell != null)
        {
            ClearSelection();
            Debug.Log("[Select] Выбор фишки сброшен");
        }
    }

    private void Select(Cell cell)
    {
        _selectedCell = cell;
        _pendingCell = null;
        _availableMoves.Clear();
        _availableMoves.AddRange(_battlefield.GetAvailableMoves(cell));

        RedrawHighlights();

        Debug.Log($"[Select] Выбрана фишка: x={cell.X}, z={cell.Z}, доступно ходов: {_availableMoves.Count}");
    }

    private void StageMove(Cell cell)
    {
        _pendingCell = cell;
        RedrawHighlights();

        Debug.Log($"[Select] Ход подготовлен: x={cell.X}, z={cell.Z} — Space для подтверждения, Esc для отмены");
    }

    private void RedrawHighlights()
    {
        _battlefield.ResetHighlights();

        if (_selectedCell != null) _battlefield.HighlightSelected(_selectedCell);

        foreach (Cell moveCell in _availableMoves)
        {
            // подготовленная клетка подсвечивается ярко, остальные — обычной подсветкой
            if (moveCell == _pendingCell)
            {
                _battlefield.HighlightSelected(moveCell);
            }
            else
            {
                _battlefield.HighlightMoveable(moveCell);
            }
        }
    }

    private void OnChainAvailable(Cell unitCell, List<Cell> captures)
    {
        _chaining = true;
        _selectedCell = unitCell;
        _pendingCell = null;
        _availableMoves.Clear();
        _availableMoves.AddRange(captures);

        _battlefield.ResetHighlights();
        _battlefield.HighlightSelected(unitCell);

        foreach (Cell moveCell in _availableMoves)
        {
            _battlefield.HighlightMoveable(moveCell);
        }

        Debug.Log($"[Select] Бой продолжается: x={unitCell.X}, z={unitCell.Z}, доступно взятий: {_availableMoves.Count}");
    }

    private void OnTurnCompleted()
    {
        _chaining = false;
        ClearSelection();
    }

    private void ClearSelection()
    {
        _selectedCell = null;
        _pendingCell = null;
        _availableMoves.Clear();
        _battlefield.ResetHighlights();
    }

    // печатает сообщение, только если оно не повторяет предыдущее подряд:
    // отказ на каждый клик не захламляет консоль и InGame Debug Console в билде
    private void LogUnique(string message)
    {
        if (message == _lastLoggedMessage) return;

        _lastLoggedMessage = message;
        Debug.Log(message);
    }
}
