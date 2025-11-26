using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
// B4で実装したアプリで必要だったAd Sceneを制御するスクリプト
public class AdDirector : MonoBehaviour
{
    [SerializeField] GameObject image, rawImage, debugObject;
    [SerializeField] private Button switchButton, settingButton, debugButton;
    User user;// ユーザーデータ
    int hour;// 時間帯

    void Start()
    {
        user = new User();
        user = user.LoadUserData();
        Debug.Log("user.age: " + user.age);
        Debug.Log("user.isMale: " + user.isMale);
        Debug.Log("user.residence: " + user.residence);
        Debug.Log("user.mood: " + user.mood);
        Debug.Log("user.isSetupComplete: " + user.isSetupComplete);

        settingButton?.onClick.AddListener (OnClickSettingButton);
        switchButton?.onClick.AddListener(OnClickPlayButton);
        debugButton?.onClick.AddListener(OnClickDebugButton);

        StartCoroutine(SetHour());
        rawImage.SetActive(false);
    }

    // void FixedUpdate(){

    // }
    IEnumerator SetHour(){
        while (true){
            hour = System.DateTime.Now.Hour;

            Debug.Log("hour: " + hour);
            yield return new WaitForSeconds(10);
        }
    }

    private void OnClickSettingButton(){
        user.isSetupComplete = false;
        user.SaveUserData(user);
        SceneManager.LoadScene("SettingScene");
    }

    private void OnClickPlayButton()
    {
        if(!image.activeSelf){
            image.GetComponent<ImageSetter>().ShowImage();
            image.GetComponent<ImageSetter>().ImageSwitching();
            rawImage.SetActive(false);
        }
        else{
            image.GetComponent<ImageSetter>().HideImage();
            rawImage.SetActive(true);
            // rawImage.GetComponent<VideoController>().PlayVideo();
        }
    }

    private void OnClickDebugButton(){
        debugObject.SetActive(!debugObject.activeSelf);
    }

}
