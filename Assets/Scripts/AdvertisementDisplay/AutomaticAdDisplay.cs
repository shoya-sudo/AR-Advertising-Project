using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NRKernal;

// 自動で壁を検出し広告を表示するスクリプト
public class AutomaticAdDisplay : MonoBehaviour
{
    public Texture2D imageTexture;   // インスペクタで設定する画像
    private List<GameObject> placedImages = new List<GameObject>(); // 配置した画像のリスト
    private const float minDistance = 1.5f; // 画像間の最小距離
    private int quadCounter = 0;

    private void Start()
    {
        // ゲーム開始時に壁検出を開始
        StartCoroutine(SpawnImagesOnWalls());
    }

    private IEnumerator SpawnImagesOnWalls()
    {
        while (true)
        {
            List<NRTrackablePlane> planes = new List<NRTrackablePlane>();
            NRFrame.GetTrackables<NRTrackablePlane>(planes, NRTrackableQueryFilter.New);

            foreach (var plane in planes)
            {
                if (plane.GetPlaneType() == TrackablePlaneType.VERTICAL)
                {
                    // 壁の中央座標と回転を取得
                    Pose centerPose = plane.GetCenterPose();
                    Vector3 wallCenter = centerPose.position;
                    Quaternion wallRotation = centerPose.rotation;

                    // 壁の正面方向（法線方向）を取得
                    Vector3 wallNormal = wallRotation * Vector3.forward;

                    Debug.Log($"[壁検出] 中央座標: {wallCenter}, 正面方向: {wallNormal}");

                    // すでに表示されている画像との距離を確認
                    if (!IsTooCloseToExistingImages(wallCenter))
                    {
                        // 壁の中央に画像を配置（向きを指定）
                        CreateQuadWithImage(wallCenter, wallNormal);
                    }
                }
            }

            // 1秒ごとに壁の検出を続ける
            yield return new WaitForSeconds(1.0f);
        }
    }

    private bool IsTooCloseToExistingImages(Vector3 position)
    {
        foreach (var image in placedImages)
        {
            if (Vector3.Distance(image.transform.position, position) < minDistance)
            {
                return true;
            }
        }
        return false;
    }

    private void CreateQuadWithImage(Vector3 position, Vector3 forward)
    {
        // Quadオブジェクトを生成
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.tag = "AdObject";
        quadCounter++;
        quad.name = $"AutoDisplayAd_{quadCounter}";

        // 壁の正面方向を向くように回転を設定
        quad.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        // 画像が正面を向くようにy軸の回転を調整
        quad.transform.Rotate(0, 90, 0);

        // z回転だけ0にする
        Vector3 euler = quad.transform.rotation.eulerAngles;
        euler.z = 0;
        quad.transform.rotation = Quaternion.Euler(euler);
        // Quadの方向を表示
        Debug.Log($"Quad rotation: {quad.transform.rotation}");
        Debug.Log($"Quad forward: {quad.transform.forward}");

        // 位置を設定
        quad.transform.position = position;

        // マテリアルを作成して画像を適用
        Material material = new Material(Shader.Find("Unlit/Texture"));
        material.mainTexture = imageTexture;
        quad.GetComponent<Renderer>().material = material;

        // アスペクト比に基づいてQuadのサイズを調整
        float aspectRatio = (float)imageTexture.width / imageTexture.height;
        quad.transform.localScale = new Vector3(1, 1 / aspectRatio, 1);

        // 配置リストに追加
        placedImages.Add(quad);
    }
}
