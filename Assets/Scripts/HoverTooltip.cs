using UnityEngine;
using UnityEngine.EventSystems;

public class HoverTooltip : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    public GameObject tooltipPanel;

    public void OnPointerEnter(PointerEventData eventData)
    {
        Debug.Log("HOVER ENTER on info icon");
        tooltipPanel.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Debug.Log("HOVER EXIT on info icon");
        tooltipPanel.SetActive(false);
    }
}