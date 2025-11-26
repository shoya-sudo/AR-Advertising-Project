using UnityEngine;
using NRKernal;
using System.Collections.Generic;
// このUnityのC#スクリプトは、NRSDK（Nreal SDK）を使用して、現在検出されているAR平面（Plane）を取得し、その種類（Plane Type）をデバッグログに出力するためのものです。
public class DebugPlaneTypes : MonoBehaviour
{
    void Start()
    {
        List<NRTrackablePlane> trackablePlanes = new List<NRTrackablePlane>();
        NRFrame.GetTrackables(trackablePlanes, NRTrackableQueryFilter.New);

        foreach (var plane in trackablePlanes)
        {
            Debug.Log("Plane Type: " + plane.GetPlaneType().ToString());
        }
    }
}