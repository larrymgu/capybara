using UnityEngine;

[ExecuteAlways]
public class IsometricFollowCamera : MonoBehaviour
{
    public Transform target;

    [Range(20f, 80f)] public float pitch = 38f;
    public float yaw = 45f;
    public float distance = 12f;
    [Range(10f, 60f)] public float fieldOfView = 30f;
    public bool orthographic = false;
    public float orthographicSize = 7f;

    public float smoothTime = 0.12f;
    public Vector3 targetOffset = new Vector3(0f, 0.5f, 0f);

    public Color backgroundColor = new Color(0.53f, 0.81f, 0.92f);

    Vector3 velocity;
    Camera cam;

    void OnEnable() { cam = GetComponent<Camera>(); Snap(); }

    void LateUpdate()
    {
        ApplyLens();
        if (target == null) return;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + targetOffset;
        Vector3 desired = focus - rot * Vector3.forward * distance;

        if (!Application.isPlaying || smoothTime <= 0f) transform.position = desired;
        else transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
        transform.rotation = rot;
    }

    void Snap()
    {
        if (target == null) return;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        transform.SetPositionAndRotation(target.position + targetOffset - rot * Vector3.forward * distance, rot);
        velocity = Vector3.zero;
    }

    void ApplyLens()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null) return;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = backgroundColor;
        cam.orthographic = orthographic;
        if (orthographic) cam.orthographicSize = orthographicSize;
        else cam.fieldOfView = fieldOfView;
    }
}
