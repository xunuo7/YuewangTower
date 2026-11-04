using UnityEngine;

public class InputButton : MonoBehaviour
{
    public GameObject MenuPanel;

    public void InterGame()
    {
        MenuPanel.SetActive(false);
    }
}
