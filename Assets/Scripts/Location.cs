using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 位置情報を取得し、ログに表示
public class Location : MonoBehaviour
{
    public static Location Instance { set; get; }

    private float latitude;// 緯度
    private float longitude;// 経度
    private float altitude;// 高度

    private void Start()
    {
        Instance = this;
        // DontDestroyOnLoad(gameObject);
        StartCoroutine(StartLocationService());
    }

    private IEnumerator StartLocationService()
    {
        // First, check if user has location service enabled
        if (!Input.location.isEnabledByUser)
        {
            Debug.Log("GPS not enabled");
            yield break;
        }

        // Start service before querying location
        Input.location.Start();

        // Wait until service initializes
        int maxWait = 20;
        while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0)
        {
            yield return new WaitForSeconds(1);
            maxWait--;
        }

        // Service didn't initialize in 20 seconds
        if (maxWait <= 0)
        {
            Debug.Log("Timed out");
            yield break;
        }

        // Connection has failed
        if (Input.location.status == LocationServiceStatus.Failed)
        {
            Debug.Log("Unable to determine device location");
            yield break;
        }

        // Set locational infomations
        while (true) {
            latitude = Input.location.lastData.latitude;
            Debug.Log("latitude: " + latitude);
            longitude = Input.location.lastData.longitude;
            Debug.Log("longitude: " + longitude);
            altitude = Input.location.lastData.altitude;
            Debug.Log("altitude: " + altitude);
            yield return new WaitForSeconds(10);
        }
    }

    public float GetLatitude(){
        return latitude;
    }
    public float GetLongitude(){
        return longitude;
    }
    public float GetAltitude(){
        return altitude;
    }

}
