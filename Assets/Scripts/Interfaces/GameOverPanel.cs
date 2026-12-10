using TMPro;
using UnityEngine;
using Zenject;

public class GameOverPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text _titleText;

    [Inject]
    private void Construct(GameOverChecker checker)
    {
        checker.OnGameOver += Show;
    }

    private void Awake()
    {
        gameObject.SetActive(false);
    }

    private void Show(Team winner)
    {
        _titleText.text = winner == Team.Player1
            ? "Белые победили!"
            : "Чёрные победили!";

        gameObject.SetActive(true);
    }
}
