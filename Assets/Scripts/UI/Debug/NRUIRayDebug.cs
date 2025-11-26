using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class NRUIRayDebug : MonoBehaviour
{
    [Header("必須")]
    [SerializeField] private Camera eventCamera;              // Canvas の Event Camera（CenterCamera）
    [SerializeField] private GraphicRaycaster graphicRaycaster; // Canvas に付いているもの
    [SerializeField] private Transform rayOrigin;             // NRInput の Right/ControllerTracker/LaserRaycaster など
    [SerializeField] private float rayDistance = 10f;

    [Header("オプション")]
    [SerializeField] private LayerMask physicsMask = ~0;      // 物理確認用（不要なら無視）

    private readonly List<RaycastResult> _results = new();
private float logTimer = 0f;

    // 対象CanvasのRectTransform（平面）を取得
    private RectTransform CanvasRect => graphicRaycaster ? graphicRaycaster.GetComponent<RectTransform>() : null;

    void Reset()
    {
        eventCamera = Camera.main;
        graphicRaycaster = FindObjectOfType<GraphicRaycaster>();
    }

    void Update()
    {
        if (eventCamera == null || graphicRaycaster == null || rayOrigin == null) return;

        logTimer += Time.deltaTime;
        if (logTimer < 0.33f) return;
        logTimer = 0f;

        // まずワールドの前方にレイを飛ばし、Canvas平面との正確な交点から画面座標を作る
        var worldRay = new Ray(rayOrigin.position, rayOrigin.forward);
        Vector2 screenPos;

        // Canvas の表面（RectTransform の +Z 方向）と交差させてズレを無くす
        var rect = CanvasRect;
        bool usedCanvasIntersection = false;
        if (rect != null)
        {
            var plane = new Plane(rect.forward, rect.position);
            if (plane.Raycast(worldRay, out float enter))
            {
                Vector3 worldPoint = worldRay.GetPoint(enter);
                screenPos = RectTransformUtility.WorldToScreenPoint(eventCamera, worldPoint);
                usedCanvasIntersection = true;
            }
            else
            {
                // 交差が取れない場合はフォールバック
                Vector3 probePoint = rayOrigin.position + rayOrigin.forward * rayDistance;
                screenPos = eventCamera.WorldToScreenPoint(probePoint);
            }
        }
        else
        {
            // RectTransform が取れない場合のフォールバック
            Vector3 probePoint = rayOrigin.position + rayOrigin.forward * rayDistance;
            screenPos = eventCamera.WorldToScreenPoint(probePoint);
        }

        // GraphicRaycaster で UI をヒット検出
        var ped = new PointerEventData(EventSystem.current) { position = screenPos };
        _results.Clear();
        graphicRaycaster.Raycast(ped, _results);

        if (_results.Count > 0)
        {
            // 一番手前のUIを表示
            Debug.Log($"[NRUIRayDebug] UI Hits: {_results.Count}, Top={_results[0].gameObject.name}");
        }
        else
        {
            Debug.Log("[NRUIRayDebug] UI Hits: 0 (Graphic 経路に当たっていません)");
        }
    }
}

/*
【スクリプト概要】
- NRPointerRaycaster を使わず、GraphicRaycaster だけで「UIに当たるか」を毎フレで検査します。
- これで UI 側（EventCamera/CullingMask/背面向き/ブロッカー等）の問題を切り分け可能。

【Unity上での使用方法】
1) 空の GameObject に本スクリプトをアタッチ。
2) EventCamera に「Canvas の Event Camera（CenterCamera）」を割り当て。
3) GraphicRaycaster にテスト対象 Canvas のものを割り当て。
4) RayOrigin に Right/ControllerTracker/LaserRaycaster など “狙う手” を割り当て。
5) 再生して Console を確認。
   - "UI Hits: N>0" と出れば UI 側は生きています。
   - "UI Hits: 0" のままなら、Canvasの向き/背面/レイヤ/カメラCulling などを見直します。
*/