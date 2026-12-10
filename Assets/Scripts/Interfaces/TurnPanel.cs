using TMPro;
using UnityEngine;
using Zenject;

public class TurnPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text _label;

    [Header("Colors")]
    [SerializeField] private Color _player1Color = Color.white;
    [SerializeField] private Color _player2Color = new Color(0.25f, 0.25f, 0.25f);

    private PlayerController _playerController;

    [Inject]
    private void Construct(PlayerController playerController)
    {
        _playerController = playerController;
    }

    private void Start()
    {
        // Показываем актуальный ход сразу, до первого SwitchTeam
        Show(_playerController.ActiveTeam);

        _playerController.TurnSwitched += Show;
    }

    private void OnDestroy()
    {
        if (_playerController != null)
        {
            _playerController.TurnSwitched -= Show;
        }
    }

    private void Show(Team team)
    {
        if (_label == null) return;

        if (team == Team.Player1)
        {
            _label.text = "Ход: белые";
            _label.color = _player1Color;
        }
        else
        {
            _label.text = "Ход: чёрные";
            _label.color = _player2Color;
        }
    }
}
