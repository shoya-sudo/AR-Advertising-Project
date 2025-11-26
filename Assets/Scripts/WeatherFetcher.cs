using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
// apiKey: "212b0b3cbcf21ce19e143b027e969eb7"
// 端末の位置情報をもとに天気を取得し、ログに表示

public class WeatherFetcher : MonoBehaviour
{
    // private string apiKey = ""; // ここにAPIキーを入力
    private string apiKey = ApiKeys.OpenWeatherMapKey;
    private string url = "https://api.openweathermap.org/data/2.5/weather?";

    void Start()
    {
        StartCoroutine(GetWeatherData());
    }

    IEnumerator GetWeatherData()
    {
        // 位置情報サービスがユーザーによって有効化されているか確認
        if (!Input.location.isEnabledByUser)
        {
            Debug.LogError("Location service is disabled by the user.");
            yield break; // ユーザーが位置情報を許可していない場合、処理を終了
        }

        // 位置情報サービスの起動
        Input.location.Start();

        // 位置情報が初期化されるまで待機（最大20秒）
        int maxWait = 20;
        while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0)
        {
            yield return new WaitForSeconds(1);
            maxWait--;
        }

        // タイムアウト処理
        if (maxWait <= 0)
        {
            Debug.LogError("Location service initialization timed out.");
            yield break;
        }

        // 位置情報取得に失敗した場合
        if (Input.location.status == LocationServiceStatus.Failed)
        {
            Debug.LogError("Unable to determine device location.");
            yield break;
        }

        // 正常に位置情報を取得した場合
        while (true)
        {
            // ユーザーの現在地を取得（緯度と経度）
            float latitude = Input.location.lastData.latitude;
            float longitude = Input.location.lastData.longitude;

            // APIリクエストのURLを組み立て
            string weatherUrl = $"{url}lat={latitude}&lon={longitude}&appid={apiKey}&units=metric";

            using (UnityWebRequest webRequest = UnityWebRequest.Get(weatherUrl))
            {
                // リクエストを送信し、レスポンスを待つ
                yield return webRequest.SendWebRequest();

                if (webRequest.result == UnityWebRequest.Result.ConnectionError || webRequest.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogError("Error: " + webRequest.error);
                }
                else
                {
                    // JSONレスポンスを解析
                    string responseData = webRequest.downloadHandler.text;
                    WeatherResponse weatherResponse = JsonUtility.FromJson<WeatherResponse>(responseData);

                    // 緯度経度を表示
                    Debug.Log("latitude: " + latitude);
                    Debug.Log("longitude: " + longitude);
                    // 天気と気温の表示
                    Debug.Log("Weather: " + weatherResponse.weather[0].main);
                    Debug.Log("Temperature: " + weatherResponse.main.temp + "°C");
                }
            }

            // 次のリクエストまで20秒待機
            yield return new WaitForSeconds(20);
        }
    }
}

// 天気情報のJSON構造に合わせたクラス
[System.Serializable]
public class WeatherResponse
{
    public Weather[] weather;
    public Main main;
}

[System.Serializable]
public class Weather
{
    public string main;
    public string description;
}

[System.Serializable]
public class Main
{
    public float temp;
}