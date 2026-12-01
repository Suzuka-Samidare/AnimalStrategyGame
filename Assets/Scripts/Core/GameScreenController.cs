using UnityEngine;
using Cysharp.Threading.Tasks;

public class GameScreenController : MonoBehaviour
{
    [SerializeField] private VisibilityController _titleScreen;
    [SerializeField] private VisibilityController _playScreen;

    private void Start()
    {
        _titleScreen.Show();
        _playScreen.Hide();
    }

    public async UniTask PlayGame()
    {
        _titleScreen.Hide();
        _playScreen.Show();

        await GameManager.Instance.Initialize();
    }
}
