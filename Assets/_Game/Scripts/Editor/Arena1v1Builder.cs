using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public class Arena1v1Builder : EditorWindow
{
    [MenuItem("Tools/Build 1v1 Arena")]
    public static void BuildArena()
    {
        GameObject oldArena = GameObject.Find("Arena_1v1");
        if (oldArena != null)
        {
            Undo.DestroyObjectImmediate(oldArena);
        }

        GameObject root = new GameObject("Arena_1v1");
        Undo.RegisterCreatedObjectUndo(root, "Build 1v1 Arena");

        SetupLightingAndEnvironment(root.transform);
        SetupOverviewCamera(root.transform);

        Material floorMat = CreateMat("Mat_Floor", new Color(0.24f, 0.25f, 0.28f));
        Material wallMat = CreateMat("Mat_Wall", new Color(0.16f, 0.17f, 0.19f));
        Material redMat = CreateMat("Mat_Red", new Color(0.85f, 0.22f, 0.22f));
        Material blueMat = CreateMat("Mat_Blue", new Color(0.22f, 0.48f, 0.92f));
        Material yellowMat = CreateMat("Mat_Yellow", new Color(0.95f, 0.78f, 0.22f));
        Material rampMat = CreateMat("Mat_Ramp", new Color(1f, 0.55f, 0.12f));

        float width = 22f;
        float depth = 18f;
        float wallH = 8f;

        CreateBlock("Floor", new Vector3(0, -0.5f, 0), new Vector3(width, 1f, depth), floorMat, root.transform);
        CreateBlock("Wall_Top_North", new Vector3(0, wallH / 2f, depth / 2f + 0.5f), new Vector3(width + 2f, wallH, 1f), wallMat, root.transform);
        CreateBlock("Wall_Bottom_South", new Vector3(0, wallH / 2f, -depth / 2f - 0.5f), new Vector3(width + 2f, wallH, 1f), wallMat, root.transform);
        CreateBlock("Wall_Left_West", new Vector3(-width / 2f - 0.5f, wallH / 2f, 0), new Vector3(1f, wallH, depth), wallMat, root.transform);
        CreateBlock("Wall_Right_East", new Vector3(width / 2f + 0.5f, wallH / 2f, 0), new Vector3(1f, wallH, depth), wallMat, root.transform);

        Transform spawnsGroup = new GameObject("Spawns").transform;
        spawnsGroup.SetParent(root.transform);

        CreateSpawnPoint("Red_SpawnPoint", new Vector3(-9.5f, 0.1f, 0f), Quaternion.Euler(0, 90, 0), spawnsGroup);
        CreateBlock("Red_SpawnZone_Floor", new Vector3(-9.5f, 0.02f, 0f), new Vector3(2.5f, 0.05f, 6f), redMat, spawnsGroup);
        CreateBlock("Red_CoverWall", new Vector3(-7.2f, 1.1f, 0f), new Vector3(0.5f, 2.2f, 3.5f), redMat, spawnsGroup);

        CreateSpawnPoint("Blue_SpawnPoint", new Vector3(9.5f, 0.1f, 0f), Quaternion.Euler(0, -90, 0), spawnsGroup);
        CreateBlock("Blue_SpawnZone_Floor", new Vector3(9.5f, 0.02f, 0f), new Vector3(2.5f, 0.05f, 6f), blueMat, spawnsGroup);
        CreateBlock("Blue_CoverWall", new Vector3(7.2f, 1.1f, 0f), new Vector3(0.5f, 2.2f, 3.5f), blueMat, spawnsGroup);

        Transform balconyGroup = new GameObject("Balcony_Zone").transform;
        balconyGroup.SetParent(root.transform);

        CreateBlock("Balcony_Main", new Vector3(0f, 2.4f, 7.6f), new Vector3(8f, 0.3f, 2.8f), yellowMat, balconyGroup);
        CreateBlock("Balcony_Railing_Front", new Vector3(0f, 2.95f, 6.3f), new Vector3(8f, 0.85f, 0.2f), yellowMat, balconyGroup);
        CreateBlock("Balcony_Railing_Left", new Vector3(-3.9f, 2.95f, 6.6f), new Vector3(0.2f, 0.85f, 0.8f), yellowMat, balconyGroup);
        CreateBlock("Balcony_Railing_Right", new Vector3(3.9f, 2.95f, 6.6f), new Vector3(0.2f, 0.85f, 0.8f), yellowMat, balconyGroup);

        CreateRamp("Balcony_Ramp_Left", new Vector3(-9.2f, 0f, 7.6f), new Vector3(-4.0f, 2.4f, 7.6f), 2.4f, rampMat, balconyGroup);
        CreateRamp("Balcony_Ramp_Right", new Vector3(9.2f, 0f, 7.6f), new Vector3(4.0f, 2.4f, 7.6f), 2.4f, rampMat, balconyGroup);

        Transform centerGroup = new GameObject("Center_Zone").transform;
        centerGroup.SetParent(root.transform);

        CreateBlock("Center_Main", new Vector3(0f, 0.9f, 0.5f), new Vector3(3.2f, 1.8f, 3.2f), yellowMat, centerGroup);
        CreateRamp("Center_Ramp_Left", new Vector3(-4.6f, 0f, 0.5f), new Vector3(-1.6f, 1.8f, 0.5f), 2.4f, rampMat, centerGroup);
        CreateRamp("Center_Ramp_Right", new Vector3(4.6f, 0f, 0.5f), new Vector3(1.6f, 1.8f, 0.5f), 2.4f, rampMat, centerGroup);
        CreateBlock("Center_Step_North", new Vector3(0f, 0.45f, 2.7f), new Vector3(2.2f, 0.9f, 1.2f), yellowMat, centerGroup);
        CreateBlock("Center_Step_South", new Vector3(0f, 0.45f, -1.7f), new Vector3(2.2f, 0.9f, 1.2f), yellowMat, centerGroup);

        Transform meleeGroup = new GameObject("Melee_Room").transform;
        meleeGroup.SetParent(root.transform);

        CreateBlock("Melee_Corridor_Wall_Left", new Vector3(-3.3f, 1.4f, -6.2f), new Vector3(4.6f, 2.8f, 0.5f), yellowMat, meleeGroup);
        CreateBlock("Melee_Corridor_Wall_Right", new Vector3(3.3f, 1.4f, -6.2f), new Vector3(4.6f, 2.8f, 0.5f), yellowMat, meleeGroup);
        CreateBlock("Melee_Corridor_Lintel", new Vector3(0f, 2.55f, -6.2f), new Vector3(2.0f, 0.5f, 0.5f), yellowMat, meleeGroup);
        CreateBlock("Melee_Corridor_Side_Left", new Vector3(-5.6f, 1.4f, -6.8f), new Vector3(0.5f, 2.8f, 1.5f), yellowMat, meleeGroup);
        CreateBlock("Melee_Corridor_Side_Right", new Vector3(5.6f, 1.4f, -6.8f), new Vector3(0.5f, 2.8f, 1.5f), yellowMat, meleeGroup);

        Selection.activeGameObject = root;
        Debug.Log("Арена 1v1 с рампами, бортиком и коридором ближнего боя построена!");
    }

    private static void CreateRamp(string name, Vector3 bottomPoint, Vector3 topPoint, float width, Material mat, Transform parent)
    {
        Vector3 dir = topPoint - bottomPoint;
        float horizontalDist = new Vector2(dir.x, dir.z).magnitude;
        float height = topPoint.y - bottomPoint.y;
        float length = Mathf.Sqrt(horizontalDist * horizontalDist + height * height);
        float angle = Mathf.Atan2(height, horizontalDist) * Mathf.Rad2Deg;

        GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.name = name;
        ramp.transform.SetParent(parent);

        Vector3 flatDir = new Vector3(dir.x, 0f, dir.z).normalized;
        Quaternion yaw = Quaternion.LookRotation(flatDir);
        ramp.transform.localRotation = yaw * Quaternion.Euler(-angle, 0f, 0f);
        ramp.transform.localScale = new Vector3(width, 0.25f, length);

        Vector3 midPoint = (bottomPoint + topPoint) * 0.5f;
        Vector3 normal = ramp.transform.up;
        ramp.transform.localPosition = midPoint - normal * 0.125f;

        ramp.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void SetupLightingAndEnvironment(Transform parent)
    {
        Transform lightGroup = new GameObject("Lighting_Environment").transform;
        lightGroup.SetParent(parent);

        Light dirLight = Object.FindFirstObjectByType<Light>();
        if (dirLight == null || dirLight.type != LightType.Directional)
        {
            GameObject lightObj = new GameObject("Arena_DirectionalLight");
            lightObj.transform.SetParent(lightGroup);
            dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
        }

        dirLight.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        dirLight.color = new Color(1f, 0.96f, 0.90f);
        dirLight.intensity = 1.25f;
        dirLight.shadows = LightShadows.Soft;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.40f, 0.42f, 0.46f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.22f, 0.24f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.55f, 0.62f, 0.72f);
        RenderSettings.fogStartDistance = 20f;
        RenderSettings.fogEndDistance = 65f;

        GameObject probeObj = new GameObject("Arena_ReflectionProbe");
        probeObj.transform.SetParent(lightGroup);
        probeObj.transform.localPosition = new Vector3(0f, 3.5f, 0f);
        ReflectionProbe probe = probeObj.AddComponent<ReflectionProbe>();
        probe.size = new Vector3(26f, 12f, 22f);
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
    }

    private static void SetupOverviewCamera(Transform parent)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(parent);
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }

        cam.transform.position = new Vector3(0f, 13.5f, -15.5f);
        cam.transform.LookAt(new Vector3(0f, 1.2f, 1.5f));
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;
    }

    private static GameObject CreateBlock(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent);
        cube.transform.localPosition = pos;
        cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = mat;
        return cube;
    }

    private static void CreateSpawnPoint(string name, Vector3 pos, Quaternion rot, Transform parent)
    {
        GameObject sp = new GameObject(name);
        sp.transform.SetParent(parent);
        sp.transform.localPosition = pos;
        sp.transform.localRotation = rot;
    }

    private static Material CreateMat(string name, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        return new Material(shader) { name = name, color = color };
    }
}
