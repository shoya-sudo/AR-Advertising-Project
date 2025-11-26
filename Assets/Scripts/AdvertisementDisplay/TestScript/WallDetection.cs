using UnityEngine;
using NRKernal;
using System.Collections;
using System.Collections.Generic;
// 壁を検出するだけのスクリプト
public class WallDetection : MonoBehaviour
{
    void Start()
    {
        // 5秒ごとに壁を検出するコルーチンを開始
        StartCoroutine(DetectWallCoroutine());
    }

    IEnumerator DetectWallCoroutine()
    {
        while (true)
        {
            DetectWall();
            yield return new WaitForSeconds(5f); // 5秒待機
        }
    }

    void DetectWall()
    {
        List<NRTrackablePlane> planes = new List<NRTrackablePlane>();
        NRFrame.GetTrackables<NRTrackablePlane>(planes, NRTrackableQueryFilter.New);

        foreach (var plane in planes)
        {
            if (plane.GetPlaneType() == TrackablePlaneType.VERTICAL)
            {
                Pose centerPose = plane.GetCenterPose();
                Vector3 wallCenter = centerPose.position;

                Debug.Log($"[壁検出] 中央座標: {wallCenter}");
            }
        }
    }
}