using UnityEngine;

// 在玩家更新相机朝向后，再对齐世界空间的血条。
[DefaultExecutionOrder(100)]
public class HealthBarBillboard : MonoBehaviour
{
    Transform cameraTransform;

    void LateUpdate()
    {
        if (cameraTransform == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null) return;
            cameraTransform = mainCamera.transform;
        }

        transform.rotation = cameraTransform.rotation;
    }
}
