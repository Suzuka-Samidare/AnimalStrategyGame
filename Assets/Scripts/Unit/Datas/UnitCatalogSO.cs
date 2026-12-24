using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Strategy/Unit Catalog")]
public sealed class UnitCatalogSO : ScriptableObject
{
    [SerializeField] private List<UnitData> units = new();
    public IReadOnlyList<UnitData> Units => units; // 全データ取得用

    private Dictionary<UnitType, UnitData> _map;

    /// <summary>
    /// 個データ取得
    /// </summary>
    public bool TryGet(UnitType unitType, out UnitData data)
    {
        EnsureCache();
        return _map.TryGetValue(unitType, out data);
    }

    /// <summary>
    /// 個データ取得用に辞書データの生成
    /// </summary>
    private void EnsureCache()
    {
        if (_map != null) return;

        _map = new Dictionary<UnitType, UnitData>(units.Count);
        foreach (var unitData in units)
        {
            if (unitData == null) continue;

            UnitType key = unitData.profile.unitType;
            if (_map.ContainsKey(key))
            {
                Debug.LogWarning($"{name}: UnitType '{key}' が重複しています。先頭を優先します。", this);
                continue;
            }

            _map.Add(key, unitData);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // エディタ上でSOを編集した時にキャッシュを作り直せるようにする
        _map = null;
    }
#endif
}
