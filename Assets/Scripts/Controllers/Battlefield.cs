using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class Battlefield : MonoBehaviour
{
    public event Action<Cell> CellClicked;

    [Inject] private CellPaletteSettings _palette;

    [Header("Checkers")]
    [SerializeField] private Unit _player1Prefab;
    [SerializeField] private Unit _player2Prefab;
    [SerializeField, Min(1)] private int _rowsPerSide = 3;

    [Tooltip("Включить, если шашки встали на светлые клетки — переключит чётность")]
    [SerializeField] private bool _darkIsOdd = false;

    [Tooltip("Тест цепочки боя: белая (2,2) и две чёрные по диагонали (3,3) и (5,5)")]
    [SerializeField] private bool _debugTestLayout;

    [Tooltip("Тест дамок: белая дамка (2,2), белая простая (1,3), чёрные (5,5) и (7,1)")]
    [SerializeField] private bool _debugKingLayout;

    private const int BoardSize = 8;

    private readonly List<Cell> _cells = new List<Cell>();
    private readonly List<Unit> _units = new List<Unit>();

    public IReadOnlyList<Cell> Cells => _cells;
    public IReadOnlyList<Unit> Units => _units;

    private void Start()
    {
        BuildField();
    }

    private void OnDestroy()
    {
        foreach (Cell cell in _cells)
        {
            cell.OnPointerClickEvent -= OnCellPointerClick;
        }
    }

    private void BuildField()
    {
        CollectCells();
        AssignCoordinates();
        SetupNeighbours();
        ApplyBoardColors();
        SpawnUnits();
        SubscribeToCells();

        Debug.Log($"[Battlefield] Поле построено: клеток {_cells.Count}, юнитов {_units.Count}");
    }

    private void CollectCells()
    {
        _cells.AddRange(FindObjectsOfType<Cell>());
    }

    private void AssignCoordinates()
    {
        float minX = float.MaxValue;
        float minZ = float.MaxValue;

        foreach (Cell cell in _cells)
        {
            if (cell.transform.position.x < minX) minX = cell.transform.position.x;
            if (cell.transform.position.z < minZ) minZ = cell.transform.position.z;
        }

        foreach (Cell cell in _cells)
        {
            cell.X = Mathf.RoundToInt(cell.transform.position.x - minX);
            cell.Z = Mathf.RoundToInt(cell.transform.position.z - minZ);
        }
    }

    private void SetupNeighbours()
    {
        foreach (Cell cell in _cells)
        {
            cell.Neighbours.Clear();

            foreach (Cell other in _cells)
            {
                if (other == cell) continue;

                int dx = other.X - cell.X;
                int dz = other.Z - cell.Z;

                if (Mathf.Abs(dx) > 1 || Mathf.Abs(dz) > 1) continue;

                cell.Neighbours[GetNeighbourType(dx, dz)] = other;
            }
        }
    }

    private NeighbourType GetNeighbourType(int dx, int dz)
    {
        if (dx == -1 && dz == 0) return NeighbourType.Left;
        if (dx == 1 && dz == 0) return NeighbourType.Right;
        if (dx == 0 && dz == 1) return NeighbourType.Top;
        if (dx == 0 && dz == -1) return NeighbourType.Bottom;
        if (dx == -1 && dz == 1) return NeighbourType.LeftTop;
        if (dx == -1 && dz == -1) return NeighbourType.LeftBottom;
        if (dx == 1 && dz == 1) return NeighbourType.RightTop;
        return NeighbourType.RightBottom;
    }

    private void SpawnUnits()
    {
        if (_debugTestLayout)
        {
            // Тест цепочки боя (клетки с чётной суммой координат):
            // белая (2,2) бьёт чёрную на (3,3), приземляется на (4,4),
            // оттуда вторым прыжком бьёт чёрную на (5,5) и приземляется на (6,6)
            SpawnUnit(_player1Prefab, Team.Player1, GetCell(2, 2));
            SpawnUnit(_player2Prefab, Team.Player2, GetCell(3, 3));
            SpawnUnit(_player2Prefab, Team.Player2, GetCell(5, 5));
            return;
        }

        if (_debugKingLayout)
        {
            // Дамка с (2,2) бьёт чёрную на (5,5) через луч и приземляется на (6,6) или (7,7);
            // белая простая с (1,3) доходит до (5,7) за четыре хода — тест превращения
            Unit king = SpawnUnit(_player1Prefab, Team.Player1, GetCell(2, 2));

            if (king != null) king.MakeKing();

            SpawnUnit(_player1Prefab, Team.Player1, GetCell(1, 3));
            SpawnUnit(_player2Prefab, Team.Player2, GetCell(5, 5));
            SpawnUnit(_player2Prefab, Team.Player2, GetCell(7, 1));
            return;
        }

        foreach (Cell cell in _cells)
        {
            // Тёмные клетки: первые три ряда — Player1, последние три — Player2
            if (!IsDark(cell.X, cell.Z)) continue;

            if (cell.Z < _rowsPerSide)
            {
                SpawnUnit(_player1Prefab, Team.Player1, cell);
            }
            else if (cell.Z >= BoardSize - _rowsPerSide)
            {
                SpawnUnit(_player2Prefab, Team.Player2, cell);
            }
        }
    }

    // Цвет клетки вычисляется из чётности координат, а не хранится в данных:
    // один источник истины — доска любого размера раскладывается корректно
    // без правки ассетов. _darkIsOdd — страховочный переключатель чётности
    // на случай, если клетки на сцене расставлены со сдвигом.
    private bool IsDark(int x, int z)
    {
        return ((x + z) % 2 == 1) == _darkIsOdd;
    }

    private Unit SpawnUnit(Unit prefab, Team team, Cell cell)
    {
        if (prefab == null || cell == null) return null;

        Vector3 position = cell.transform.position + Vector3.up * Unit.CellHeightOffset;
        Unit unit = Instantiate(prefab, position, Quaternion.identity, transform);

        unit.Init(team);
        unit.Cell = cell;
        cell.Unit = unit;

        _units.Add(unit);

        return unit;
    }

    private void SubscribeToCells()
    {
        foreach (Cell cell in _cells)
        {
            cell.OnPointerClickEvent += OnCellPointerClick;
        }
    }

    private void OnCellPointerClick(Cell cell)
    {
        CellClicked?.Invoke(cell);
    }

    public Cell GetNeighbour(Cell cell, NeighbourType type)
    {
        return cell.Neighbours.TryGetValue(type, out Cell neighbour) ? neighbour : null;
    }

    // --- Подсветка ---
    public void HighlightSelected(Cell cell)
    {
        if (cell != null && _palette != null && _palette.selectedMaterial != null)
        {
            cell.SetSelect(_palette.selectedMaterial);
        }
    }

    public void HighlightMoveable(Cell cell)
    {
        if (cell != null && _palette != null && _palette.moveableMaterial != null)
        {
            cell.SetSelect(_palette.moveableMaterial);
        }
    }

    public void ResetHighlights()
    {
        foreach (Cell cell in _cells)
        {
            cell.ResetSelect();
        }
    }

    // --- Раскраска доски по тем же координатам, что и расстановка шашек ---
    private void ApplyBoardColors()
    {
        ApplyBoardColors(_palette);
    }

    private void ApplyBoardColors(CellPaletteSettings palette)
    {
        if (palette == null || palette.darkMaterial == null || palette.lightMaterial == null) return;

        foreach (Cell cell in _cells)
        {
            // Материал цвета клетки лежит на базовом кубе — дочерние focus/select не трогаем
            Renderer renderer = cell.GetComponent<Renderer>();

            if (renderer == null) continue;

            // Тот же IsDark, что и в SpawnUnits: раскраска и расстановка шашек
            // всегда согласованы, потому что считаются из одних координат
            renderer.sharedMaterial = IsDark(cell.X, cell.Z) ? palette.darkMaterial : palette.lightMaterial;
        }
    }

    // Перекраска прямо в редакторе: шестерёнка на компоненте Battlefield → Apply Board Colors
    [ContextMenu("Apply Board Colors")]
    private void ApplyBoardColorsInEditor()
    {
        CellPaletteSettings palette = _palette;

        // В редакторе Zenject-инъекции ещё нет — ищем ассет вручную
        if (palette == null)
        {
            foreach (CellPaletteSettings asset in Resources.FindObjectsOfTypeAll<CellPaletteSettings>())
            {
                palette = asset;
                break;
            }
        }

        if (palette == null)
        {
            Debug.LogWarning("[Battlefield] Ассет CellPaletteSettings не найден — закинуть материалы в его слоты");
            return;
        }

        CollectCells();
        AssignCoordinates();
        ApplyBoardColors(palette);

        Debug.Log($"[Battlefield] Доска перекрашена в редакторе: {_cells.Count} клеток");
    }

    //  Правила хода (этап 2) 

    public Cell GetCell(int x, int z)
    {
        foreach (Cell cell in _cells)
        {
            if (cell.X == x && cell.Z == z) return cell;
        }

        return null;
    }

    // Последний ряд для команды — ряд превращения в дамку
    public bool IsPromotionRow(Cell cell, Team team)
    {
        return team == Team.Player1 ? cell.Z == BoardSize - 1 : cell.Z == 0;
    }

    public List<Cell> GetAvailableMoves(Cell cell)
    {
        List<Cell> steps = new List<Cell>();
        List<Cell> captures = new List<Cell>();

        if (cell == null || cell.Unit == null) return steps;

        ComputeMoves(cell, cell.Unit.Team, steps, captures);

        // Обязательное взятие: если бой есть — подсвечиваем только бои
        return captures.Count > 0 ? captures : steps;
    }

    // только взятия — для продолжения цепочки боя
    public List<Cell> GetCaptureMoves(Cell cell)
    {
        List<Cell> captures = new List<Cell>();

        if (cell == null || cell.Unit == null) return captures;

        ComputeMoves(cell, cell.Unit.Team, new List<Cell>(), captures);

        return captures;
    }

    private void ComputeMoves(Cell cell, Team team, List<Cell> steps, List<Cell> captures)
    {
        Unit unit = cell.Unit;
        bool isKing = unit != null && unit.IsKing;
        int forward = team == Team.Player1 ? 1 : -1; // Player1 идёт в +Z, Player2 в -Z

        for (int dirX = -1; dirX <= 1; dirX += 2)
        {
            for (int dirZ = -1; dirZ <= 1; dirZ += 2)
            {
                // назад для простых разрешены только взятия (п. 4.6 ТЗ)
                bool isBackwardStep = !isKing && dirZ != forward;

                bool victimPassed = false; // встретили и перепрыгнули жертву по этому лучу

                // Луч сканируем всегда до края доски иначе приземление за жертвой не увидеть
                for (int i = 1; i <= BoardSize - 1; i++)
                {
                    Cell next = GetCell(cell.X + dirX * i, cell.Z + dirZ * i);

                    if (next == null) break;

                    if (next.Unit == null)
                    {
                        if (victimPassed)
                        {
                            // простая приземляется только сразу за жертвой,
                            // дамка — на любую пустую клетку за ней
                            if (isKing || i == 2)
                            {
                                captures.Add(next);
                            }

                            if (!isKing) break; // у простой за приземлением луч закрыт
                        }
                        else if (isKing || (i == 1 && !isBackwardStep))
                        {
                            // простая ходит на соседнюю клетку только вперёд,
                            // дамка — на любую пустую по лучу
                            steps.Add(next);
                        }

                        if (isKing) continue;

                        break;
                    }

                    // Встретили фишку
                    if (!victimPassed && next.Unit.Team != team)
                    {
                        // жертва: клетка сразу за ней должна быть свободна
                        Cell landing = GetCell(cell.X + dirX * (i + 1), cell.Z + dirZ * (i + 1));

                        if (landing != null && landing.Unit == null)
                        {
                            victimPassed = true;
                            continue; // дальше по лучу дамка соберёт все варианты приземления
                        }
                    }

                    break; // своя фишка, вторая жертва подряд или занятая клетка — луч закрыт
                }
            }
        }
    }
}
