using UnityEngine;
using NRKernal;
using System.Collections.Generic;
// NRSDK（Nreal SDK）を使って、AR空間内にある「壁のような垂直な平面」を検出し、そこに指定されたオブジェクト（objectToPlace）を配置するためのものです。
public class WallDetector : MonoBehaviour
{
    public GameObject objectToPlace; // 配置するオブジェクト

    void Update()
    {
        if (NRFrame.SessionStatus != SessionState.Running) return;

        List<NRTrackablePlane> trackablePlanes = new List<NRTrackablePlane>();
        NRFrame.GetTrackables(trackablePlanes, NRTrackableQueryFilter.New);

        foreach (var plane in trackablePlanes)
        {
            Vector3 normal = plane.GetCenterPose().rotation * Vector3.up; // 平面の法線

            if (Mathf.Abs(normal.y) < 0.3f) // 法線のY成分が小さい = 垂直な壁
            {
                Vector3 center = GetPlaneCenter(plane);
                PlaceObject(center, plane);
                return; // 最初に見つけた壁に配置
            }
        }
    }

    Vector3 GetPlaneCenter(NRTrackablePlane plane)
    {
        List<Vector3> boundary = new List<Vector3>();
        plane.GetBoundaryPolygon(boundary); // 境界点を取得

        if (boundary.Count == 0)
        {
            return plane.GetCenterPose().position; // 取得できない場合は中央の座標を使用
        }

        Vector3 sum = Vector3.zero;
        foreach (Vector3 point in boundary)
        {
            sum += point;
        }
        return sum / boundary.Count; // 境界点の平均を中央とみなす
    }

    void PlaceObject(Vector3 position, NRTrackablePlane plane)
    {
        if (objectToPlace != null)
        {
            GameObject obj = Instantiate(objectToPlace, position, Quaternion.identity);

            // 壁の法線方向を取得し、オブジェクトの向きを調整
            Quaternion wallRotation = plane.GetCenterPose().rotation;
            obj.transform.rotation = wallRotation;
        }
    }
}