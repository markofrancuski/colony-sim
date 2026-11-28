using UnityEngine;

public class Bootstrapper : MonoBehaviour
{

    //public SaveManager SaveManager;

    private void Awake()
    {
        ServiceLocator.Clear();
        //ServiceLocator.Register(SaveManager);
        //SaveManager.Initialize();
    }
}
