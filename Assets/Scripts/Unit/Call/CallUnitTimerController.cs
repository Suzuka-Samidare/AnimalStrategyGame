using System;
using System.Collections.Generic;

public sealed class CallUnitTimerController
{
    private readonly MapManager _mapManager;

    public CallUnitTimerController(MapManager mapManager)
    {
        _mapManager = mapManager;
    }

    public void ResumeTimers()
    {
        foreach (CallUnit callUnit in GetAllCallingUnits())
        {
            callUnit.Controller.ResumeTimer(); // または StartTimer() に合わせる
        }
    }

    public void PauseTimers()
    {
        foreach (CallUnit callUnit in GetAllCallingUnits())
        {
            callUnit.Controller.PauseTimer();
        }
    }

    private IEnumerable<CallUnit> GetAllCallingUnits()
    {
        List<Tile> callingTiles = _mapManager.GetAllCallingTiles();

        foreach (Tile tile in callingTiles)
        {
            if (tile.Unit is not CallUnit callUnit)
            {
                throw new InvalidOperationException(
                    "タイマー処理を実行できません：登録されているユニットはCallではありません。"
                );
            }

            yield return callUnit;
        }
    }
}