using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class StartGame : MonoBehaviour, IButtonAction
{
    [SerializeField] private GameScreenController _gameScreenController;
    
    public void Execute()
    {
        _gameScreenController.PlayGame().Forget();
    }
}
