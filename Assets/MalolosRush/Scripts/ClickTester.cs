using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// TEMPORARY diagnostic script. Attach to RetryButton to test if
/// raw pointer clicks are reaching this object at all, bypassing
/// the Button component entirely. Delete once the real issue is found.
/// </summary>
public class ClickTester : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
{
    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log("CLICK TESTER: Pointer click DETECTED on " + gameObject.name);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Debug.Log("CLICK TESTER: Pointer entered " + gameObject.name);
    }
}
