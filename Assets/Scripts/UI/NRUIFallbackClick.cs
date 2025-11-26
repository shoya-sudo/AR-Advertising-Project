using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NRKernal;

public class NRUIFallbackClick : MonoBehaviour
{
    [Header("必須")]
    [SerializeField] private Camera eventCamera;                // CenterCamera
    [SerializeField] private GraphicRaycaster graphicRaycaster; // Canvas のもの
    [SerializeField] private Transform rayOrigin;               // 右手レーザーの Transform

    [Header("入力（どれかでクリック）")]
    [SerializeField] private ControllerButton clickButton = ControllerButton.TRIGGER;
    [SerializeField, Range(0f, 1f)] private float pinchThreshold = 0.8f;

    [Header("挙動")]
    [SerializeField] private float probeDistance = 10f;

    private readonly List<RaycastResult> _hits = new();
    private bool wasPinching;

    // 対象CanvasのRectTransform（平面）を取得
    private RectTransform CanvasRect => graphicRaycaster ? graphicRaycaster.GetComponent<RectTransform>() : null;

    void Update()
    {
        if (eventCamera == null || graphicRaycaster == null || rayOrigin == null) return;

        // クリック入力（コントローラ）
        bool justClicked = false;
        try { justClicked = NRInput.GetButtonDown(clickButton); } catch { }

        // クリック入力（ハンド・ピンチ）
        bool justPinched = false;
        var right = NRInput.Hands.GetHandState(HandEnum.RightHand);
        if (right != null)
        {
            float pinch = 0f;
            var t = right.GetType().GetProperty("PinchStrength") ?? right.GetType().GetProperty("pinchStrength");
            if (t != null) pinch = System.Convert.ToSingle(t.GetValue(right));
            bool isPinching = pinch > pinchThreshold;
            justPinched = (!wasPinching && isPinching);
            wasPinching = isPinching;
        }

        if (!(justClicked || justPinched)) return;

        // レイ→Canvas平面との交差→画面座標（見た目と一致）
        Vector2 screenPos = ComputeScreenPointOnCanvasPlane();
        var ped = new PointerEventData(EventSystem.current) { position = screenPos };
        _hits.Clear();
        graphicRaycaster.Raycast(ped, _hits);

        if (_hits.Count == 0)
        {
            Debug.Log("[NRUIFallbackClick] UIなし");
            return;
        }

        var top = _hits[0].gameObject;

        // Button 等の親にあるハンドラまで到達させる：まず対象ハンドラを親方向に検索
        var downTarget = ExecuteEvents.GetEventHandler<IPointerDownHandler>(top) ?? top;
        var clickTarget = ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) ?? top;
        var upTarget = ExecuteEvents.GetEventHandler<IPointerUpHandler>(top) ?? top;

        // 強制Click（階層を遡って見つけたターゲットへ発火）
        ExecuteEvents.Execute<IPointerDownHandler>(downTarget, ped, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute<IPointerClickHandler>(clickTarget, ped, ExecuteEvents.pointerClickHandler);
        ExecuteEvents.Execute<IPointerUpHandler>(upTarget, ped, ExecuteEvents.pointerUpHandler);

        Debug.Log($"[NRUIFallbackClick] Force Click -> top:{top.name}, handled:{clickTarget.name}");
    }

    private Vector2 ComputeScreenPointOnCanvasPlane()
    {
        Ray worldRay = new Ray(rayOrigin.position, rayOrigin.forward);
        var rect = CanvasRect;
        if (rect != null)
        {
            var plane = new Plane(rect.forward, rect.position);
            if (plane.Raycast(worldRay, out float enter))
            {
                Vector3 worldPoint = worldRay.GetPoint(enter);
                return RectTransformUtility.WorldToScreenPoint(eventCamera, worldPoint);
            }
        }
        // 交差が取れないときのフォールバック（従来動作）
        Vector3 probe = rayOrigin.position + rayOrigin.forward * probeDistance;
        return eventCamera.WorldToScreenPoint(probe);
    }
}

    /*
    【スクリプト概要】
    - NRInputModule を通さず、GraphicRaycaster の結果に対して Click を「手動発火」します。
    - これでクリックが通るなら、問題は NRInputModule/NRPointerRaycaster 側に限定できます。
    - 当面の暫定実装としても使えます（後でNR経路に戻せます）。

    【Unity上での使用方法】
    1) 空の GameObject に本スクリプトをアタッチ。
    2) EventCamera＝CenterCamera、GraphicRaycaster＝対象Canvasのもの、RayOrigin＝右手レーザー を割り当て。
    3) 再生して、コントローラのトリガー or 右手ピンチで UI が反応するか確認。
    */

    /// <summary>
    /// レイと Canvas 平面の正確な交点をスクリーン座標に変換（ズレ解消）
    /// </summary>