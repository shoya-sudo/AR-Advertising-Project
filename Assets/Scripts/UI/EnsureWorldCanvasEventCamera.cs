using UnityEngine;

[DefaultExecutionOrder(-100)]
public class EnsureWorldCanvasEventCamera : MonoBehaviour
{
    void Awake()
    {
        var canvas = GetComponent<Canvas>();
        if (canvas == null || canvas.renderMode != RenderMode.WorldSpace) return;

        if (canvas.worldCamera == null)
        {
            // 最優先：MainCamera
            var cam = Camera.main;
            if (cam == null)
            {
                // 予備：名前に Center を含むカメラを探す（NRSDK想定）
                foreach (var c in FindObjectsOfType<Camera>())
                {
                    if (c.enabled && c.name.ToLower().Contains("center")) { cam = c; break; }
                }
            }
            if (cam != null) canvas.worldCamera = cam;
        }

        // 念のため：EventCamera が UI を描画できるように
        if (canvas.worldCamera != null)
        {
            var mask = canvas.worldCamera.cullingMask;
            mask |= 1 << LayerMask.NameToLayer("UI"); // UIレイヤーを含める
            canvas.worldCamera.cullingMask = mask;
        }
    }
}
/*
【使い方】
- World Space Canvas の同じオブジェクトにアタッチ。
- カメラに "MainCamera" タグを付けるのがベスト。なければ "Center" を含むカメラを自動検出します。
*/