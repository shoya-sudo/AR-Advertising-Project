using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// カメラの方向から少しずれた場所に広告を表示するスクリプト
public class SmoothFollowImage : MonoBehaviour
{
    public Texture2D imageTexture;   // インスペクタで設定する画像
    GameObject imageObject;
    public Camera targetCamera;
    [SerializeField] float size = 0.5f;    // サイズ
    public float angleOffset = -15f;    // 左に15度
    public float distance = 2.5f;       // 距離
    public float followSpeed = 5f;      // 追従速度（大きくすると速くなる）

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

        CreateQuadWithImage();
    }

    void Update()
    {
        if (imageObject == null) return;
        UpdateImagePosition();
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
        float aspectRatio = (float)imageTexture.width / imageTexture.height;
        quad.transform.localScale = new Vector3(1, 1 / aspectRatio, 1);

        // サイズを指定した値にする
        quad.transform.localScale *= size;

        imageObject = quad;
    }

    void UpdateImagePosition()
    {
        // カメラのY軸回転 + angleOffsetを適用
        float baseYRotation = targetCamera.transform.eulerAngles.y;
        float offsetYRotation = baseYRotation + angleOffset;

        // 方向ベクトルを計算（XZ平面）
        Vector3 offsetDirection = Quaternion.Euler(0, offsetYRotation, 0) * Vector3.forward;

        // 目標位置を算出
        Vector3 targetPosition = targetCamera.transform.position + offsetDirection * distance;

        // 現在の画像の位置から滑らかに移動
        imageObject.transform.position = Vector3.Lerp(
            imageObject.transform.position,
            targetPosition,
            Time.deltaTime * followSpeed
        );

        // 水平回転でカメラを向く目標方向を算出
        Vector3 lookTarget = new Vector3(
            targetCamera.transform.position.x,
            imageObject.transform.position.y, // 高さは維持
            targetCamera.transform.position.z
        );

        // 現在の回転から滑らかにカメラ方向へ向ける（Y軸180度回転を追加）
        Quaternion targetRotation = Quaternion.LookRotation(lookTarget - imageObject.transform.position);
        targetRotation *= Quaternion.Euler(0, 180f, 0); // ← ここがポイント！

        imageObject.transform.rotation = Quaternion.Lerp(
            imageObject.transform.rotation,
            targetRotation,
            Time.deltaTime * followSpeed
        );
    }
}
