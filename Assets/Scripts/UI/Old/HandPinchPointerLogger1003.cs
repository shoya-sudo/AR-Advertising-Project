using System;
using System.Reflection;
using UnityEngine;
using NRKernal;                 // XREAL / NRSDK

public class HandPinchPointerLogger1003 : MonoBehaviour
{
    [Header("レーザーポインタ（NRPointerRaycaster）")]
    [SerializeField] private NRPointerRaycaster raycaster;   // Right > ControllerTracker > LaserRaycaster を割当

    [Header("Raycast フォールバック（任意）")]
    [SerializeField] private Transform laserOrigin;          // 例: NRInput/Right/ControllerTracker/Laser
    [SerializeField] private float rayDistance = 20f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("入力設定")]
    [SerializeField, Range(0f, 1f)] private float pinchThreshold = 0.8f;
    [SerializeField] private HandEnum hand = HandEnum.RightHand;             // 右手ピンチ
    [SerializeField] private ControllerButton clickButton = ControllerButton.TRIGGER; // スマホ側のクリック（既定: Trigger）

    private bool wasPinching;

    // ---------- Hand(ピンチ) 検出：SDK差異を吸収 ----------
    private bool IsPinchingDynamic(object handState)
    {
        if (handState == null) return false;
        var t = handState.GetType();

        // bool IsPinching / isPinching
        var propIsPinching = t.GetProperty("IsPinching") ?? t.GetProperty("isPinching");
        if (propIsPinching != null && propIsPinching.PropertyType == typeof(bool))
            return (bool)propIsPinching.GetValue(handState);

        // float pinchStrength / PinchStrength
        var propPinchStrength = t.GetProperty("pinchStrength") ?? t.GetProperty("PinchStrength");
        if (propPinchStrength != null)
        {
            float v = Convert.ToSingle(propPinchStrength.GetValue(handState));
            return v > pinchThreshold;
        }

        // enum currentGesture / Gesture が "Pinch"
        var propGesture = t.GetProperty("currentGesture") ?? t.GetProperty("Gesture");
        if (propGesture != null)
        {
            var val = propGesture.GetValue(handState);
            if (val != null && val.ToString().IndexOf("Pinch", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    // ---------- Pointer 先ヒットの GameObject を取得（NRPointerRaycaster or Raycast） ----------
    private bool TryGetPointedObject(out GameObject go)
    {
        go = null;

        // 1) NRPointerRaycaster 経由（FirstRaycastResult がメソッド/プロパティどちらでもOK）
        if (raycaster != null)
        {
            try
            {
                var t = raycaster.GetType();
                object result = null;

                var mi = t.GetMethod("FirstRaycastResult", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (mi != null && mi.GetParameters().Length == 0)
                    result = mi.Invoke(raycaster, null);
                else
                {
                    var pi = t.GetProperty("FirstRaycastResult", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (pi != null) result = pi.GetValue(raycaster);
                }

                if (result != null)
                {
                    var goProp = result.GetType().GetProperty("gameObject");
                    if (goProp != null)
                    {
                        go = goProp.GetValue(result) as GameObject;
                        if (go != null) return true;
                    }
                }
            }
            catch { /* no-op: フォールバックへ */ }
        }

        // 2) Transform から直接 Raycast（フォールバック）
        if (laserOrigin != null)
        {
            if (Physics.Raycast(laserOrigin.position, laserOrigin.forward,
                                out RaycastHit hit, rayDistance, hitLayers, QueryTriggerInteraction.Ignore))
            {
                go = hit.collider.gameObject;
                return true;
            }
        }

        return false;
    }

    void Update()
    {
        // Hand: Just Pinch
        var handState = NRInput.Hands.GetHandState(hand);
        bool isPinching = IsPinchingDynamic(handState);
        bool justPinched = (!wasPinching && isPinching);

        // Controller(スマホ): クリック（Just Click）
        bool justClicked = false;
        try
        {
            // スマホをコントローラとして使う時の“クリック”に相当
            justClicked = NRInput.GetButtonDown(clickButton);
        }
        catch { /* ControllerButton が無い等の環境では無視 */ }

        if (justPinched || justClicked)
        {
            if (TryGetPointedObject(out var target))
            {
                Debug.Log($"Clicked object: {target.name} (via {(justPinched ? "Pinch" : "Controller")})");
            }
            else
            {
                Debug.Log($"Clicked, but no object hit. (via {(justPinched ? "Pinch" : "Controller")})");
            }
        }

        wasPinching = isPinching;
    }
}