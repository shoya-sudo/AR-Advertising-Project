using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
// ボタンを押した際に前方に画像を表示するスクリプト
public class ImageSpawner : MonoBehaviour
{
    public Texture2D imageTexture;       // インスペクタで設定する画像
    public Button displayButton;         // 表示用のボタン（インスペクタで設定）
    [SerializeField] float adDistance = 2.5f;// 広告表示距離
    private int quadCounter = 0;


    private void Start()
    {
        // ボタンにクリックイベントを設定
        displayButton.onClick.AddListener(CreateQuadWithImage);
    }

    private void CreateQuadWithImage()
    {
        // カメラの前方2mの位置を計算
        Vector3 spawnPosition = Camera.main.transform.position + Camera.main.transform.forward * adDistance;

        // Quadオブジェクトを生成
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.tag = "AdObject";
        quadCounter++;
        quad.name = $"ManualDisplayAd_{quadCounter}";
        
        // 位置とカメラ方向への回転を設定
        quad.transform.position = spawnPosition;
        quad.transform.rotation = Quaternion.LookRotation(quad.transform.position - Camera.main.transform.position);

        // マテリアルを作成して画像を適用
        Material material = new Material(Shader.Find("Unlit/Texture"));
        material.mainTexture = imageTexture;
        quad.GetComponent<Renderer>().material = material;

        // アスペクト比の計算
        float aspectRatio = (float)imageTexture.width / imageTexture.height;

        // Quadのスケールをアスペクト比に基づいて調整
        quad.transform.localScale = new Vector3(1, 1 / aspectRatio, 1);
    }
}