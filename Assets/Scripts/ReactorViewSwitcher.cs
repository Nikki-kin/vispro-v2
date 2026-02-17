using UnityEngine;

public class ReactorViewSwitcher : MonoBehaviour
{
    public GameObject transparentReactor;
    public GameObject thermalReactor;

    void Start()
    {
        Debug.Log("ReactorViewSwitcher STARTED");
    }

    public void ShowTransparent()
    {
        Debug.Log("TRANSPARENT TAB CLICKED");
        transparentReactor.SetActive(true);
        thermalReactor.SetActive(false);
    }

    public void ShowThermal()
    {
        Debug.Log("THERMAL TAB CLICKED");
        transparentReactor.SetActive(false);
        thermalReactor.SetActive(true);
    }
}
