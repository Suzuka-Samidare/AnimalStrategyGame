using UnityEngine;

public class NextTutorial : MonoBehaviour, IButtonAction
{
    [SerializeField] private TutorialController _tutorialController;

    public void Execute()
    {
        _tutorialController.Next();
    }
}
