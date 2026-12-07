using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public class GrassField : MonoBehaviour
{
    public Transform platform;
    public Material[] bladeMaterials;

    public float density = 200f;
    public float minHeight = 0.16f;
    public float maxHeight = 0.3f;
    public float bladeWidth = 0.3f;
    public float maxTilt = 15f;
    public float chunkSize = 5f;
    public int seed = 12345;

    readonly List<GameObject> chunks = new List<GameObject>();

    void OnEnable() => Rebuild();
    void OnDisable() => Clear();

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!isActiveAndEnabled) return;
        UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Rebuild(); };
    }
#endif

    public void Rebuild()
    {
        Clear();
        if (platform == null)
        {
            GameObject p = GameObject.Find("Platform");
            if (p != null) platform = p.transform;
        }
        if (platform == null || !platform.TryGetComponent(out Collider col)) return;
        LoadDefaultMaterials();
        if (bladeMaterials == null || bladeMaterials.Length == 0) return;

        Bounds b = col.bounds;
        float y = b.max.y;
        Random.State saved = Random.state;
        Random.InitState(seed);

        for (float cx = b.min.x; cx < b.max.x; cx += chunkSize)
        for (float cz = b.min.z; cz < b.max.z; cz += chunkSize)
        {
            float w = Mathf.Min(chunkSize, b.max.x - cx);
            float d = Mathf.Min(chunkSize, b.max.z - cz);
            BuildChunk(new Vector3(cx + w * 0.5f, y, cz + d * 0.5f), w, d);
        }
        Random.state = saved;
    }

    void BuildChunk(Vector3 center, float w, float d)
    {
        int matCount = bladeMaterials.Length;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var normals = new List<Vector3>();
        var tris = new List<int>[matCount];
        for (int m = 0; m < matCount; m++) tris[m] = new List<int>();

        int count = Mathf.RoundToInt(w * d * density);
        for (int i = 0; i < count; i++)
        {
            Vector3 basePos = new Vector3(Random.Range(-w * 0.5f, w * 0.5f), 0f, Random.Range(-d * 0.5f, d * 0.5f));
            float h = Random.Range(minHeight, maxHeight);
            Quaternion rot = Quaternion.Euler(Random.Range(-maxTilt, maxTilt), Random.Range(0f, 360f), 0f);
            Vector3 right = rot * Vector3.right * (bladeWidth * 0.5f);
            Vector3 up = rot * Vector3.up * h;

            int v = verts.Count;
            verts.Add(basePos - right);
            verts.Add(basePos + right);
            verts.Add(basePos - right + up);
            verts.Add(basePos + right + up);
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0));
            uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1));
            for (int k = 0; k < 4; k++) normals.Add(Vector3.up);

            List<int> t = tris[Random.Range(0, matCount)];
            t.Add(v); t.Add(v + 2); t.Add(v + 1);
            t.Add(v + 1); t.Add(v + 2); t.Add(v + 3);
        }

        Mesh mesh = new Mesh { name = "Grass Chunk", indexFormat = IndexFormat.UInt32 };
        mesh.hideFlags = HideFlags.DontSave;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetNormals(normals);
        mesh.subMeshCount = matCount;
        for (int m = 0; m < matCount; m++) mesh.SetTriangles(tris[m], m);
        mesh.RecalculateBounds();

        GameObject go = new GameObject("Grass Chunk");
        go.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
        go.transform.SetParent(transform, false);
        go.transform.position = center;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = bladeMaterials;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;
        chunks.Add(go);
    }

    void Clear()
    {
        foreach (GameObject go in chunks)
        {
            if (go == null) continue;
            Mesh m = go.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) { Destroy(m); Destroy(go); }
            else { DestroyImmediate(m); DestroyImmediate(go); }
        }
        chunks.Clear();
    }

    void LoadDefaultMaterials()
    {
#if UNITY_EDITOR
        if (bladeMaterials != null && bladeMaterials.Length > 0 && bladeMaterials[0] != null) return;
        var list = new List<Material>();
        foreach (string n in new[] { "Light", "Mid", "Dark" })
        {
            Material m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Grass_" + n + ".mat");
            if (m != null) list.Add(m);
        }
        bladeMaterials = list.ToArray();
#endif
    }
}
