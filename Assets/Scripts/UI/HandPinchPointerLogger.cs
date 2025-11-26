using System;
using System.Reflection;
using UnityEngine;
using NRKernal;                 // XREAL / NRSDK

public class HandPinchPointerLogger : MonoBehaviour
{
    [Header("レーザーポインタ（NRPointerRaycaster）")]
    [SerializeField] private NRPointerRaycaster raycaster;   // Right > ControllerTracker > LaserRaycaster を割当

    [Header("Raycast フォールバック（任意）")]
    [SerializeField] private Transform laserOrigin;          // 例: NRInput/Right/ControllerTracker/Laser（コントローラ用）
    [SerializeField] private Transform handRayOrigin;        // 例: NRInput/Right/NRHand_R/Index/Tip など（ハンド用）
    [SerializeField] private float rayDistance = 20f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("入力設定")]
    [SerializeField, Range(0f, 1f)] private float pinchThreshold = 0.8f;
    [SerializeField] private HandEnum hand = HandEnum.RightHand;             // 右手ピンチ
    [SerializeField] private ControllerButton clickButton = ControllerButton.TRIGGER; // スマホ側のクリック（既定: Trigger）

    [Header("入力補助（任意）")]
    [SerializeField] private bool acceptAnyControllerButton = true; // 任意: どのボタンでもクリック扱い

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

    private bool IsTrackedDynamic(object handState)
    {
        if (handState == null) return false;
        var t = handState.GetType();
        var prop = t.GetProperty("IsTracked") ?? t.GetProperty("isTracked") ?? t.GetProperty("valid") ?? t.GetProperty("IsValid");
        if (prop != null && prop.PropertyType == typeof(bool))
            return (bool)prop.GetValue(handState);
        return true; // 情報が無い環境では存在=追跡中とみなす
    }

    private object GetCurrentHandState()
    {
        if (hand == HandEnum.RightHand || hand == HandEnum.LeftHand)
            return NRInput.Hands.GetHandState(hand);

        var right = NRInput.Hands.GetHandState(HandEnum.RightHand);
        var left  = NRInput.Hands.GetHandState(HandEnum.LeftHand);
        if (IsTrackedDynamic(right)) return right;
        if (IsTrackedDynamic(left))  return left;
        return right ?? left; // どちらか存在する方
    }

    // ---------- Pointer 先ヒットの GameObject を取得（Transform 基準の毎回 Raycast） ----------
    private bool TryGetPointedObject(out GameObject go)
    {
        go = null;

        Transform origin = null;
        if (raycaster != null && raycaster.isActiveAndEnabled && raycaster.gameObject.activeInHierarchy)
            origin = raycaster.transform;
        if (origin == null && handRayOrigin != null && handRayOrigin.gameObject.activeInHierarchy)
            origin = handRayOrigin;
        if (origin == null && laserOrigin != null && laserOrigin.gameObject.activeInHierarchy)
            origin = laserOrigin;
        if (origin == null && Camera.main != null)
            origin = Camera.main.transform;
        if (origin == null) return false;

        if (Physics.Raycast(origin.position, origin.forward,
                            out RaycastHit hit, rayDistance, hitLayers, QueryTriggerInteraction.Ignore))
        {
            go = hit.collider.gameObject;
            return true;
        }
        return false;
    }

    private bool GetPreferredButtonDown(ControllerButton button)
    {
        try { return NRInput.GetButtonDown(button); }
        catch { return false; }
    }

    private bool TryGetAnyButtonDown(out ControllerButton pressed)
    {
        pressed = default;
        try
        {
            foreach (ControllerButton cb in Enum.GetValues(typeof(ControllerButton)))
            {
                if (NRInput.GetButtonDown(cb))
                {
                    pressed = cb;
                    return true;
                }
            }
        }
        catch { }
        return false;
    }

    void Update()
    {
        // Hand: Just Pinch
        var handState = GetCurrentHandState();
        bool isPinching = IsPinchingDynamic(handState);
        bool justPinched = (!wasPinching && isPinching);

        // Controller(スマホ): クリック（Just Click）
        bool justClicked = GetPreferredButtonDown(clickButton);
        ControllerButton detected = clickButton;
        if (!justClicked && acceptAnyControllerButton)
        {
            if (TryGetAnyButtonDown(out var anyPressed))
            {
                justClicked = true;
                detected = anyPressed;
            }
        }

        if (justPinched || justClicked)
        {
            if (TryGetPointedObject(out var target))
            {
                if (justPinched)
                    Debug.Log($"Clicked object: {target.name} (via Pinch)");
                else
                    Debug.Log($"Clicked object: {target.name} (via Controller: {detected})");
            }
            else
            {
                if (justPinched)
                    Debug.Log("Clicked, but no object hit. (via Pinch)");
                else
                    Debug.Log($"Clicked, but no object hit. (via Controller: {detected})");
            }
        }

        wasPinching = isPinching;
    }
}