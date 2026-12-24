#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(UnitCatalogSO))]
public sealed class UnitCatalogSOEditor : Editor
{
    [SerializeField] private string _searchFolder = "Assets/Scripts/ScriptableObjects/UnitData";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(8);
        _searchFolder = EditorGUILayout.TextField("収集対象フォルダ", _searchFolder);

        if (GUILayout.Button("フォルダ内の UnitData を一括収集"))
        {
            CollectUnits((UnitCatalogSO)target, _searchFolder);
        }
    }

    private static void CollectUnits(UnitCatalogSO catalog, string folderPath)
    {
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            Debug.LogWarning($"有効なフォルダではありません: {folderPath}");
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:UnitData", new[] { folderPath });
        var found = new List<UnitData>(guids.Length);

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var unit = AssetDatabase.LoadAssetAtPath<UnitData>(path);
            if (unit != null)
            {
                found.Add(unit);
            }
        }

        // 順番を安定させたい場合は名前順などでソート
        found = found.OrderBy(u => u.name).ToList();

        Undo.RecordObject(catalog, "Collect UnitData");

        var so = new SerializedObject(catalog);
        var prop = so.FindProperty("units"); // UnitCatalogSO側のフィールド名に合わせる
        prop.ClearArray();

        for (int i = 0; i < found.Count; i++)
        {
            prop.InsertArrayElementAtIndex(i);
            prop.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();

        Debug.Log($"{found.Count} 件の UnitData を収集しました（{folderPath}）。");
    }
}
#endif