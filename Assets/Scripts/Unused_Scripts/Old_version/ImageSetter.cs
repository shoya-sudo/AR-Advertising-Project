using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; // UI要素を使用するために必要

public class ImageSetter : MonoBehaviour
{
    public Sprite imageToSet; // エディターから設定する画像
    // private int imageNumber;

    void Start()
    {
        // imageNumber = 0;
        ImageSwitching();
    }

    public void ImageSwitching(){
        Image imageComponent = GetComponent<Image>(); // Imageコンポーネントを取得
        if (imageComponent != null && imageToSet != null)
        {
            imageComponent.sprite = imageToSet; // Imageコンポーネントのspriteを設定
            imageComponent.preserveAspect = true; // アスペクト比を保持
        }
        else{
            Debug.Log("Failed to display the image.");
        }
    }
    public void ShowImage(){
        this.gameObject.SetActive(true);
    }
    public void HideImage(){
        this.gameObject.SetActive(false);
    }
}
