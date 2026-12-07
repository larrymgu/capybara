using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CapybaraController))]
public class CapybaraTargeting : MonoBehaviour
{
    public Transform target;

    public float targetSpeed = 2.5f;
    public float maxDistanceInBodyLengths = 5f;
    public float startDistanceInBodyLengths = 1f;
    public float lingerTime = 0.4f;
    public float bodyLengthOverride = 0f;
    public float groundOffset = 0.02f;
    public float targetHitScale = 1f;

    Transform active;
    readonly List<Transform> lingering = new List<Transform>();
    readonly List<float> lingerTimers = new List<float>();
    readonly Stack<Transform> pool = new Stack<Transform>();

    CapybaraController controller;
    float bodyLength = -1f;

    public float BodyLength
    {
        get
        {
            if (bodyLength <= 0f) bodyLength = bodyLengthOverride > 0f ? bodyLengthOverride : MeasureBodyLength();
            return bodyLength;
        }
    }
    float distance;
    Vector3 direction;

    const string MaterialPath = "Assets/Materials/TargetMarker.mat";

    void Awake()
    {
        controller = GetComponent<CapybaraController>();
        if (target == null) target = FindOrCreateTarget();
        if (target != null)
        {
            target.gameObject.SetActive(false);
            pool.Push(target);
        }
    }

    Transform FindOrCreateTarget()
    {
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            if (root.name == "Target") return root.transform;

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Target";
        Destroy(quad.GetComponent<Collider>());
        quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
#if UNITY_EDITOR
        Material mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat != null) quad.GetComponent<Renderer>().sharedMaterial = mat;
#endif
        return quad.transform;
    }

    void Start()
    {
        _ = BodyLength;
    }

    float MeasureBodyLength()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return 1f;
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return Mathf.Max(0.1f, Mathf.Max(b.size.x, b.size.z));
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        bool zDown = kb != null && kb.zKey.wasPressedThisFrame;
        bool zHeld = kb != null && kb.zKey.isPressed;

        if (GameManager.IsOver) zDown = false;
        if (active == null && zDown && target != null) Begin();

        if (active != null)
        {
            if (!zHeld) StartLinger();
            else
            {
                float maxDistance = BodyLength * maxDistanceInBodyLengths;
                distance += targetSpeed * Time.deltaTime;
                bool hitEdge = PlaceTarget(active);
                if (distance >= maxDistance || hitEdge)
                {
                    distance = Mathf.Min(distance, maxDistance);
                    PlaceTarget(active);
                    StartLinger();
                }
            }
        }

        for (int i = lingering.Count - 1; i >= 0; i--)
        {
            lingerTimers[i] -= Time.deltaTime;
            if (lingerTimers[i] <= 0f)
            {
                lingering[i].gameObject.SetActive(false);
                pool.Push(lingering[i]);
                lingering.RemoveAt(i);
                lingerTimers.RemoveAt(i);
            }
        }

        controller.movementLocked = active != null;
    }

    void Begin()
    {
        active = pool.Count > 0 ? pool.Pop() : Instantiate(target, target.parent);
        direction = controller.FacingDirection;
        distance = BodyLength * startDistanceInBodyLengths;
        PlaceTarget(active);
        active.gameObject.SetActive(true);
    }

    void StartLinger()
    {
        KillTRexesUnder(active);
        lingering.Add(active);
        lingerTimers.Add(lingerTime);
        active = null;
    }

    void KillTRexesUnder(Transform t)
    {
        float radius = 0.5f * Mathf.Max(t.lossyScale.x, t.lossyScale.y) * targetHitScale;
        for (int i = TRexEnemy.Alive.Count - 1; i >= 0; i--)
        {
            TRexEnemy trex = TRexEnemy.Alive[i];
            Vector3 d = trex.Center - t.position;
            d.y = 0f;
            if (d.magnitude <= radius) trex.Kill();
        }
    }

    bool PlaceTarget(Transform t)
    {
        Vector3 pos = transform.position + direction * distance;
        bool clamped = false;
        float groundY = transform.position.y;

        if (controller.platform != null && controller.platform.TryGetComponent(out Collider col))
        {
            Bounds b = col.bounds;
            Vector3 c = new Vector3(Mathf.Clamp(pos.x, b.min.x, b.max.x), pos.y, Mathf.Clamp(pos.z, b.min.z, b.max.z));
            clamped = (c - pos).sqrMagnitude > 0.0001f;
            pos = c;
            groundY = b.max.y;
        }

        pos.y = groundY + groundOffset;
        t.position = pos;
        return clamped;
    }
}
