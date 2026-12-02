using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TutorialController : MonoBehaviour
{
    [Serializable]
    public class FocusTarget
    {
        public Canvas targetCanvas;
        public bool advanceOnTarget;
        [TextArea(2, 4)] public string message;
    }

    private const int _defaultSortingOrder = 0;
    private const int _highlightSortingOrder = 1;

    [SerializeField] private List<FocusTarget> _targets = new List<FocusTarget>();
    [SerializeField] private VisibilityController _overlayVisibility;
    [SerializeField] private VisibilityController _fullScreenNextVisibility;
    [SerializeField] private Canvas _infomationPanelCanvas;
    [SerializeField] private TextMeshProUGUI _infomationPanelText;

    private int currentIndex = -1;

    public Action OnCompleted;
    // 外部から購読・解除するための公開イベント
    // public event Action Completed
    // {
    //     add => OnCompleted += value;
    //     remove => OnCompleted -= value;
    // }

    private void Awake()
    {
        ResetAll();
    }

    /// <summary>
    /// 指定インデックスの要素を強調する（範囲外や-1で全解除）
    /// </summary>
    private void FocusAt(int index)
    {
        ResetAll();

        if (index < 0 || index >= _targets.Count)
        {
            currentIndex = -1;
            _overlayVisibility.Hide();
            OnCompleted.Invoke();
            OnCompleted = null;
            return;
        }

        currentIndex = index;
        FocusTarget target = _targets[currentIndex];

        _overlayVisibility.Show();

        // メッセージ表示
        if (_infomationPanelText != null)
        {
            _infomationPanelText.text = target.message;
            _infomationPanelCanvas.overrideSorting = true;
            _infomationPanelCanvas.sortingOrder = _highlightSortingOrder;
        }

        // 強調したいUIオブジェクトが指定されていれば強調処理を実行
        if (target.targetCanvas != null)
        {
            target.targetCanvas.overrideSorting = true;
            target.targetCanvas.sortingOrder = _highlightSortingOrder;
        }

        if (!target.advanceOnTarget)
        {
            _fullScreenNextVisibility.Show();
        }
    }

    /// <summary>
    /// チュートリアルUIを表示する
    /// </summary>
    public void FocusStart()
    {
        FocusAt(0);
    }

    /// <summary>
    /// 次のステップへ進める（末尾を超えたら解除）
    /// </summary>
    public void FocusNext()
    {
        int nextIndex = currentIndex + 1;
        FocusAt(nextIndex < _targets.Count ? nextIndex : -1);
    }

    /// <summary>
    /// すべての強調状態を解除し、SortingOrderを0に戻す
    /// </summary>
    private void ResetAll()
    {
        _infomationPanelCanvas.overrideSorting = false;
        _infomationPanelCanvas.sortingOrder = _defaultSortingOrder;

        foreach (FocusTarget target in _targets)
        {
            if (target?.targetCanvas == null) continue;

            target.targetCanvas.sortingOrder = _defaultSortingOrder;
            target.targetCanvas.overrideSorting = false;
        }

        if (_fullScreenNextVisibility != null)
        {
            _fullScreenNextVisibility.Hide();
        }
    }

    private void OnDisable()
    {
        ResetAll();
    }
}
