using UnityEngine;
using Cysharp.Threading.Tasks;

public class StartGame : MonoBehaviour, IButtonAction
{
    [SerializeField] private GameScreenController _gameScreenController;
    // [SerializeField] private TutorialController _tutorialController;
    
    public void Execute()
    {
        _gameScreenController.PlayGame().Forget();
        // _tutorialController.FocusStart();
    }
}
