using System;

public class PlayerController
{
    public event Action<Team> TurnSwitched;

    public Team ActiveTeam { get; private set; } = Team.Player1;

    public bool IsInputBlocked { get; private set; }

    public void SetActiveTeam(Team team)
    {
        ActiveTeam = team;
        TurnSwitched?.Invoke(ActiveTeam);
    }

    // Вызывается на время визуализации хода (п. 2 чек-листа)
    public void BlockInput()
    {
        IsInputBlocked = true;
    }

    public void UnblockInput()
    {
        IsInputBlocked = false;
    }

    // Передача хода: после приземления фишки очередь переходит сопернику
    public void SwitchTeam()
    {
        ActiveTeam = ActiveTeam == Team.Player1 ? Team.Player2 : Team.Player1;
        TurnSwitched?.Invoke(ActiveTeam);
    }
}
