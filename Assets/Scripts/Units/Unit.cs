using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class Unit : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public const float CellHeightOffset = 1f;

    private static readonly Vector3 KingScale = new Vector3(1.4f, 1.4f, 1.4f);
    private static readonly Vector3 DefaultScale = Vector3.one;

    public event Action OnMoveEndCallback;

    [SerializeField, Min(1)] private float _moveSpeed = 5f;

    [Header("King Visuals")]
    [SerializeField] private Material _player1KingMaterial;
    [SerializeField] private Material _player2KingMaterial;

    [Header("Unit Data")]
    [SerializeField] private Team _team = Team.Player1;

    public Cell Cell { get; set; }
    public Team Team => _team;
    public bool IsKing { get; private set; }

    private Renderer _renderer;
    private Material _defaultMaterial;

    private void Awake()
    {
        // материал лежит на рендерере фишки (в самом префабе или у ребёнка)
        _renderer = GetComponentInChildren<Renderer>();

        if (_renderer != null)
        {
            _defaultMaterial = _renderer.material;
        }
    }

    public void Init(Team team)
    {
        _team = team;
        IsKing = false;

        transform.localScale = DefaultScale;

        if (_renderer != null && _defaultMaterial != null)
        {
            _renderer.material = _defaultMaterial;
        }
    }

    public void MakeKing()
    {
        IsKing = true;
        transform.localScale = KingScale;

        ApplyKingMaterial();
    }

    private void ApplyKingMaterial()
    {
        if (_renderer == null) return;

        Material kingMaterial = _team == Team.Player1 ? _player1KingMaterial : _player2KingMaterial;

        if (kingMaterial != null)
        {
            _renderer.material = kingMaterial;
        }
    }

    // прокидываем события в клетку, на которой стоит юнит (п. 9 ТЗ)
    public void OnPointerEnter(PointerEventData eventData)
    {
        Cell?.OnPointerEnter(eventData);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Cell?.OnPointerExit(eventData);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Cell?.OnPointerClick(eventData);
    }

    public void Move(Cell target)
    {
        if (target == null) return;

        StartCoroutine(MoveRoutine(target));
    }

    private IEnumerator MoveRoutine(Cell target)
    {
        Cell oldCell = Cell;

        Vector3 start = transform.position;
        Vector3 end = target.transform.position + Vector3.up * CellHeightOffset;
        float journey = 0f;

        while (journey < 1f)
        {
            journey = Mathf.Clamp01(journey + Time.deltaTime * _moveSpeed);
            transform.position = Vector3.Lerp(start, end, journey);
            yield return null;
        }

        transform.position = end;

        if (oldCell != null && oldCell != target)
        {
            oldCell.OnPointerExit(null);
        }

        Cell = target;
        OnMoveEndCallback?.Invoke();
    }
}
