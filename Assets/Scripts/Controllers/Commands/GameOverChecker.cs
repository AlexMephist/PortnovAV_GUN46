using System;
using UnityEngine;

public class GameOverChecker
{
    public event Action<Team> OnGameOver;

    private readonly Battlefield _battlefield;
    private readonly PlayerController _playerController;
    private bool _gameOver;

    public GameOverChecker(Battlefield battlefield, PlayerController playerController, MoveCommand moveCommand)
    {
        _battlefield = battlefield;
        _playerController = playerController;

        moveCommand.OnTurnCompleted += CheckAfterTurn;
    }

    public void CheckAfterTurn()
    {
        if (_gameOver) return;

        Team side = _playerController.ActiveTeam; // ход уже передан — проверяем следующего игрока

        // поражение: фишек не осталось или ни один ход невозможен
        if (!HasPieces(side) || !HasMoves(side))
        {
            _gameOver = true;

            Team winner = side == Team.Player1 ? Team.Player2 : Team.Player1;

            _playerController.BlockInput(); // ввод блокируем до рестарта
            Debug.Log($"[GameOver] Игра окончена, победа: {winner}");

            OnGameOver?.Invoke(winner);
        }
    }

    private bool HasPieces(Team team)
    {
        foreach (Unit unit in _battlefield.Units)
        {
            if (unit != null && unit.Team == team) return true;
        }

        return false;
    }

    private bool HasMoves(Team team)
    {
        foreach (Cell cell in _battlefield.Cells)
        {
            if (cell.Unit == null || cell.Unit.Team != team) continue;

            if (_battlefield.GetAvailableMoves(cell).Count > 0) return true;
        }

        return false;
    }
}
