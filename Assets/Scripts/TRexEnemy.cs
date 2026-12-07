using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TRexEnemy : MonoBehaviour
{
    public static readonly List<TRexEnemy> Alive = new List<TRexEnemy>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Alive.Clear();

    public float moveSpeed = 1.5f;
    public float turnSpeed = 540f;
    public float radiusScale = 0.4f;
    public float capybaraRadiusScale = 0.4f;

    [Header("Death flash")]
    public Material whiteMaterial;
    public int flashCount = 2;
    public float flashInterval = 0.1f;
    public float flashOnTime = 0.05f;

    [HideInInspector] public Transform chaseTarget;
    [HideInInspector] public Transform platform;

    public string walkState = "root_Walk";
    public string idleState = "root_Idle";

    Animator animator;
    Renderer[] renderers;
    Material[][] originalMaterials;
    int walkHash, idleHash, currentHash;
    bool dying;
    [HideInInspector] public float bodyLength;
    float radius = 0.5f;
    float capybaraRadius = 0.4f;

    public float Radius => radius;

    public Vector3 Center
    {
        get
        {
            if (renderers == null || renderers.Length == 0) return transform.position;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b.center;
        }
    }

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
        renderers = GetComponentsInChildren<Renderer>();
        originalMaterials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++) originalMaterials[i] = renderers[i].sharedMaterials;
        walkHash = Animator.StringToHash(walkState);
        idleHash = Animator.StringToHash(idleState);
    }

    void OnEnable() => Alive.Add(this);
    void OnDisable() => Alive.Remove(this);

    void Start()
    {
        float length = bodyLength;
        if (length <= 0.01f) { Bounds b = BodyBounds(); length = Mathf.Max(b.size.x, b.size.z); }
        radius = Mathf.Max(0.1f, length * radiusScale);
        if (chaseTarget != null && chaseTarget.TryGetComponent(out CapybaraTargeting ct))
            capybaraRadius = ct.BodyLength * capybaraRadiusScale;
        Play(walkHash);
    }

    Bounds BodyBounds()
    {
        if (renderers == null || renderers.Length == 0) return new Bounds(transform.position, Vector3.one);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    void Update()
    {
        if (dying || chaseTarget == null || GameManager.IsOver)
        {
            if (GameManager.IsOver && animator != null && !dying) animator.speed = 0f;
            LoopClip();
            return;
        }

        Vector3 to = chaseTarget.position - transform.position;
        to.y = 0f;

        if (to.magnitude <= radius + capybaraRadius)
        {
            if (GameManager.Instance != null) GameManager.Instance.GameOver();
            return;
        }

        bool moving = true;
        Vector3 dir = to.normalized;
        transform.position += dir * moveSpeed * Time.deltaTime;
        Quaternion goal = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, turnSpeed * Time.deltaTime);

        SeparateFromOthers();
        if (platform != null && platform.TryGetComponent(out Collider col))
        {
            Bounds pb = col.bounds;
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, pb.min.x, pb.max.x);
            p.z = Mathf.Clamp(p.z, pb.min.z, pb.max.z);
            p.y = pb.max.y;
            transform.position = p;
        }
        int wanted = moving ? walkHash : idleHash;
        if (wanted != currentHash) Play(wanted);
        LoopClip();
    }

    void SeparateFromOthers()
    {
        foreach (TRexEnemy other in Alive)
        {
            if (other == this) continue;
            Vector3 d = transform.position - other.transform.position;
            d.y = 0f;
            float minDist = radius + other.radius;
            float dist = d.magnitude;
            if (dist >= minDist) continue;
            Vector3 push = dist > 0.0001f ? d / dist : Random.insideUnitSphere;
            push.y = 0f;
            transform.position += push.normalized * (minDist - dist) * 0.5f;
        }
    }

    public void SetBodyMaterial(Material mat)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            Material[] mats = new Material[renderers[i].sharedMaterials.Length];
            for (int m = 0; m < mats.Length; m++) mats[m] = mat;
            renderers[i].sharedMaterials = mats;
            originalMaterials[i] = mats;
        }
    }

    public void Kill()
    {
        if (dying) return;
        dying = true;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PlaySplat();
            GameManager.Instance.AddKill();
        }
        Alive.Remove(this);
        if (animator != null) animator.speed = 0f;
        StartCoroutine(DeathFlash());
    }

    IEnumerator DeathFlash()
    {
        Material white = whiteMaterial;
        if (white == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            white = new Material(s) { color = Color.white };
        }

        for (int f = 0; f < flashCount; f++)
        {
            SetWhite(true, white);
            yield return new WaitForSecondsRealtime(flashOnTime);
            SetWhite(false, white);
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, flashInterval - flashOnTime));
        }
        Destroy(gameObject);
    }

    void SetWhite(bool on, Material white)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (on)
            {
                Material[] mats = new Material[originalMaterials[i].Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = white;
                renderers[i].sharedMaterials = mats;
            }
            else renderers[i].sharedMaterials = originalMaterials[i];
        }
    }

    void Play(int hash)
    {
        if (animator == null) return;
        currentHash = hash;
        animator.CrossFadeInFixedTime(hash, 0.15f, 0);
    }

    void LoopClip()
    {
        if (animator == null || dying || animator.IsInTransition(0)) return;
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash == currentHash && !info.loop && info.normalizedTime >= 1f)
            animator.Play(currentHash, 0, 0f);
    }
}
