using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// World Space Canvas をカメラの進行方向（一定間隔サンプリング）に基づいて、
/// 前方・上下・左右オフセット位置に追従配置する。
/// 低速時は追従を停止し（ヒステリシス有）、回転もオプションで停止できる。
/// </summary>
[DisallowMultipleComponent]
public class WorldSpaceCanvasFollower : MonoBehaviour
{
    [Header("参照設定")]
    [Tooltip("対象カメラ（nullならCamera.main）")]
    public Camera targetCamera;
    [Tooltip("このスクリプトを付けたオブジェクトのCanvas。未指定なら自動取得")]
    public Canvas targetCanvas;

    [Header("Canvas設定（自動調整）")]
    [Tooltip("自動で Render Mode を World Space に切り替える")]
    public bool forceWorldSpace = true;
    [Tooltip("Canvas.worldCamera を targetCamera に自動設定")]
    public bool setWorldCamera = true;

    [Header("開始遅延（秒）")]
    [Tooltip("起動直後の初期化競合を避けるための待ち時間")]
    public float startDelay = 0.5f;

    [Header("オフセット設定")]
    [Tooltip("前方距離（m）")]
    public float forwardDistance = 2.0f;
    [Tooltip("下方向のオフセット（m）")]
    public float downOffset = 0.5f;
    [Tooltip("左右のオフセット（+右 / -左）（m）")]
    public float sideOffset = 0.0f;

    [Header("進行方向サンプリング")]
    [Tooltip("進行方向サンプリング間隔（秒）")]
    public float sampleInterval = 0.125f;

    [Header("追従の停止/再開（速度[m/s]）")]
    [Tooltip("この速度未満で追従を停止")]
    public float stopSpeedThreshold = 0.4f;
    [Tooltip("この速度を超えると追従を再開（停止より少し大きめに）")]
    public float resumeSpeedThreshold = 0.5f;

    [Header("挙動調整")]
    [Tooltip("位置・回転の補間スピード")]
    public float followSpeed = 4f;
    [Tooltip("常にCanvasをカメラ方向へ向ける")]
    public bool faceCamera = true;
    [Tooltip("Y軸のみでビルボード回転（水平向き）")]
    public bool lockYAxisOnly = false;
    [Tooltip("追従停止中は回転も停止する")]
    public bool pauseRotationWhenStopped = false;
    [Tooltip("反転フラグ（回転計算後にYを180度反転）")]
    public bool invertFacing = true;

    [Header("デバッグ表示")]
    public bool debugLog = false;

    // サンプリング状態
    private Vector3 sampledPos;
    private float sampledTime;
    private float elapsedSinceSample;

    // 計算済みの進行方向・速度・追従状態
    private Vector3 lastComputedDir = Vector3.forward;
    private float lastComputedSpeed = 0f; // m/s
    private bool isFollowing = true;

    private Transform tr;            // CanvasのTransform（RectTransformでもOK）
    private bool isInitialized = false;

    private void Reset()
    {
        targetCanvas = GetComponent<Canvas>();
    }

    private void OnValidate()
    {
        if (resumeSpeedThreshold < stopSpeedThreshold)
            resumeSpeedThreshold = stopSpeedThreshold;

        if (forceWorldSpace && targetCanvas != null && targetCanvas.renderMode != RenderMode.WorldSpace)
            targetCanvas.renderMode = RenderMode.WorldSpace;
    }

    private void Awake()
    {
        tr = transform;
        if (targetCanvas == null) targetCanvas = GetComponent<Canvas>();
    }

    private void Start()
    {
        StartCoroutine(InitRoutine());
    }

    private IEnumerator InitRoutine()
    {
        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null)
        {
            Debug.LogWarning("[WorldSpaceCanvasFollower] Cameraが見つかりません。");
            yield break;
        }

        if (targetCanvas == null) targetCanvas = GetComponent<Canvas>();
        if (targetCanvas == null)
        {
            Debug.LogWarning("[WorldSpaceCanvasFollower] Canvasが見つかりません。");
            yield break;
        }

        if (forceWorldSpace && targetCanvas.renderMode != RenderMode.WorldSpace)
            targetCanvas.renderMode = RenderMode.WorldSpace;

        if (setWorldCamera)
            targetCanvas.worldCamera = targetCamera;

        sampledPos = targetCamera.transform.position;
        sampledTime = Time.time;
        elapsedSinceSample = 0f;

        isInitialized = true;
    }

    private void Update()
    {
        if (!isInitialized || targetCamera == null) return;

        elapsedSinceSample += Time.deltaTime;
        if (elapsedSinceSample >= sampleInterval)
        {
            SampleDirectionAndSpeed();
        }

        UpdateCanvasTransform();
    }

    /// <summary>
    /// sampleIntervalごとに進行方向と速度を更新し、追従ON/OFFを判定
    /// </summary>
    private void SampleDirectionAndSpeed()
    {
        Vector3 currentPos = targetCamera.transform.position;
        float dt = Time.time - sampledTime;

        if (dt > Mathf.Epsilon)
        {
            Vector3 delta = currentPos - sampledPos;
            lastComputedSpeed = delta.magnitude / dt; // m/s

            // XZ平面で方向算出（必要に応じてYも使うならこの制限を外す）
            Vector3 dirXZ = delta; dirXZ.y = 0f;
            if (dirXZ.sqrMagnitude > 0.0001f)
                lastComputedDir = dirXZ.normalized;

            // ヒステリシス判定
            if (lastComputedSpeed < stopSpeedThreshold)
                isFollowing = false;
            else if (lastComputedSpeed > resumeSpeedThreshold)
                isFollowing = true;

            if (debugLog)
                Debug.Log($"[WorldSpaceCanvasFollower] v={lastComputedSpeed:F2} m/s, follow={isFollowing}");
        }

        sampledPos = currentPos;
        sampledTime = Time.time;
        elapsedSinceSample = 0f;
    }

    private void UpdateCanvasTransform()
    {
        // --- 位置 ---
        if (isFollowing)
        {
            // 進行方向（fallback: camera.forward の水平成分）
            Vector3 dir = lastComputedDir;
            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = targetCamera.transform.forward;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f) dir.Normalize();
            }

            Vector3 sideDir = Vector3.Cross(Vector3.up, dir).normalized;

            Vector3 targetPos =
                targetCamera.transform.position +
                dir * forwardDistance +
                (-Vector3.up * downOffset) +
                (sideDir * sideOffset);

            tr.position = Vector3.Lerp(tr.position, targetPos, Time.deltaTime * followSpeed);
        }
        // isFollowing == false の場合は位置維持（追従停止）

        // --- 回転 ---
        if (faceCamera && !(pauseRotationWhenStopped && !isFollowing))
        {
            if (lockYAxisOnly)
            {
                // Y固定のビルボード
                Vector3 lookTarget = new Vector3(
                    targetCamera.transform.position.x,
                    tr.position.y,
                    targetCamera.transform.position.z
                );
                Quaternion rot = Quaternion.LookRotation(lookTarget - tr.position);
                if (invertFacing) rot *= Quaternion.Euler(0f, 180f, 0f);
                tr.rotation = Quaternion.Lerp(tr.rotation, rot, Time.deltaTime * followSpeed);
            }
            else
            {
                // 完全にカメラへ向ける
                Quaternion rot = Quaternion.LookRotation(targetCamera.transform.position - tr.position);
                if (invertFacing) rot *= Quaternion.Euler(0f, 180f, 0f);
                tr.rotation = Quaternion.Lerp(tr.rotation, rot, Time.deltaTime * followSpeed);
            }
        }
        // 回転もしない場合（pauseRotationWhenStopped && !isFollowing）は姿勢を保持
    }
}

/*
=======================
概要
=======================
World Space Canvas を、カメラの「進行方向」に基づく前方位置へ置き続けるフォロワースクリプト。
速度が閾値未満のときは追従を止め、再度早く動き出したら追従を再開（ヒステリシス）。
前方・上下・左右のオフセット、回転の挙動（水平ビルボード/反転/停止中は回転も止める）、補間スピードなどを設定可能。
DiagonalDirectionImage と同様の操作感で Canvas 用に最適化。

=======================
Unity上での使用方法
=======================
1) シーン内に「World Space」の Canvas を用意する（推奨）
   - Canvas の Render Mode を「World Space」に。
   - 目安として RectTransform のスケールは 0.001〜0.02 程度（プロジェクト基準に合わせて調整）。
   - GraphicRaycaster が付いていることを確認（UIクリックが必要な場合）。

2) このスクリプト `WorldSpaceCanvasFollower.cs` を Canvas のルートオブジェクトにアタッチする。
   - インスペクタの Target Canvas にその Canvas を指定（未指定でも自動取得）。
   - Target Camera は未指定なら Camera.main を利用。

3) 必要に応じて以下を調整：
   - forwardDistance / downOffset / sideOffset：配置のオフセット
   - sampleInterval：進行方向のサンプリング間隔
   - stopSpeedThreshold / resumeSpeedThreshold：追従停止・再開の速度閾値
   - followSpeed：位置・回転の補間スピード
   - faceCamera / lockYAxisOnly / pauseRotationWhenStopped / invertFacing：回転の挙動
   - forceWorldSpace / setWorldCamera：Canvasの自動設定（オンのままでOK）

4) NRSDK などのUIレイキャストを用いる場合
   - Canvas の Layer を UI 系に合わせ、Raycaster/Mask を適切に設定する。
   - World Space Canvas の距離とスケールがレイに届く範囲か確認。

5) 動作のコツ
   - 起動順や初期化競合を避ける必要がある場合は「開始遅延」を増やす。
   - 水平方向のビルボード回転にしたい場合は「Lock Y Axis Only」をオンに。

*/