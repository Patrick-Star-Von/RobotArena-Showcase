using UnityEngine;

// 先恢复相机的基础局部姿态，再让 Cinemachine 的独立监听器（执行顺序 200）叠加震动。
[DefaultExecutionOrder(100)]
public class CameraBasePose : MonoBehaviour
{
    Vector3 originalPosition;
    Quaternion originalRotation;

    void Awake()
    {
        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;
    }

    void LateUpdate()
    {
        transform.SetLocalPositionAndRotation(originalPosition, originalRotation);
    }
}
