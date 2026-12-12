using GridSystem;
using UnityEngine;

public class Bootstrapper : MonoBehaviour
{
    //public SaveManager SaveManager;
    public GridSystem.GridGenerator GridSystem;

    private void Awake()
    {
        ServiceLocator.Clear();
        ServiceLocator.Register(GridSystem);
        //ServiceLocator.Register(SaveManager);
        //SaveManager.Initialize();
    }
}
