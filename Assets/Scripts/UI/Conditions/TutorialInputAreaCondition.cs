using UnityEngine;

public class TutorialInputAreaCondition : MonoBehaviour, IButtonCondition
{
    [SerializeField] private TutorialController _tutorialController;

    public bool CanInteract()
    {
        if (!_tutorialController.IsTutorialActive) return false;

        if (_tutorialController.CurrentStep == null) return false;

        if (_tutorialController.CurrentStep.advanceOnTarget) return false;

        return true;
    }
}
