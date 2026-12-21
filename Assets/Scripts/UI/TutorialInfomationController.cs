using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

public class TutorialInfomationController : MonoBehaviour
{
    public static TutorialInfomationController Instance { get; private set; }

    private VisibilityController _visibility;
    private Canvas _canvas;
    private TextMeshProUGUI _text;

    private CancellationTokenSource _cts;
    
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        _visibility = GetComponent<VisibilityController>();
        _canvas = GetComponent<Canvas>();
        _text = GetComponentInChildren<TextMeshProUGUI>();
    }

    private void OnDestroy()
    {
        _cts?.Cancel();
    }

    public void Open(string message)
    {
        // 既存のタイムアウトがあればキャンセル
        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        _text.text = message;
        _visibility.Show();
    }

    public async UniTask OpenAsync(string message, float duration = 2.0f)
    {
        Open(message);

        bool canceled = await UniTask.Delay(TimeSpan.FromSeconds(duration), cancellationToken: _cts.Token).SuppressCancellationThrow();
        if (!canceled) Close();
    }

    public void Close()
    {
        _cts?.Cancel();
        _visibility.Hide();
    }

    public void UpdateText(string message)
    {
        _text.text = message;
    }

    public void SetCanvasSorting(bool overrideSorting, int sortingOrder)
    {
        _canvas.overrideSorting = overrideSorting;
        _canvas.sortingOrder = sortingOrder;
    }
}
