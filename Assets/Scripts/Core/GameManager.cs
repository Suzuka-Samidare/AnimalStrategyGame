using UnityEngine;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;
using TutorialTiming = TutorialController.TutorialTiming;

public class GameManager : MonoBehaviour, IInitializable
{
    public static GameManager Instance { get; private set; }

    [Header("進行管理")]
    public Phase currentPhase = Phase.INIT;
    public enum Phase
    {
        INIT,
        PREPARATION,
        COMMAND,
        ACTION,
        GAMEOVER,
    };
    public int Turn = 0;
    [Tooltip("フェーズタイマー")]
    private Timer _phaseTimer = new Timer();
    [Tooltip("ターンの制限時間"), SerializeField]
    private float _timeLimit;

    [Header("操作管理")]
    [Tooltip("操作可否")]
    public bool IsInputLocked = true;
    [Tooltip("ローディング状態")]
    public bool IsLoading;
    [Tooltip("ゲームオーバー状態")]
    public bool IsGameOver;

    // 準備フェーズ共通メッセージ
    private string initMessage => "本部ユニットを残り" + (_mapManager.maxHqCount - _mapManager.PlayerHqCount) + "体配置してください。";

    [Header("Refs")]
    private MapManager _mapManager;
    private TimelineManager _timelineManager;
    private UIManager _uiManager;
    private DialogController _dialogController;
    private InfomationController _infomationController;
    private PlayerManager _playerManager;
    private UnitDetailController _unitDetailController;
    private TileManager _tileManager;
    private SoundManager _soundManager;
    [SerializeField] private TutorialController _tutorialController;
    private CallUnitTimerController _callUnitTimerController;

    [SerializeField]
    private List<Tile> CallingTiles;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.D) && currentPhase == Phase.PREPARATION)
        {
            EnterActionPhase();
        }
        
        if (_phaseTimer.IsRunning)
        {
            _phaseTimer.UpdateTick(Time.deltaTime);
            _uiManager.UpdateRemainingTime(Mathf.FloorToInt(_phaseTimer.RemainingTime).ToString());
        }
    }

    private void OnDestroy()
    {
        //  経過時間取得処理のイベント解除
        if (_timelineManager != null) {
            _timelineManager.OnRequestPhaseElapsedTime -= GetPhaseElapsedTime;
            _timelineManager.OnGameOverConditionMet -= NotifyGameOver;
        }
    }

    public async UniTask Initialize()
    {
        // 依存関係処理
        ResolveDependencies();
        // 経過時間取得処理をタイムラインマネージャーにイベントとして登録
        if (_timelineManager != null) {
            _timelineManager.OnRequestPhaseElapsedTime += GetPhaseElapsedTime;
            _timelineManager.OnGameOverConditionMet += NotifyGameOver;
        }
        // 初期化フェーズへ移行
        EnterInitPhase();

        await UniTask.CompletedTask;
    }

    private void ResolveDependencies()
    {
        _mapManager = MapManager.Instance;
        _timelineManager = TimelineManager.Instance;
        _uiManager = UIManager.Instance;
        _dialogController = DialogController.Instance;
        _infomationController = InfomationController.Instance;
        _playerManager = PlayerManager.Instance;
        _unitDetailController = UnitDetailController.Instance;
        _tileManager = TileManager.Instance;
        _soundManager = SoundManager.Instance;
        _callUnitTimerController = new CallUnitTimerController(_mapManager);
    }

    private void NotifyGameOver()
    {
        IsGameOver = true;
    }

    private float GetPhaseElapsedTime()
    {
        return _phaseTimer.ElapsedTime;
    }

    private void ValidateAndShowDialog(int playerHqCount)
    {
        if (playerHqCount < _mapManager.maxHqCount)
        {
            bool isActiveInfo = _infomationController.gameObject.activeSelf;
            if (isActiveInfo)
            {
                _infomationController.UpdateText(initMessage);
            }
            else
            {
                _infomationController.Open(initMessage);
            }
        }

        if (playerHqCount == _mapManager.maxHqCount)
        {
            _uiManager.Overlay.Show();
            _uiManager.BottomLayoutGroup.Hide();
            _infomationController.Close();
            _dialogController.Open(
                isConfirm: true,
                title: "確認",
                message: "この位置で戦いを始めますか？",
                onConfirm: () =>
                {
                    // アクションイベントの後片付け
                    _mapManager.OnHqCountChanged -= ValidateAndShowDialog;
                    _uiManager.Overlay.Hide();
                    EnterPreparationPhase();
                    _uiManager.BottomLayoutGroup.Show();
                },
                onCancel: () =>
                {
                    UnitSpawnManager.Instance.DespawnAllUnit();
                    _uiManager.Overlay.Hide();
                    _uiManager.BottomLayoutGroup.Show();
                    _infomationController.Open(initMessage);
                }
            ); 
        }
    }

    private async void ProcessActionPhase()
    {
        if (_timelineManager.TimelineCount > 0)
        {
            await _timelineManager.ProcessTimeline();
            if (IsGameOver) {
                EnterGameOver();
                return;
            };
            _infomationController.Open("このターンにおける全て攻撃が完了しました。");
        }
        else
        {
            _infomationController.Open("このターンで実行される攻撃はありませんでした。");
        }

        await UniTask.Delay(2000);
        _infomationController.Close();
        CameraMovement.Instance.MoveTo(TileManager.Instance.PlayerMapLastViewedPosition);
        EnterPreparationPhase();
    }

    private async UniTask EnterPhase(Phase phase, Func<UniTask> openingEvents, Func<UniTask> closedEvents)
    {
        // 操作制限有効化
        IsInputLocked = true;

        // 各種UIの非表示
        _uiManager.MainView.Hide();
        _unitDetailController.Close();
        // オープニングイベント処理の実行
        UniTask eventTask = openingEvents.Invoke();
        // 少し間を置く
        await UniTask.Delay(TimeSpan.FromSeconds(0.7f));

        // アナウンスパネルオープン処理
        _uiManager.BannerView.PlayOpenAnimationAsync(phase.ToString()).Forget();
        // オープンイベント処理の実行
        if (openingEvents == null) throw new Exception("フェーズ処理が未登録です。");
        // イベント処理の実行完了と2秒のディレイを待つ
        UniTask delayTask = UniTask.Delay(TimeSpan.FromSeconds(2.0f));
        await UniTask.WhenAll(eventTask, delayTask);

        // アナウンスパネルクローズ処理
        await _uiManager.BannerView.PlayCloseAnimationAsync();
        // フェーズ変更処理
        SwitchPhase(phase);
        // 各種UIの表示
        _uiManager.MainView.Show();
        // クローズイベント処理の実行
        if (closedEvents == null) throw new Exception("フェーズ処理が未登録です。");
        await closedEvents.Invoke();

        // 操作制限解除
        IsInputLocked = false;
    }

    private async void EnterInitPhase()
    {
        Func<UniTask> openingEvents = () =>
        {
            // INITフェーズ時に条件満たした際に実行する処理の登録
            _mapManager.OnHqCountChanged += ValidateAndShowDialog;
            // BGMの再生
            _soundManager.PlayBGM();
            return UniTask.CompletedTask;
        };
        Func<UniTask> closedEvents = () =>
        {
            // インフォメーションの表示
            _infomationController.Open(initMessage);
            // チュートリアル開始
            _tutorialController.Begin(TutorialTiming.OnEnterInit);
            // 準備時間終了後の処理を登録
            _phaseTimer.OnTimerComplete += EnterActionPhase;
            return UniTask.CompletedTask;
        };
        await EnterPhase(Phase.INIT, openingEvents, closedEvents);
    }

    private async void EnterPreparationPhase()
    {
        Func<UniTask> openingEvents = () =>
        {
            // 選択中タイルの状態フラグを無効化し、タイル明滅をなくす
            _tileManager.DeactivateSelectedFlag();
            // ターン数の加算とUI更新
            Turn++;
            _uiManager.UpdateTurn(Turn);
            // BGMのセクション変更をリクエスト
            _soundManager.RequestSectionChangeBgm(Phase.PREPARATION);
            return UniTask.CompletedTask;
        };
        Func<UniTask> closedEvents = () =>
        {
            // タイマー開始
            _phaseTimer.Start(_timeLimit);
            // ステータスのリジェネ開始
            _playerManager.StartRegen();
            // 呼出中ユニットのタイマーを再開
            _callUnitTimerController.ResumeTimers();
            // 選択中フラグを有効化し、タイルを明滅させる。
            _tileManager.ActivateSelectedFlag();
            return UniTask.CompletedTask;
        };
        Func<UniTask> firstTutorialEvents = () =>
        {
            // 次のチュートリアルを表示
            _tutorialController.Begin(TutorialTiming.OnEnterPreparation);
            // フェーズタイマーの秒数設定のみ行っておく
            _phaseTimer.Start(_timeLimit);
            _phaseTimer.Pause();
            // ステータスのリジェネ開始
            _playerManager.StartRegen();
            // 呼出中ユニットのタイマーを再開
            _callUnitTimerController.ResumeTimers();
            return UniTask.CompletedTask;
        };
        Func<UniTask> secondTutorialEvents = () =>
        {
            // 次のチュートリアルを表示
            _tutorialController.Begin(TutorialTiming.OnEnterPreparation2nd);
            // フェーズタイマーの秒数設定のみ行っておく
            _phaseTimer.Start(_timeLimit);
            _phaseTimer.Pause();
            return UniTask.CompletedTask;
        };
        if (!_tutorialController.TutorialDict[TutorialTiming.OnEnterPreparation].isCompleted)
        {
            await EnterPhase(Phase.PREPARATION, openingEvents, firstTutorialEvents);
            return;
        }
        if (!_tutorialController.TutorialDict[TutorialTiming.OnEnterPreparation2nd].isCompleted)
        {
            await EnterPhase(Phase.PREPARATION, openingEvents, secondTutorialEvents);
            return;
        }
        await EnterPhase(Phase.PREPARATION, openingEvents, closedEvents);
    }

    public async void EnterActionPhase()
    {
        Func<UniTask> openingEvents = () =>
        {
            // 呼出中ユニットのタイマーを一時停止
            _callUnitTimerController.PauseTimers();
            // リジェネ停止
            _playerManager.StopRegen();
            // タイマーリセット
            _phaseTimer.Reset();
            // タイムラインの集計
            _timelineManager.SortAndCombineTimelines();
            // 各タイルの状態フラグを無効化し、タイル明滅をなくす
            _tileManager.DeactivateSelectedFlag();
            _tileManager.DeactivateTargetFlags();
            // BGMのセクション変更をリクエスト
            _soundManager.RequestSectionChangeBgm(Phase.ACTION);
            return UniTask.CompletedTask;
        };
        Func<UniTask> closedEvents = () =>
        {
            ProcessActionPhase();
            return UniTask.CompletedTask;
        };
        Func<UniTask> tutorialEvents = () =>
        {
            // チュートリアル用で先にタイムラインのUIを更新する。
            _timelineManager.RefreshCombinedTimelineView();
            // 次のチュートリアルを表示
            _tutorialController.Begin(TutorialTiming.OnEnterAction);
            return UniTask.CompletedTask;
        };
        if (!_tutorialController.TutorialDict[TutorialTiming.OnEnterAction].isCompleted)
        {
            await EnterPhase(Phase.ACTION, openingEvents, tutorialEvents);
            return;
        }
        await EnterPhase(Phase.ACTION, openingEvents, closedEvents);
    }

    private async void EnterGameOver()
    {
        Func<UniTask> openingEvents = () =>
        {
            // BGMのセクション変更をリクエスト
            _soundManager.RequestSectionChangeBgm(Phase.GAMEOVER);
            return UniTask.CompletedTask;
        };
        Func<UniTask> closedEvents = () =>
        {
            // 画面全体のオーバーレイ表示
            _uiManager.Overlay.Show();
            // ダイアログ表示
            _dialogController.Open(
                isConfirm: false,
                title: "Thank you for playing!",
                message: "Retry?",
                onConfirm: () =>
                {
                    string currentSceneName = SceneManager.GetActiveScene().name;
                    SceneManager.LoadScene(currentSceneName);
                }
            );
            return UniTask.CompletedTask;
        };
        await EnterPhase(Phase.GAMEOVER, openingEvents, closedEvents);
    }

    public void SwitchPhase(Phase phase)
    {
        currentPhase = phase;
        _uiManager.SwitchMenu(phase);
        _uiManager.UpdatePhase(phase.ToString());
    }

    /// <summary>
    /// タイムラインの攻撃実行（チュートリアルUnityEnvent参照用）
    /// </summary>
    public void OnStartProcessActionPhase()
    {
        ProcessActionPhase();
    }

    /// <summary>
    /// フェーズタイマーの再開（チュートリアルUnityEnvent参照用）
    /// </summary>
    public void OnResumePhaseTimer()
    {
        _phaseTimer.Start();
    }

    /// <summary>
    /// 全ての呼出中ユニットのタイマーを再開（UnityEvent参照用）
    /// </summary>
    public void OnCallUnitResumeTimers()
    {
        _callUnitTimerController.ResumeTimers();
    }
}
