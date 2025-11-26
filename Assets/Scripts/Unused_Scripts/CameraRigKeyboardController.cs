using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraRigKeyboardController : MonoBehaviour
{
    public float moveSpeed = 2.0f;
    public float rotateSpeed = 60.0f;

    void Update()
    {
        HandleMovement();
        HandleRotation();
    }

    void HandleMovement()
    {
        // 前後移動（W/S）、左右移動（A/D）
        float moveForward = Input.GetKey(KeyCode.W) ? 1 : (Input.GetKey(KeyCode.S) ? -1 : 0);
        float moveRight = Input.GetKey(KeyCode.D) ? 1 : (Input.GetKey(KeyCode.A) ? -1 : 0);

        Vector3 move = transform.forward * moveForward + transform.right * moveRight;
        transform.position += move * moveSpeed * Time.deltaTime;
    }

    void HandleRotation()
    {
        // 左右回転（←/→）
        float rotateY = Input.GetKey(KeyCode.RightArrow) ? 1 : (Input.GetKey(KeyCode.LeftArrow) ? -1 : 0);
        // 上下回転（↑/↓）
        float rotateX = Input.GetKey(KeyCode.UpArrow) ? -1 : (Input.GetKey(KeyCode.DownArrow) ? 1 : 0);

        // 回転処理
        transform.Rotate(Vector3.up, rotateY * rotateSpeed * Time.deltaTime, Space.World);
        transform.Rotate(Vector3.right, rotateX * rotateSpeed * Time.deltaTime, Space.Self);
    }
}