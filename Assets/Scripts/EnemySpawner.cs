using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class TRexVariant
{
    public string name = "Red";
    public float weight = 1f;
    public Material material;
    public float lengthInCapybaraLengths = 1f;
}

public class EnemySpawner : MonoBehaviour
{
    public GameObject trexPrefab;
    public Transform capybara;
    public Transform platform;
    public Material whiteFlashMaterial;

    public float spawnInterval = 1f;
    public float minDistanceInBodyLengths = 4f;
    public float edgePadding = 0.6f;
    public float trexMoveSpeed = 1.5f;
    public float baseSizeMultiplier = 1.5f;
    public float capybaraModelLength = 0.595f;
    public float trexModelLength = 0.923f;
    public List<TRexVariant> variants = new List<TRexVariant>
    {
        new TRexVariant { name = "Red", weight = 4f, lengthInCapybaraLengths = 1f },
        new TRexVariant { name = "Green", weight = 2f, lengthInCapybaraLengths = 1.5f },
        new TRexVariant { name = "Blue", weight = 1f, lengthInCapybaraLengths = 2f },
    };

    float timer;
    CapybaraTargeting targeting;

    void Start()
    {
        if (capybara != null) targeting = capybara.GetComponent<CapybaraTargeting>();
        FillMissingVariantMaterials();
        timer = spawnInterval;
    }

    void Update()
    {
        if (trexPrefab == null || capybara == null || platform == null || GameManager.IsOver) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer += spawnInterval;
        TrySpawn();
    }

    void TrySpawn()
    {
        if (!platform.TryGetComponent(out Collider col)) return;
        Bounds b = col.bounds;
        float body = targeting != null ? targeting.BodyLength : 1f;
        float minDist = body * minDistanceInBodyLengths;

        Vector3 p = Vector3.zero;
        bool found = false;
        for (int attempt = 0; attempt < 30 && !found; attempt++)
        {
            p = new Vector3(
                Random.Range(b.min.x + edgePadding, b.max.x - edgePadding),
                b.max.y,
                Random.Range(b.min.z + edgePadding, b.max.z - edgePadding));
            Vector3 d = p - capybara.position; d.y = 0f;
            found = d.magnitude >= minDist;
        }
        if (!found)
        {
            float best = -1f;
            foreach (float cx in new[] { b.min.x + edgePadding, b.max.x - edgePadding })
            foreach (float cz in new[] { b.min.z + edgePadding, b.max.z - edgePadding })
            {
                Vector3 c = new Vector3(cx, b.max.y, cz);
                float dist = Vector3.Distance(new Vector3(cx, 0, cz), new Vector3(capybara.position.x, 0, capybara.position.z));
                if (dist > best) { best = dist; p = c; }
            }
        }

        {
            Vector3 flat = p - capybara.position; flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;

            TRexVariant variant = PickVariant();

            GameObject go = Instantiate(trexPrefab, p, Quaternion.identity);
            go.name = "T_Rex " + (variant != null ? variant.name : "");
            if (!go.TryGetComponent(out TRexEnemy enemy)) enemy = go.AddComponent<TRexEnemy>();
            if (variant != null)
            {
                if (trexModelLength > 0.0001f)
                    go.transform.localScale *= baseSizeMultiplier * variant.lengthInCapybaraLengths * capybaraModelLength / trexModelLength;
                enemy.bodyLength = body * baseSizeMultiplier * variant.lengthInCapybaraLengths;
                if (variant.material != null) enemy.SetBodyMaterial(variant.material);
            }
            go.transform.rotation = Quaternion.LookRotation(-flat.normalized, Vector3.up);
            enemy.chaseTarget = capybara;
            enemy.platform = platform;
            enemy.moveSpeed = trexMoveSpeed;
            if (whiteFlashMaterial != null) enemy.whiteMaterial = whiteFlashMaterial;
            return;
        }
    }

    TRexVariant PickVariant()
    {
        if (variants == null || variants.Count == 0) return null;
        float total = 0f;
        foreach (TRexVariant v in variants) total += Mathf.Max(0f, v.weight);
        float roll = Random.Range(0f, total);
        foreach (TRexVariant v in variants)
        {
            roll -= Mathf.Max(0f, v.weight);
            if (roll <= 0f) return v;
        }
        return variants[variants.Count - 1];
    }

    static float MeasureLength(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return 0f;
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return Mathf.Max(b.size.x, b.size.z);
    }

    void FillMissingVariantMaterials()
    {
        if (variants == null || variants.Count == 0)
            variants = new List<TRexVariant>
            {
                new TRexVariant { name = "Red", weight = 4f, lengthInCapybaraLengths = 1f },
                new TRexVariant { name = "Green", weight = 2f, lengthInCapybaraLengths = 1.5f },
                new TRexVariant { name = "Blue", weight = 1f, lengthInCapybaraLengths = 2f },
            };
#if UNITY_EDITOR
        foreach (TRexVariant v in variants)
        {
            if (v.material != null || v.name == "Red") continue;
            v.material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/TRexVariants/TRex_" + v.name + ".mat");
            if (v.material == null) Debug.LogWarning("No material found for T-Rex variant " + v.name);
        }
#endif
    }
}
