using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class TutorialController : MonoBehaviour
{
    public enum TutorialTiming
    {
        OnEnterInit,
        OnDeployHeadquarter,
        OnEnterPreparation,
        OnDeploySquid,
        OnCommandSquid,
        OnEnterAction,
        OnEnterPreparation2nd,
    }

    public enum TriggerCondition
    {
        None,
        OnPlayerTileSelect,
        OnEmptyPlayerTileSelect,
        OnUnitPlayerTileSelect,
        OnEnemyTileSelect,
        OnEmptyEnemyTileSelect,
        OnUnitEnemyTileSelect,
        OnUIButtonPress
    }

    [Serializable]
    public class TutorialStep
    {
        public Canvas targetCanvas;
        public bool advanceOnTarget;
        [TextArea(2, 4)] public string message;
    }

    [Serializable]
    public class TutorialSequence
    {
        public TutorialTiming timing;
        public TutorialTiming nextTiming;
        public bool isCompleted;
        public TriggerCondition triggerCondition;
        [Tooltip("「OnUnit」系の場合のトリガーオブジェクト")]
        public UnitType triggerUnitType;
        [Tooltip("「OnUIButtonPress」の場合のトリガーオブジェクト")]
        public GameObject triggerButtonObject;
        public List<TutorialStep> steps = new List<TutorialStep>();
        public UnityEvent OnSequenceCompleted;
    }

    [SerializeField] private List<TutorialSequence> _sequences = new List<TutorialSequence>();
    private readonly Dictionary<TutorialTiming, TutorialSequence> _tutorialDict = new ();
    public IReadOnlyDictionary<TutorialTiming, TutorialSequence> TutorialDict => _tutorialDict;

    private const int _defaultSortingOrder = 0;
    private const int _highlightSortingOrder = 1;

    [SerializeField] private VisibilityController _overlayVisibility;
    [SerializeField] private VisibilityController _fullScreenNextVisibility;
    [SerializeField] private TutorialInfomationController _tutorialInfomationController;

    [SerializeField] private TutorialTiming _currentTiming;
    private TutorialSequence _currentSequence => _tutorialDict[_currentTiming];
    private List<TutorialStep> _currentSteps => _currentSequence.steps;
    public TutorialStep CurrentStep => _currentIndex > -1 ?_currentSteps[_currentIndex] : null;
    [SerializeField] private int _currentIndex = -1;
    [SerializeField] private bool _isTutorialActive = true;
    public bool IsTutorialActive => _isTutorialActive;

    private void Awake()
    {
        BuildDict();
    }

    // private void Start()
    // {
    //     ResetAll();
    // }

    private void OnDisable()
    {
        ResetAll();
    }

    /// <summary>
    /// Inspectorで設定したリストから、Categoryごとのリストを生成する
    /// </summary>
    private void BuildDict()
    {
        _tutorialDict.Clear();

        // 全Categoryの空リストを先に用意しておく
        foreach (TutorialTiming timing in Enum.GetValues(typeof(TutorialTiming)))
        {
            _tutorialDict[timing] = null;
        }

        foreach (var sequence in _sequences)
        {
            if (_tutorialDict[sequence.timing] == null)
            {
                Debug.Log($"{sequence.timing}のチュートリアルシーケンス作成完了");
                _tutorialDict[sequence.timing] = sequence;
            }
        }
    }

    /// <summary>
    /// 指定インデックスの要素を強調する（範囲外や-1で全解除）
    /// </summary>
    private void ShowAt(int index)
    {
        ResetAll();

        if (index < 0 || index >= _currentSteps.Count)
        {
            _currentSequence.isCompleted = true;
            _currentIndex = -1;
            _overlayVisibility.Hide();
            if (_currentSequence.OnSequenceCompleted != null &&
                _currentSequence.OnSequenceCompleted.GetPersistentEventCount() > 0)
            {
                _currentSequence.OnSequenceCompleted.Invoke();
            }
            _isTutorialActive = !IsAllTutorialsCompleted();
            return;
        }

        _currentIndex = index;
        TutorialStep step = _currentSequence.steps[_currentIndex];

        _overlayVisibility.Show();

        // メッセージ表示
        if (_tutorialInfomationController != null)
        {
            _tutorialInfomationController.SetCanvasSorting(true, _highlightSortingOrder);
            _tutorialInfomationController.Open(step.message);
        }

        // 強調したいUIオブジェクトが指定されていれば強調処理を実行
        if (step.targetCanvas != null)
        {
            step.targetCanvas.overrideSorting = true;
            step.targetCanvas.sortingOrder = _highlightSortingOrder;
        }

        _fullScreenNextVisibility.Show();
    }

    /// <summary>
    /// チュートリアルUIを表示する
    /// </summary>
    public void Begin(TutorialTiming category)
    {
        _currentTiming = category;
        _currentIndex = 0;
        ShowAt(_currentIndex);
    }

    /// <summary>
    /// 次のステップへ進める（末尾を超えたら解除）
    /// </summary>
    public void Next()
    {
        int nextIndex = _currentIndex + 1;
        ShowAt(nextIndex < _currentSteps.Count ? nextIndex : -1);
    }

    /// <summary>
    /// すべての強調状態を解除し、SortingOrderを0に戻す
    /// </summary>
    private void ResetAll()
    {
        _tutorialInfomationController.Close();
        _tutorialInfomationController.SetCanvasSorting(false, _defaultSortingOrder);

        foreach (TutorialStep step in _currentSteps)
        {
            if (step?.targetCanvas == null) continue;

            step.targetCanvas.sortingOrder = _defaultSortingOrder;
            step.targetCanvas.overrideSorting = false;
        }

        if (_fullScreenNextVisibility != null)
        {
            _fullScreenNextVisibility.Hide();
        }
    }

    /// <summary>
    /// 強調しているUIを押して進める段階で、対象UIを押しているかチェックし、合致すれば次のステップに進める
    /// </summary>
    public void ShouldShowNextTutorialOnButtonClick(GameObject obj)
    {
        if (_currentSequence.isCompleted) return;

        if (CurrentStep.advanceOnTarget &&
            CurrentStep.targetCanvas.gameObject == obj)
        {
            Next();
        }
    }

    /// <summary>
    /// 引数と合致するオブジェクトがチュートリアル表示の条件になっているかを確認する
    /// </summary>
    public void ShouldShowTutorialForTile(Tile tile)
    {
        TutorialSequence nextSequence = _tutorialDict[_currentSequence.nextTiming];

        if (nextSequence.isCompleted) throw new Exception("既にチュートリアルが完了済みになっています。");
        
        // プレイヤーマップで任意のタイルを選択する条件の場合
        if (nextSequence.triggerCondition == TriggerCondition.OnPlayerTileSelect &&
            tile.Stats.owner == Owner.Player)
        {
            Begin(_currentSequence.nextTiming);
            return;
        }
        // プレイヤーマップで任意の空きタイルを選択する条件の場合
        if (nextSequence.triggerCondition == TriggerCondition.OnEmptyPlayerTileSelect &&
            tile.Stats.owner == Owner.Player &&
            !tile.IsExistUnit)
        {
            Begin(_currentSequence.nextTiming);
            return;
        }
        // プレイヤーマップで指定ユニットが配置されているタイルを選択する条件の場合
        if (nextSequence.triggerCondition == TriggerCondition.OnUnitPlayerTileSelect &&
            tile.IsExistUnit &&
            tile.Unit.Stats.profile.unitType == nextSequence.triggerUnitType)
        {
            Begin(_currentSequence.nextTiming);
            return;
        }
        // 敵マップで任意のタイルを選択する条件の場合
        if (nextSequence.triggerCondition == TriggerCondition.OnEnemyTileSelect &&
            tile.Stats.owner == Owner.Enemy)
        {
            Begin(_currentSequence.nextTiming);
            return;
        }
    }

    private bool IsAllTutorialsCompleted()
    {
        foreach (TutorialSequence sequence in _tutorialDict.Values)
        {
            if (!sequence.isCompleted) return false;
        }

        return true;
    }

    // public void ShouldShowTutorialForTileSelect(Tile tile)
    // {
    //     TutorialSequence nextSequence = _tutorialDict[_currentSequence.nextTiming];
        
    //     if (nextSequence.isCompleted) return;

    //     // 空きタイルを選択している条件がマッチした場合、次のチュートリアルを表示する。
    //     if (nextSequence.triggerCondition == TriggerCondition.OnEmptyPlayerTileSelect &&
    //         !tile.IsExistUnit)
    //     {
    //         Begin(_currentSequence.nextTiming);
    //         return;
    //     }
    //     // 指定のユニットが配置されているタイルを選択している条件がマッチした場合、次のチュートリアルを表示する。
    //     // triggerOnUnitTileSelect
    //     if (nextSequence.triggerCondition == TriggerCondition.OnUnitPlayerTileSelect &&
    //         tile.IsExistUnit &&
    //         tile.Unit.Stats.profile.unitType == nextSequence.triggerUnitType)
    //     {
    //         Begin(_currentSequence.nextTiming);
    //         return;
    //     }
    // }
}
