using System.Collections;
using UnityEngine;

/// <summary>
/// カメラの進行方向（一定間隔の位置差分）に対して斜め下へ画像Quadを表示・追従。
/// 低速時は追従を停止してブレを抑制（ヒステリシス有）。
/// </summary>
public class DiagonalDirectionImage : MonoBehaviour
{
    [Header("画像設定")]
    public Texture2D imageTexture;       // 表示画像
    [SerializeField] float size = 0.5f;  // Quad基本サイズ

    [Header("参照設定")]
    public Camera targetCamera;          // 対象カメラ（nullならCamera.main）

    [Header("オフセット設定")]
    public float forwardDistance = 2.5f; // 前方距離
    public float downOffset = 0.5f;      // 下方向（斜め“下”成分）
    public float sideOffset = -1.0f;      // 左右

    [Header("進行方向サンプリング")]
    [Tooltip("進行方向のサンプリング間隔（秒）")]
    public float sampleInterval = 0.125f; // 0.5や0.125も可

    [Header("追従の停止/再開（速度[m/s]）")]
    [Tooltip("この速度未満で追従停止")]
    public float stopSpeedThreshold = 0.4f;
    [Tooltip("この速度を超えると追従再開（停止より少し大きく）")]
    public float resumeSpeedThreshold = 0.5f;

    [Header("挙動調整")]
    public float followSpeed = 4f;         // 追従補間スピード
    public bool faceCamera = true;         // 常にカメラ方向を向く
    public bool lockYAxisOnly = false;     // 水平ビルボード
    public bool pauseRotationWhenStopped = false; // 停止中に回転も止める
    [Tooltip("裏表が反転するときに使用（回転計算後にY180度反転）")]
    public bool invertFacing = false;

    private GameObject imageObject;

    // サンプリング状態
    private Vector3 sampledPos;
    private float sampledTime;
    private float elapsedSinceSample;

    // 計算済みの進行方向・速度・追従状態
    private Vector3 lastComputedDir = Vector3.forward;
    private float lastComputedSpeed = 0f; // m/s
    private bool isFollowing = true;

    private int quadCounter = 0;


    void Start()
    {
        StartCoroutine(DelayedStart());
    }

    IEnumerator DelayedStart()
    {
        yield return new WaitForSeconds(2.0f);

        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null)
        {
            Debug.LogWarning("DiagonalDirectionImage: Cameraが見つかりません。");
            yield break;
        }

        CreateQuadWithImage();

        sampledPos = targetCamera.transform.position;
        sampledTime = Time.time;
        elapsedSinceSample = 0f;

        // ヒステリシスの関係を最低限担保
        if (resumeSpeedThreshold < stopSpeedThreshold)
            resumeSpeedThreshold = stopSpeedThreshold;
    }

    void Update()
    {
        if (imageObject == null || targetCamera == null) return;

        elapsedSinceSample += Time.deltaTime;
        if (elapsedSinceSample >= sampleInterval)
        {
            SampleDirectionAndSpeed();
        }

        UpdateImageTransform();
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
            Vector3 dirXZ = delta;
            dirXZ.y = 0f;
            if (dirXZ.sqrMagnitude > 0.0001f)
                lastComputedDir = dirXZ.normalized;

            // ヒステリシス付きの追従ON/OFF
            if (lastComputedSpeed < stopSpeedThreshold)
                isFollowing = false;
            else if (lastComputedSpeed > resumeSpeedThreshold)
                isFollowing = true;
        }

        sampledPos = currentPos;
        sampledTime = Time.time;
        elapsedSinceSample = 0f;
    }

    private void CreateQuadWithImage()
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        // // UIのレーザーをブロックしないよう、このQuadはヒット対象から外す
        // int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        // if (ignoreRaycastLayer >= 0) quad.layer = ignoreRaycastLayer;
        // var col = quad.GetComponent<Collider>();
        // if (col != null) Destroy(col);
        quad.tag = "AdObject";
        quadCounter++;
        quad.name = $"DiagonalQuad_{quadCounter}";

        var material = new Material(Shader.Find("Unlit/Texture"));
        material.mainTexture = imageTexture;
        quad.GetComponent<Renderer>().material = material;

        if (imageTexture != null)
        {
            float aspect = (float)imageTexture.width / imageTexture.height;
            quad.transform.localScale = new Vector3(1f, 1f / aspect, 1f);
        }
        quad.transform.localScale *= size;

        imageObject = quad;
    }

    private void UpdateImageTransform()
    {
        // --- 位置 ---
        if (isFollowing)
        {
            // 進行方向（フォールバック）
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

            imageObject.transform.position = Vector3.Lerp(
                imageObject.transform.position,
                targetPos,
                Time.deltaTime * followSpeed
            );
        }
        // isFollowing == false の場合は位置を維持（追従停止）

        // --- 回転 ---
        if (faceCamera && !(pauseRotationWhenStopped && !isFollowing))
        {
            if (lockYAxisOnly)
            {
                Vector3 lookTarget = new Vector3(
                    targetCamera.transform.position.x,
                    imageObject.transform.position.y,
                    targetCamera.transform.position.z
                );
                Quaternion rot = Quaternion.LookRotation(lookTarget - imageObject.transform.position);
                if (invertFacing) rot *= Quaternion.Euler(0f, 180f, 0f);
                imageObject.transform.rotation = Quaternion.Lerp(
                    imageObject.transform.rotation, rot, Time.deltaTime * followSpeed
                );
            }
            else
            {
                Quaternion rot = Quaternion.LookRotation(
                    targetCamera.transform.position - imageObject.transform.position
                );
                if (invertFacing) rot *= Quaternion.Euler(0f, 180f, 0f);
                imageObject.transform.rotation = Quaternion.Lerp(
                    imageObject.transform.rotation, rot, Time.deltaTime * followSpeed
                );
            }
        }
        // 回転もしない場合（pauseRotationWhenStopped && !isFollowing）は姿勢も保持
    }
}