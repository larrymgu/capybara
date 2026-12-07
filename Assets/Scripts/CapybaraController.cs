using UnityEngine;
using UnityEngine.InputSystem;

public class CapybaraController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 4f;
    public float turnSpeed = 720f;

    [Header("References")]
    public Transform cameraTransform;
    public Transform platform;
    public float edgePadding = 0.6f;

    [Header("Model")]
    public float modelYawOffset = 0f;

    [Header("Animation (state names in CubeAnimals_AC)")]
    public string idleState = "root_Idle";
    public string walkState = "root_Walk";
    public float crossFadeTime = 0.15f;

    [HideInInspector] public bool movementLocked;

    public Vector3 FacingDirection => Quaternion.Euler(0f, targetYaw, 0f) * Vector3.forward;

    Animator animator;
    int idleHash, walkHash, currentHash;
    float targetYaw;

    void Awake()
    {
        if (!TryGetComponent(out CapybaraTargeting _)) gameObject.AddComponent<CapybaraTargeting>();

        animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
        idleHash = Animator.StringToHash(idleState);
        walkHash = Animator.StringToHash(walkState);
        targetYaw = transform.eulerAngles.y;
    }

    void Start()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        PlayState(idleHash, 0f);
    }

    void Update()
    {
        Vector2 input = (movementLocked || GameManager.IsOver) ? Vector2.zero : ReadArrows();
        bool moving = input.sqrMagnitude > 0.01f;

        if (moving)
        {
            Vector3 dir = ToWorld(input);

            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            targetYaw = Mathf.Round(yaw / 45f) * 45f;

            transform.position += dir * moveSpeed * Time.deltaTime;
        }

        ClampToPlatform();

        float finalYaw = targetYaw + modelYawOffset;
        Quaternion goal = Quaternion.Euler(0f, finalYaw, 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, turnSpeed * Time.deltaTime);

        UpdateAnimation(moving);
    }

    Vector2 ReadArrows()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return Vector2.zero;
        float x = (kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f);
        float y = (kb.upArrowKey.isPressed ? 1f : 0f) - (kb.downArrowKey.isPressed ? 1f : 0f);
        Vector2 v = new Vector2(x, y);
        return v.sqrMagnitude > 1f ? v.normalized : v;
    }

    Vector3 ToWorld(Vector2 input)
    {
        Vector3 fwd = Vector3.forward, right = Vector3.right;
        if (cameraTransform != null)
        {
            fwd = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        }
        Vector3 dir = fwd * input.y + right * input.x;
        return dir.sqrMagnitude > 1f ? dir.normalized : dir;
    }

    void ClampToPlatform()
    {
        if (platform == null) return;
        Bounds b;
        if (platform.TryGetComponent(out Collider col)) b = col.bounds;
        else if (platform.TryGetComponent(out Renderer rend)) b = rend.bounds;
        else return;

        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, b.min.x + edgePadding, b.max.x - edgePadding);
        p.z = Mathf.Clamp(p.z, b.min.z + edgePadding, b.max.z - edgePadding);
        p.y = b.max.y;
        transform.position = p;
    }

    void UpdateAnimation(bool moving)
    {
        if (animator == null) return;
        int wanted = moving ? walkHash : idleHash;
        if (wanted != currentHash)
        {
            PlayState(wanted, crossFadeTime);
            return;
        }

        if (!animator.IsInTransition(0))
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.shortNameHash == currentHash && !info.loop && info.normalizedTime >= 1f)
                animator.Play(currentHash, 0, 0f);
        }
    }

    void PlayState(int hash, float fade)
    {
        if (animator == null) return;
        currentHash = hash;
        if (fade <= 0f) animator.Play(hash, 0, 0f);
        else animator.CrossFadeInFixedTime(hash, fade, 0);
    }
}
