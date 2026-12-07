using UnityEngine;

[DefaultExecutionOrder(200)]
public class SpriteBillboard : MonoBehaviour
{
    public Transform cameraTransform;
    public float yawCorrection;
    void LateUpdate()
    {
        if (!cameraTransform) return;
        // Keep pixel sprites upright; only follow the camera's yaw.
        transform.rotation = Quaternion.Euler(0, cameraTransform.eulerAngles.y + yawCorrection, 0);
    }
}
