using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CapybaraSceneSetup
{
    const string PrefabPath = "Assets/CuteMagic_CubeAnimals_Capybara_Free/CubeAnimals_Capybara_Free/Prefab/Animals/05_Capybara.prefab";
    const string MaterialPath = "Assets/Materials/PlatformDirt.mat";
    const float PlatformSize = 20f;

    [MenuItem("Tools/Capybara/Build Platform Scene")]
    public static void Build()
    {
        GameObject platform = GameObject.Find("Platform");
        if (platform == null)
        {
            platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = "Platform";
            Undo.RegisterCreatedObjectUndo(platform, "Create Platform");
        }
        platform.transform.SetPositionAndRotation(new Vector3(0f, -0.5f, 0f), Quaternion.identity);
        platform.transform.localScale = new Vector3(PlatformSize, 1f, PlatformSize);
        platform.GetComponent<Renderer>().sharedMaterial = GetGrayMaterial();

        CapybaraController controller = Object.FindAnyObjectByType<CapybaraController>();
        GameObject capy = controller != null ? controller.gameObject : GameObject.Find("05_Capybara");
        if (capy == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) { Debug.LogError("Capybara prefab not found at " + PrefabPath); return; }
            capy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(capy, "Create Capybara");
            capy.transform.position = Vector3.zero;
        }
        if (controller == null) controller = Undo.AddComponent<CapybaraController>(capy);
        controller.platform = platform.transform;

        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            Undo.RegisterCreatedObjectUndo(camGo, "Create Camera");
        }
        IsometricFollowCamera iso = cam.GetComponent<IsometricFollowCamera>();
        if (iso == null) iso = Undo.AddComponent<IsometricFollowCamera>(cam.gameObject);
        Undo.RecordObject(iso, "Configure Isometric Camera");
        iso.target = capy.transform;
        iso.pitch = 38f;
        iso.yaw = 45f;
        iso.distance = 12f;
        iso.fieldOfView = 30f;
        controller.cameraTransform = cam.transform;
        iso.enabled = false; iso.enabled = true;

        EditorSceneManager.MarkSceneDirty(capy.scene);
        Selection.activeGameObject = capy;
        Debug.Log("Capybara scene built. Save the scene (Ctrl+S) and press Play. Use WASD to move.");
    }

    static Material GetGrayMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat != null) return mat;

        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader) { name = "PlatformDirt" };
        Color gray = new Color(0.55f, 0.55f, 0.55f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", gray);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", gray);
        AssetDatabase.CreateAsset(mat, MaterialPath);
        return mat;
    }
}
