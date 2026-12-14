using UnityEngine;

public class CheckTutorial : MonoBehaviour, IButtonAction
{
    [SerializeField] private TutorialController _tutorialController;

    public void Execute()
    {
        // チュートリアル表示をアクティブにしていない場合は処理終了
        if (!_tutorialController.IsTutorialActive) return;

        _tutorialController.ShouldShowNextTutorialOnButtonClick(this.gameObject);
    }
}
