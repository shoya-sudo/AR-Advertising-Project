using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NRKernal; // ← NRSDKの名前空間を忘れずに

public class NRCameraRigController : MonoBehaviour
{
    public float moveSpeed = 2.0f;
    public float rotateSpeed = 60.0f;

    void Start()
    {
#if UNITY_EDITOR
        // エディタ再生中はNRHMDPoseTrackerを無効化
        var poseTracker = GetComponentInChildren<NRHMDPoseTracker>();
        if (poseTracker != null)
        {
            poseTracker.enabled = false;
            Debug.Log("NRHMDPoseTracker disabled for Editor test.");
        }
#endif
    }

    void Update()
    {
#if UNITY_EDITOR
        HandleMovement();
        HandleRotation();
#endif
    }

    void HandleMovement()
    {
        float moveForward = Input.GetKey(KeyCode.W) ? 1 : (Input.GetKey(KeyCode.S) ? -1 : 0);
        float moveRight = Input.GetKey(KeyCode.D) ? 1 : (Input.GetKey(KeyCode.A) ? -1 : 0);
        Vector3 move = transform.forward * moveForward + transform.right * moveRight;
        transform.position += move * moveSpeed * Time.deltaTime;
    }

    void HandleRotation()
    {
        float rotateY = Input.GetKey(KeyCode.RightArrow) ? 1 : (Input.GetKey(KeyCode.LeftArrow) ? -1 : 0);
        float rotateX = Input.GetKey(KeyCode.UpArrow) ? -1 : (Input.GetKey(KeyCode.DownArrow) ? 1 : 0);

        transform.Rotate(Vector3.up, rotateY * rotateSpeed * Time.deltaTime, Space.World);
        transform.Rotate(Vector3.right, rotateX * rotateSpeed * Time.deltaTime, Space.Self);
    }
}