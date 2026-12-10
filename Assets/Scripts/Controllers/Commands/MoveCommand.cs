using System;
using System.Collections.Generic;
using UnityEngine;

public class MoveCommand
{
    // цепочка боя: приземлились, бой возможен снова — сообщаем, куда можно прыгнуть дальше
    public event Action<Cell, List<Cell>> OnChainAvailable;
    public event Action OnTurnCompleted;

    private readonly Battlefield _battlefield;
    private readonly PlayerController _playerController;

    public MoveCommand(Battlefield battlefield, PlayerController playerController)
    {
        _battlefield = battlefield;
        _playerController = playerController;
    }

    public void Execute(Unit unit, Cell target)
    {
        Cell from = unit.Cell;

        int dx = target.X - from.X;
        int dz = target.Z - from.Z;

        Unit captured = null;

        // шагаем по диагонали от исходной клетки к цели:
        // первая встреченная фишка — та, кого берём (для дамки — на любом расстоянии)
        int stepX = Math.Sign(dx);
        int stepZ = Math.Sign(dz);

        for (int i = 1; ; i++)
        {
            Cell current = _battlefield.GetCell(from.X + stepX * i, from.Z + stepZ * i);

            if (current == null || current == target) break;

            if (current.Unit != null)
            {
                if (current.Unit.Team != unit.Team)
                {
                    captured = current.Unit;
                }

                break;
            }
        }

        bool wasCapture = captured != null;

        _playerController.BlockInput();
        from.Unit = null;

        Debug.Log($"[Move] Фишка {from.X},{from.Z} -> {target.X},{target.Z}"
            + (wasCapture ? ", взята фишка соперника" : ", простой ход"));

        unit.Move(target);

        if (wasCapture)
        {
            UnityEngine.Object.Destroy(captured.gameObject);
        }

        // по приземлению: превращение, продолжение боя или передача хода
        Action handler = null;
        handler = () =>
        {
            unit.OnMoveEndCallback -= handler;

            target.Unit = unit;

            // последний ряд — превращение в дамку (до проверки продолжения боя:
            // свежая дамка может продолжить бой тем же ходом)
            if (!unit.IsKing && _battlefield.IsPromotionRow(target, unit.Team))
            {
                unit.MakeKing();
                Debug.Log("[Move] Фишка стала дамкой");
            }

            if (wasCapture)
            {
                List<Cell> nextCaptures = _battlefield.GetCaptureMoves(target);

                if (nextCaptures.Count > 0)
                {
                    Debug.Log("[Move] Бой можно продолжить — та же фишка прыгает дальше");
                    _playerController.UnblockInput();
                    OnChainAvailable?.Invoke(target, nextCaptures);
                    return;
                }
            }

            _playerController.SwitchTeam();
            _playerController.UnblockInput();
            OnTurnCompleted?.Invoke();
        };
        unit.OnMoveEndCallback += handler;
    }
}
