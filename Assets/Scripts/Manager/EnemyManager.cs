using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using TimelineCommand = TimelineManager.TimelineCommand;

public class EnemyManager : MonoBehaviour, IInitializable
{
    public static EnemyManager Instance;

    [SerializeField, Tooltip("本部データ")]
    private UnitData _hqData;
    [SerializeField, Tooltip("Herringデータ")]
    private UnitData _herringData;
    [SerializeField, Tooltip("Squidデータ")]
    private UnitData _squidData;
    [SerializeField, Tooltip("Colobusデータ")]
    private UnitData _colobusData;
    [SerializeField, Tooltip("Taipanデータ")]
    private UnitData _taipanData;

    [Header("Refs")]
    private UnitSpawnManager _unitSpawnManager;
    private MapManager _mapManager;
    private TimelineManager _timelineManager;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        if (_hqData == null) throw new System.Exception("HQデータが設定されていません");
    }

    private void ResolveDependencies()
    {
        _mapManager = MapManager.Instance;
        _unitSpawnManager = UnitSpawnManager.Instance;
        _timelineManager = TimelineManager.Instance;
    }

    public async UniTask Initialize()
    {
        ResolveDependencies();

        _unitSpawnManager.SpawnUnit(_mapManager.enemyMapData[3, 9], UnitType.Herring);
        _unitSpawnManager.SpawnUnit(_mapManager.enemyMapData[5, 4], UnitType.Herring);
        _unitSpawnManager.SpawnUnit(_mapManager.enemyMapData[0, 0], UnitType.Squid);
        _unitSpawnManager.SpawnUnit(_mapManager.enemyMapData[0, 1], UnitType.Colobus);
        _unitSpawnManager.SpawnUnit(_mapManager.enemyMapData[2, 3], UnitType.Taipan);

        SpawnUnitRandomTiles(UnitType.Headquarter, _mapManager.maxHqCount);
        // SpawnUnitRandomTiles(_herringData, 30);

        TimelineCommand command = _timelineManager.CreateEnemyCommand();
        _timelineManager.RegisterEnemyCommand(command);

        await UniTask.CompletedTask;
    }

    private void SpawnUnitRandomTiles(UnitType unitType, int count)
    {
        List<Tile> tiles = _mapManager.GetEnemyEmptyTiles(count);

        if (tiles.Count < 1) throw new System.Exception("空きタイルが取得できませんでした。");

        for (int i = 0; i < tiles.Count; i++)
        {
            _unitSpawnManager.SpawnUnit(tiles[i], unitType);
        }
    }
}
