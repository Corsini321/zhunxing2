using UnityEngine;

/// <summary>
/// 极简鼠标旋转控制 —— 用于测试受击方向指示器时旋转玩家朝向。
/// 按住鼠标右键拖动旋转，滚轮无效。
/// </summary>
public class SimpleMouseLook : MonoBehaviour
{
    [Tooltip("鼠标灵敏度")]
    public float sensitivity = 3f;

    [Tooltip("垂直旋转角度限制")]
    public float pitchLimit = 80f;

    private float yaw;
    private float pitch;

    private void Start()
    {
        Vector3 euler = transform.eulerAngles;
        yaw = euler.y;
        pitch = euler.x;
    }

    private void Update()
    {
        // 按住右键旋转视角
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X") * sensitivity;
            pitch -= Input.GetAxis("Mouse Y") * sensitivity;
            pitch = Mathf.Clamp(pitch, -pitchLimit, pitchLimit);

            transform.eulerAngles = new Vector3(pitch, yaw, 0f);

            // 隐藏并锁定鼠标
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
