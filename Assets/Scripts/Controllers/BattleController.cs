using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Zenject;

public class BattleController : MonoBehaviour
{
    [Header("Restart UI")]
    [SerializeField] private GameObject _restartPanel;
    [SerializeField] private RectTransform _restartFill;

    private const float RestartHoldTime = 1.5f;

    private Controls _controls;
    private PlayerController _playerController;
    private Battlefield _battlefield;
    private IGameplayCommand _activeCommand;
    private SelectCommand _selectCommand;

    private float _restartHoldTime;
    private bool _restartCharging;

    [Inject]
    private void Construct(Controls controls, PlayerController playerController,
        Battlefield battlefield, IGameplayCommand activeCommand, SelectCommand selectCommand)
    {
        _controls = controls;
        _playerController = playerController;
        _battlefield = battlefield;
        _activeCommand = activeCommand;
        _selectCommand = selectCommand;

        _controls.Enable();

        _battlefield.CellClicked += OnCellClicked;
    }

    private void Start()
    {
        _controls.Game.Cancel.performed += OnCancel;
        _controls.Game.Confirm.performed += OnConfirm;
    }

    private void OnDestroy()
    {
        if (_battlefield != null)
        {
            _battlefield.CellClicked -= OnCellClicked;
        }

        _controls.Game.Cancel.performed -= OnCancel;
        _controls.Game.Confirm.performed -= OnConfirm;
        _controls.Disable();
    }

    private void Update()
    {
        UpdateRestartCharge();
    }

    private void OnCellClicked(Cell cell)
    {
        if (_playerController.IsInputBlocked) return;

        _activeCommand.Interact(cell);
    }

    private void OnCancel(UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        // Esc при удержании TAB — отменяет рестарт (как в RestartCanvas)
        if (_restartCharging)
        {
            StopRestartCharge();
            Debug.Log("[BattleController] Рестарт отменён");
            return;
        }

        if (_playerController.IsInputBlocked) return;

        // Cancel — отмена последнего действия / сброс выбранной фишки (п. 3.1 ТЗ)
        _selectCommand.Cancel();
    }

    private void OnConfirm(UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        if (_playerController.IsInputBlocked) return;

        // Confirm — подтверждение подготовленного хода (п. 3.2 ТЗ)
        _selectCommand.Confirm();
    }

    private void UpdateRestartCharge()
    {
        if (_controls.Game.Restart.IsPressed())
        {
            if (!_restartCharging)
            {
                _restartCharging = true;
                _restartHoldTime = 0f;

                if (_restartPanel != null) _restartPanel.SetActive(true);
            }

            _restartHoldTime += Time.deltaTime;

            if (_restartFill != null)
            {
                _restartFill.localScale = new Vector3(_restartHoldTime / RestartHoldTime, 1f, 1f);
            }

            if (_restartHoldTime >= RestartHoldTime)
            {
                RestartScene();
            }
        }
        else if (_restartCharging)
        {
            StopRestartCharge();
        }
    }

    private void StopRestartCharge()
    {
        _restartCharging = false;
        _restartHoldTime = 0f;

        if (_restartPanel != null) _restartPanel.SetActive(false);
        if (_restartFill != null) _restartFill.localScale = new Vector3(0f, 1f, 1f);
    }

    private void RestartScene()
    {
        StopRestartCharge();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
