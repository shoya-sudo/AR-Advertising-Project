using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// カメラの進行方向（移動ベクトル）に対して斜め下へ画像Quadを表示・追従させるスクリプト
/// - 元機能（Quad生成、サイズ指定、追従速度等）を維持
/// - 進行方向はカメラ座標の変化量から検知。移動が少ないときはカメラのforwardを使う
/// </summary>
public class DiagonalDirectionImage_old : MonoBehaviour
{
    [Header("画像設定")]
    public Texture2D imageTexture;      // インスペクタで設定する画像
    [SerializeField] float size = 0.5f; // Quadの基本サイズ

    [Header("参照設定")]
    public Camera targetCamera;         // 対象カメラ（nullならCamera.main）

    [Header("オフセット設定")]
    public float forwardDistance = 2.5f;   // 前方距離
    public float downOffset = 0.5f;        // 下方向オフセット（斜め“下”の要素）
    public float sideOffset = 0.0f;        // 左右オフセット（必要なら使用）

    [Header("進行方向検知")]
    public float speedThreshold = 0.01f;   // この速度以下は進行方向とみなさず、カメラforwardを使用
    public float followSpeed = 5f;         // 追従速度（大きいほど速い）

    [Header("回転設定")]
    public bool faceCamera = true;         // カメラ向きに回転するか
    public bool lockYAxisOnly = false;     // Y軸のみ回転（水平ビルボード）

    GameObject imageObject;
    Vector3 lastCameraPosition;

    void Start()
    {
        StartCoroutine(DelayedStart());
    }

    IEnumerator DelayedStart()
    {
        yield return new WaitForSeconds(2.0f);

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera == null)
        {
            Debug.LogWarning("DiagonalDirectionImage: Cameraが見つかりません。");
            yield break;
        }

        CreateQuadWithImage();
        lastCameraPosition = targetCamera.transform.position;
    }

    void Update()
    {
        if (imageObject == null || targetCamera == null) return;

        UpdateImagePosition();
        lastCameraPosition = targetCamera.transform.position;
    }

    private void CreateQuadWithImage()
    {
        // Quadオブジェクトを生成
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);

        // マテリアルを作成して画像を適用
        Material material = new Material(Shader.Find("Unlit/Texture"));
        material.mainTexture = imageTexture;
        quad.GetComponent<Renderer>().material = material;

        // アスペクト比に基づいてQuadのサイズを調整
        if (imageTexture != null)
        {
            float aspectRatio = (float)imageTexture.width / imageTexture.height;
            quad.transform.localScale = new Vector3(1f, 1f / aspectRatio, 1f);
        }

        // サイズを指定した値にする
        quad.transform.localScale *= size;

        imageObject = quad;
    }

    void UpdateImagePosition()
    {
        // カメラの移動方向を計算
        Vector3 currentCamPos = targetCamera.transform.position;
        Vector3 moveDir = (currentCamPos - lastCameraPosition) / Mathf.Max(Time.deltaTime, 0.0001f);

        // 一定速度以下ならカメラのforward（水平投影）を使用
        Vector3 directionXZ;
        if (moveDir.magnitude < speedThreshold)
        {
            directionXZ = targetCamera.transform.forward;
        }
        else
        {
            directionXZ = moveDir;
        }

        // XZ平面上に投影して正規化（斜め下の演出は別パラメータで行う）
        directionXZ.y = 0f;
        if (directionXZ.sqrMagnitude < 0.0001f)
        {
            // 万が一XZがゼロに近い場合もforwardを使う
            directionXZ = targetCamera.transform.forward;
            directionXZ.y = 0f;
        }
        directionXZ.Normalize();

        // 横方向オフセットが必要なら、XZ平面の法線（世界のY）との外積で横方向を算出
        Vector3 sideDir = Vector3.Cross(Vector3.up, directionXZ).normalized; // 右方向
        // 左に出したい場合は -sideOffset にするなどして調整

        // 目標位置
        Vector3 targetPos =
            currentCamPos +
            directionXZ * forwardDistance +
            (-Vector3.up * downOffset) +        // 下方向オフセット
            (sideDir * sideOffset);             // 横方向オフセット

        // 滑らかに移動
        imageObject.transform.position = Vector3.Lerp(
            imageObject.transform.position,
            targetPos,
            Time.deltaTime * followSpeed
        );

        // 回転処理
        if (faceCamera)
        {
            if (lockYAxisOnly)
            {
                // カメラを向く方向を水平面で算出
                Vector3 lookTarget = new Vector3(
                    targetCamera.transform.position.x,
                    imageObject.transform.position.y,
                    targetCamera.transform.position.z
                );
                Quaternion tgtRot = Quaternion.LookRotation(lookTarget - imageObject.transform.position);
                imageObject.transform.rotation = Quaternion.Lerp(
                    imageObject.transform.rotation, tgtRot, Time.deltaTime * followSpeed
                );
            }
            else
            {
                // 完全にカメラを向く
                Quaternion tgtRot = Quaternion.LookRotation(targetCamera.transform.position - imageObject.transform.position);
                tgtRot *= Quaternion.Euler(0f, 180f, 0f); // ★裏表反転
                imageObject.transform.rotation = Quaternion.Lerp(
                    imageObject.transform.rotation, tgtRot, Time.deltaTime * followSpeed
                );
            }
        }
    }
}