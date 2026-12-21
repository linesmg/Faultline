#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Faultline.Level1;

public class Level1Builder : EditorWindow
{
    private const string RootName = "Level1_Faultline";
    private const string MaterialsFolder = "Assets/_Game/Art/Materials";

    private float wallThickness = 0.2f;
    private float floorThickness = 0.2f;
    private float spawnCeiling = 3.5f;
    private float arenaCeiling = 5.0f;
    private float balconyHeight = 1.8f;
    private float doorHeight = 2.5f;

    [MenuItem("Tools/Faultline/Level 1 Builder Window")]
    public static void ShowWindow()
    {
        GetWindow<Level1Builder>("Level 1 Builder");
    }

    [MenuItem("Tools/Faultline/Build Level 1")]
    public static void BuildDefault()
    {
        Level1Builder temp = CreateInstance<Level1Builder>();
        temp.BuildLevel();
        DestroyImmediate(temp);
    }

    [MenuItem("Tools/Faultline/Toggle Ceilings")]
    public static void ToggleCeilings()
    {
        GameObject root = GameObject.Find(RootName);
        if (root == null)
        {
            Debug.LogWarning("[Level1Builder] Сперва соберите уровень 'Level1_Faultline'.");
            return;
        }

        Undo.RecordObject(root, "Toggle Level 1 Ceilings");
        int toggled = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("Ceiling"))
            {
                Undo.RecordObject(t.gameObject, "Toggle Ceiling");
                t.gameObject.SetActive(!t.gameObject.activeSelf);
                toggled++;
            }
        }
        Debug.Log($"[Level1Builder] Переключена видимость потолков: {toggled} шт.");
    }

    private void OnGUI()
    {
        GUILayout.Label("Level 1: Faultline — Параметры", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        wallThickness = EditorGUILayout.Slider("Толщина стен (м)", wallThickness, 0.1f, 0.5f);
        floorThickness = EditorGUILayout.Slider("Толщина пола (м)", floorThickness, 0.1f, 0.5f);
        spawnCeiling = EditorGUILayout.Slider("Потолок спавна (м)", spawnCeiling, 2.8f, 5.0f);
        arenaCeiling = EditorGUILayout.Slider("Потолок арены (м)", arenaCeiling, 3.5f, 8.0f);
        balconyHeight = EditorGUILayout.Slider("Высота балконов (м)", balconyHeight, 1.2f, 2.6f);
        doorHeight = EditorGUILayout.Slider("Высота дверей (м)", doorHeight, 2.0f, 3.0f);

        EditorGUILayout.Space(10);
        EditorGUILayout.HelpBox("Материалы сохраняются в:\n" + MaterialsFolder, MessageType.Info);
        EditorGUILayout.Space(6);

        if (GUILayout.Button("Построить / Перестроить Level 1", GUILayout.Height(34)))
        {
            BuildLevel();
        }

        if (GUILayout.Button("Показать / Скрыть потолки", GUILayout.Height(26)))
        {
            ToggleCeilings();
        }
    }

    public void BuildLevel()
    {
        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog(
                "Rebuild Level 1",
                "Объект 'Level1_Faultline' уже существует на сцене. Перестроить его?",
                "Да, перестроить", "Отмена"))
            {
                return;
            }
            Undo.DestroyObjectImmediate(existing);
        }

        EnsureMaterialsFolderExists();

        // Создаём или загружаем сохранённые материалы в Assets/_Game/Art/Materials
        Material wallMat = GetOrCreateMaterial("M_L1_Wall", new Color(0.82f, 0.82f, 0.84f));
        Material floorMat = GetOrCreateMaterial("M_L1_Floor", new Color(0.45f, 0.47f, 0.50f));
        Material ceilingMat = GetOrCreateMaterial("M_L1_Ceiling", new Color(0.65f, 0.65f, 0.68f));
        Material balconyMat = GetOrCreateMaterial("M_L1_Balcony", new Color(0.55f, 0.57f, 0.60f));
        Material orangeBoxMat = GetOrCreateMaterial("M_L1_OrangeBox", new Color(0.95f, 0.52f, 0.12f));
        Material doorUnlockedMat = GetOrCreateMaterial("M_L1_DoorUnlocked", new Color(0.95f, 0.82f, 0.15f));
        Material doorLockedMat = GetOrCreateMaterial("M_L1_DoorLocked", new Color(0.85f, 0.42f, 0.10f));
        Material infoStandMat = GetOrCreateMaterial("M_L1_InfoStand", new Color(0.18f, 0.78f, 0.30f));
        Material coverMat = GetOrCreateMaterial("M_L1_Cover", new Color(0.32f, 0.34f, 0.38f));
        Material enemyMat = GetOrCreateMaterial("M_L1_EnemyMarker", new Color(0.90f, 0.18f, 0.18f));
        Material friendlyMat = GetOrCreateMaterial("M_L1_FriendlyMarker", new Color(0.18f, 0.85f, 0.25f));
        AssetDatabase.SaveAssets();

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Level 1 - Faultline");

        float wt = wallThickness;
        float ft = floorThickness;

        // 1. SPAWN ROOM (W: 8m, L: 10m)
        GameObject spawnGroup = CreateGroup("01_SpawnRoom", root.transform);
        CreateStaticBox("Floor", spawnGroup.transform, -wt, 8f + wt, -ft, 0f, -wt, 10f + wt, floorMat);
        CreateStaticBox("Ceiling", spawnGroup.transform, -wt, 8f + wt, spawnCeiling, spawnCeiling + ft, -wt, 10f + wt, ceilingMat);

        CreateStaticBox("Wall_West", spawnGroup.transform, -wt, 0f, 0f, spawnCeiling, -wt, 10f + wt, wallMat);
        CreateStaticBox("Wall_North", spawnGroup.transform, 0f, 8f, 0f, spawnCeiling, 10f, 10f + wt, wallMat);
        CreateStaticBox("Wall_South", spawnGroup.transform, 0f, 8f, 0f, spawnCeiling, -wt, 0f, wallMat);

        CreateStaticBox("Wall_East_South", spawnGroup.transform, 8f, 8f + wt, 0f, spawnCeiling, -wt, 4f, wallMat);
        CreateStaticBox("Wall_East_North", spawnGroup.transform, 8f, 8f + wt, 0f, spawnCeiling, 6f, 10f + wt, wallMat);
        CreateStaticBox("Wall_East_Header", spawnGroup.transform, 8f, 8f + wt, doorHeight, spawnCeiling, 4f, 6f, wallMat);

        // 2. CORRIDOR (L:5 / W:3 -> L:3 -> L:2)
        GameObject corridorGroup = CreateGroup("02_Corridor", root.transform);
        CreateStaticBox("Floor_Seg1", corridorGroup.transform, 8f + wt, 13f + wt, -ft, 0f, 4f - wt, 6f + wt, floorMat);
        CreateStaticBox("Floor_Seg2", corridorGroup.transform, 11f - wt, 13f + wt, -ft, 0f, 6f + wt, 9f + wt, floorMat);
        CreateStaticBox("Floor_Seg3", corridorGroup.transform, 13f + wt, 15f, -ft, 0f, 7f - wt, 9f + wt, floorMat);

        CreateStaticBox("Ceiling_Seg1", corridorGroup.transform, 8f + wt, 13f + wt, spawnCeiling, spawnCeiling + ft, 4f - wt, 6f + wt, ceilingMat);
        CreateStaticBox("Ceiling_Seg2", corridorGroup.transform, 11f - wt, 13f + wt, spawnCeiling, spawnCeiling + ft, 6f + wt, 9f + wt, ceilingMat);
        CreateStaticBox("Ceiling_Seg3", corridorGroup.transform, 13f + wt, 15f, spawnCeiling, spawnCeiling + ft, 7f - wt, 9f + wt, ceilingMat);

        CreateStaticBox("Wall_Seg1_Top (W:3m)", corridorGroup.transform, 8f + wt, 11f - wt, 0f, spawnCeiling, 6f, 6f + wt, wallMat);
        CreateStaticBox("Wall_Seg1_Bottom (L:5m)", corridorGroup.transform, 8f + wt, 13f + wt, 0f, spawnCeiling, 4f - wt, 4f, wallMat);
        CreateStaticBox("Wall_Seg2_Left (L:3m)", corridorGroup.transform, 11f - wt, 11f, 0f, spawnCeiling, 6f, 9f + wt, wallMat);
        CreateStaticBox("Wall_Seg2_Right (L:3m)", corridorGroup.transform, 13f, 13f + wt, 0f, spawnCeiling, 4f, 7f, wallMat);
        CreateStaticBox("Wall_Seg3_Top", corridorGroup.transform, 11f, 15f, 0f, spawnCeiling, 9f, 9f + wt, wallMat);
        CreateStaticBox("Wall_Seg3_Bottom (L:2m)", corridorGroup.transform, 13f + wt, 15f, 0f, spawnCeiling, 7f - wt, 7f, wallMat);

        // 3. MAIN ARENA (W: 15m, L: 15m)
        float ax0 = 15f + wt;
        float az0 = -6.0f;

        GameObject arenaGroup = CreateGroup("03_MainArena", root.transform);
        CreateStaticBox("Floor", arenaGroup.transform, 15f, ax0 + 15f + wt, -ft, 0f, az0 - wt, az0 + 15f + wt, floorMat);
        CreateStaticBox("Ceiling", arenaGroup.transform, 15f, ax0 + 15f + wt, arenaCeiling, arenaCeiling + ft, az0 - wt, az0 + 15f + wt, ceilingMat);

        CreateStaticBox("Wall_North", arenaGroup.transform, 15f, ax0 + 15f, 0f, arenaCeiling, az0 + 15f, az0 + 15f + wt, wallMat);
        CreateStaticBox("Wall_South", arenaGroup.transform, 15f, ax0 + 15f + wt, 0f, arenaCeiling, az0 - wt, az0, wallMat);

        CreateStaticBox("Wall_West_South", arenaGroup.transform, 15f, ax0, 0f, arenaCeiling, az0, 7f, wallMat);
        CreateStaticBox("Wall_West_DoorHeader", arenaGroup.transform, 15f, ax0, doorHeight, arenaCeiling, 7f, 9f, wallMat);

        CreateStaticBox("Wall_East_South", arenaGroup.transform, ax0 + 15f, ax0 + 15f + wt, 0f, arenaCeiling, az0, 0.5f, wallMat);
        CreateStaticBox("Wall_East_North", arenaGroup.transform, ax0 + 15f, ax0 + 15f + wt, 0f, arenaCeiling, 2.5f, az0 + 15f, wallMat);
        CreateStaticBox("Wall_East_DoorHeader", arenaGroup.transform, ax0 + 15f, ax0 + 15f + wt, doorHeight, arenaCeiling, 0.5f, 2.5f, wallMat);

        // 4. BALCONIES & ORANGE BOXES
        GameObject platformGroup = CreateGroup("04_Balconies_And_Boxes", root.transform);
        CreateStaticBox("Balcony_NW (1x3m)", platformGroup.transform, ax0 + 2.5f, ax0 + 3.5f, 0f, balconyHeight, az0 + 12f, az0 + 15f, balconyMat);
        CreateStaticBox("OrangeBox_NW (1x1x1m)", platformGroup.transform, ax0 + 1.5f, ax0 + 2.5f, 0f, 1.0f, az0 + 12.5f, az0 + 13.5f, orangeBoxMat);

        CreateStaticBox("Balcony_SW (2x1m)", platformGroup.transform, ax0 + 2.0f, ax0 + 4.0f, 0f, balconyHeight, az0 + 1.2f, az0 + 2.2f, balconyMat);
        CreateStaticBox("OrangeBox_SW (1x1x1m)", platformGroup.transform, ax0 + 2.5f, ax0 + 3.5f, 0f, 1.0f, az0 + 0.0f, az0 + 1.0f, orangeBoxMat);

        CreateStaticBox("Balcony_MidRight (2x2m)", platformGroup.transform, ax0 + 10.0f, ax0 + 12.0f, 0f, balconyHeight, az0 + 4.0f, az0 + 6.0f, balconyMat);

        // 5. COVER WALLS
        GameObject coverGroup = CreateGroup("05_CoverWalls", root.transform);
        float coverH = 1.6f;

        CreateStaticBox("Cover_TopRight_Stub", coverGroup.transform, ax0 + 11.8f, ax0 + 12.0f, 0f, coverH, az0 + 13.6f, az0 + 15.0f, coverMat);
        CreateStaticBox("Cover_TopRight_L1", coverGroup.transform, ax0 + 13.0f, ax0 + 13.2f, 0f, coverH, az0 + 13.0f, az0 + 15.0f, coverMat);
        CreateStaticBox("Cover_TopRight_L2", coverGroup.transform, ax0 + 13.2f, ax0 + 14.3f, 0f, coverH, az0 + 13.0f, az0 + 13.2f, coverMat);

        CreateStaticBox("Cover_Stepped_1", coverGroup.transform, ax0 + 11.4f, ax0 + 12.5f, 0f, coverH, az0 + 11.3f, az0 + 11.5f, coverMat);
        CreateStaticBox("Cover_Stepped_2", coverGroup.transform, ax0 + 12.3f, ax0 + 12.5f, 0f, coverH, az0 + 9.5f, az0 + 11.3f, coverMat);
        CreateStaticBox("Cover_Stepped_3", coverGroup.transform, ax0 + 12.5f, ax0 + 13.8f, 0f, coverH, az0 + 9.5f, az0 + 9.7f, coverMat);

        CreateStaticBox("Cover_SW_Top", coverGroup.transform, ax0 + 1.4f, ax0 + 4.6f, 0f, 1.2f, az0 + 2.8f, az0 + 3.0f, coverMat);
        CreateStaticBox("Cover_SW_Left", coverGroup.transform, ax0 + 1.4f, ax0 + 1.6f, 0f, 1.2f, az0 + 2.3f, az0 + 2.8f, coverMat);
        CreateStaticBox("Cover_SW_Right", coverGroup.transform, ax0 + 4.4f, ax0 + 4.6f, 0f, 1.2f, az0 + 2.3f, az0 + 2.8f, coverMat);

        CreateStaticBox("Cover_MidRight_Left", coverGroup.transform, ax0 + 9.3f, ax0 + 9.5f, 0f, coverH, az0 + 4.2f, az0 + 5.8f, coverMat);
        CreateStaticBox("Cover_MidRight_Right", coverGroup.transform, ax0 + 12.8f, ax0 + 13.0f, 0f, coverH, az0 + 4.4f, az0 + 6.4f, coverMat);
        CreateStaticBox("Cover_MidRight_BottomV", coverGroup.transform, ax0 + 10.9f, ax0 + 11.1f, 0f, 1.2f, az0 + 2.5f, az0 + 3.3f, coverMat);
        CreateStaticBox("Cover_MidRight_BottomH", coverGroup.transform, ax0 + 10.2f, ax0 + 11.8f, 0f, 1.2f, az0 + 2.3f, az0 + 2.5f, coverMat);

        // 6. DOORS (с LevelDoor + триггерами)
        GameObject doorsGroup = CreateGroup("06_Doors", root.transform);
        CreateInteractiveDoor("Door_01_SpawnExit", doorsGroup.transform, new Vector3(8f + wt * 0.5f, 0f, 5f), wt * 0.7f, doorHeight, 2f, doorUnlockedMat, doorLockedMat, false);
        CreateInteractiveDoor("Door_02_ArenaEntrance", doorsGroup.transform, new Vector3(15f + wt * 0.5f, 0f, 8f), wt * 0.7f, doorHeight, 2f, doorUnlockedMat, doorLockedMat, false);
        LevelDoor exitDoor = CreateInteractiveDoor("Door_03_Exit_LockedUntilObjective", doorsGroup.transform, new Vector3(ax0 + 15f + wt * 0.5f, 0f, 1.5f), wt * 0.7f, doorHeight, 2f, doorUnlockedMat, doorLockedMat, true);

        // 7. MARKERS & ENTITIES
        GameObject markersGroup = CreateGroup("07_Markers_Entities", root.transform);

        GameObject playerSpawn = new GameObject("PlayerSpawn");
        playerSpawn.transform.SetParent(markersGroup.transform, false);
        playerSpawn.transform.position = new Vector3(1.5f, 0f, 5.0f);
        playerSpawn.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

        GameObject infoStand = CreateStaticBox("StandWithInfo (1.5x1.8m)", markersGroup.transform, 7.2f, 7.5f, 0f, 1.8f, 2.0f, 3.5f, infoStandMat);
        CreateInfoStandText(infoStand.transform);

        CreateStaticBox("WeaponRack_OptionalPlaceholder", markersGroup.transform, 2.0f, 4.0f, 0f, 1.0f, 0.2f, 0.7f, coverMat);

        List<LevelActorMarker> actors = new List<LevelActorMarker>
        {
            CreateActorMarker("Enemy_01_SW", markersGroup.transform, new Vector3(ax0 + 0.9f, 0f, az0 + 0.9f), ActorAlignment.Enemy, enemyMat),
            CreateActorMarker("Enemy_02_NE", markersGroup.transform, new Vector3(ax0 + 14.0f, 0f, az0 + 14.0f), ActorAlignment.Enemy, enemyMat),
            CreateActorMarker("Enemy_03_SE", markersGroup.transform, new Vector3(ax0 + 14.0f, 0f, az0 + 0.9f), ActorAlignment.Enemy, enemyMat),
            CreateActorMarker("Friendly_01_TopCenter", markersGroup.transform, new Vector3(ax0 + 7.5f, 0f, az0 + 13.0f), ActorAlignment.Friendly, friendlyMat),
            CreateActorMarker("Friendly_02_OnBalcony", markersGroup.transform, new Vector3(ax0 + 11.0f, balconyHeight, az0 + 5.0f), ActorAlignment.Friendly, friendlyMat)
        };

        // Подключаем менеджер миссии на корень уровня
        Level1ObjectiveManager objectiveManager = root.AddComponent<Level1ObjectiveManager>();
        objectiveManager.Configure(exitDoor, actors, 3);

        // 8. LIGHTING
        GameObject lightsGroup = CreateGroup("08_Lighting", root.transform);
        CreatePointLight("Light_SpawnRoom", lightsGroup.transform, new Vector3(4.0f, spawnCeiling - 0.4f, 5.0f), 14f, 1.2f);
        CreatePointLight("Light_Corridor", lightsGroup.transform, new Vector3(12.0f, spawnCeiling - 0.4f, 6.5f), 10f, 1.0f);
        CreatePointLight("Light_Arena_NW", lightsGroup.transform, new Vector3(ax0 + 4.0f, arenaCeiling - 0.5f, az0 + 11.0f), 16f, 1.4f);
        CreatePointLight("Light_Arena_NE", lightsGroup.transform, new Vector3(ax0 + 11.0f, arenaCeiling - 0.5f, az0 + 11.0f), 16f, 1.4f);
        CreatePointLight("Light_Arena_SW", lightsGroup.transform, new Vector3(ax0 + 4.0f, arenaCeiling - 0.5f, az0 + 4.0f), 16f, 1.4f);
        CreatePointLight("Light_Arena_SE", lightsGroup.transform, new Vector3(ax0 + 11.0f, arenaCeiling - 0.5f, az0 + 4.0f), 16f, 1.4f);

        Selection.activeGameObject = root;
        Debug.Log("[Level1Builder] Уровень 'Level1_Faultline' успешно построен! Материалы сохранены в " + MaterialsFolder);
    }

    private static GameObject CreateGroup(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject CreateStaticBox(
        string name, Transform parent,
        float xMin, float xMax,
        float yMin, float yMax,
        float zMin, float zMax,
        Material mat)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.isStatic = true;

        cube.transform.localPosition = new Vector3(
            (xMin + xMax) * 0.5f,
            (yMin + yMax) * 0.5f,
            (zMin + zMax) * 0.5f
        );
        cube.transform.localScale = new Vector3(
            Mathf.Abs(xMax - xMin),
            Mathf.Abs(yMax - yMin),
            Mathf.Abs(zMax - zMin)
        );

        if (mat != null)
            cube.GetComponent<Renderer>().sharedMaterial = mat;

        return cube;
    }

    private static LevelDoor CreateInteractiveDoor(
        string name, Transform parent, Vector3 baseCenterPos,
        float thickness, float height, float width,
        Material unlockedMat, Material lockedMat, bool lockedByDefault)
    {
        GameObject doorRoot = new GameObject(name);
        doorRoot.transform.SetParent(parent, false);
        doorRoot.transform.position = baseCenterPos + new Vector3(0f, height * 0.5f, 0f);

        BoxCollider trigger = doorRoot.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(3.2f, height, width + 0.4f);

        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "DoorPanel";
        panel.transform.SetParent(doorRoot.transform, false);
        panel.transform.localPosition = Vector3.zero;
        panel.transform.localScale = new Vector3(thickness, height, width);

        LevelDoor door = doorRoot.AddComponent<LevelDoor>();
        door.Configure(panel.transform, unlockedMat, lockedMat, lockedByDefault);
        return door;
    }

    private static LevelActorMarker CreateActorMarker(
        string name, Transform parent, Vector3 groundPos,
        ActorAlignment alignment, Material mat)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        marker.name = name;
        marker.transform.SetParent(parent, false);
        marker.transform.position = groundPos + new Vector3(0f, 0.9f, 0f);
        marker.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);

        if (mat != null)
            marker.GetComponent<Renderer>().sharedMaterial = mat;

        LevelActorMarker actor = marker.AddComponent<LevelActorMarker>();
        actor.Configure(alignment, 100f);
        return actor;
    }

        private static void CreateInfoStandText(Transform standTransform)
    {
        GameObject textGo = new GameObject("InfoText_3D");
        textGo.transform.SetParent(standTransform, false);
        textGo.transform.localPosition = new Vector3(-0.55f, 0.1f, 0f);
        textGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        TMPro.TextMeshPro tmp = textGo.AddComponent<TMPro.TextMeshPro>();
        tmp.text = "LEVEL 1: FAULTLINE\n\nOBJECTIVE:\nKill 3 Enemies (RED)\n\nWARNING:\nDo NOT kill Friendlies (GREEN)!";
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.fontSize = 1.6f;
        tmp.color = Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(1.4f, 1.6f);
    }

    private static void CreatePointLight(string name, Transform parent, Vector3 pos, float range, float intensity)
    {
        GameObject lightGo = new GameObject(name);
        lightGo.transform.SetParent(parent, false);
        lightGo.transform.position = pos;
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = range;
        l.intensity = intensity;
        l.shadows = LightShadows.Soft;
    }

    private static void EnsureMaterialsFolderExists()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Game"))
            AssetDatabase.CreateFolder("Assets", "_Game");
        if (!AssetDatabase.IsValidFolder("Assets/_Game/Art"))
            AssetDatabase.CreateFolder("Assets/_Game", "Art");
        if (!AssetDatabase.IsValidFolder(MaterialsFolder))
            AssetDatabase.CreateFolder("Assets/_Game/Art", "Materials");
    }

    private static Material GetOrCreateMaterial(string fileName, Color color)
    {
        string path = $"{MaterialsFolder}/{fileName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("HDRP/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
#endif