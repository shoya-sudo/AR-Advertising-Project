using UnityEngine;
using UnityEngine.EventSystems;

public class UiDebugEvents : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public void OnPointerEnter(PointerEventData eventData)
    {
        Debug.Log($"[UI] PointerEnter: {name}");
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log($"[UI] PointerClick: {name}");
    }
}
/*
【概要】UIイベントが届いているかのデバッグ。
【使い方】クリックしたい Button（または Image）にアタッチして Play。
*/