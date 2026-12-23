#if UNITY_EDITOR
using Faultline.Core;
using Faultline.Inventory;
using Faultline.Player;
using Faultline.Weapons;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public class TestRangeBuilder : EditorWindow
{
    private const string RootName = "Faultline_TestRange";
    private const string MaterialsFolder = "Assets/_Game/Art/Materials";
    private const string SpawnPointTag = "SpawnPoint";
    private const float DummyHealthAmount = 99999f;

    private float wallThickness = 0.25f;
    private float floorThickness = 0.2f;
    private bool createDirectionalLight = true;
    private bool createRoofPanels = true;

    private Material matConcrete;
    private Material matFloorDark;
    private Material matFloorRange;
    private Material matCeiling;
    private Material matMetal;
    private Material matWood;
    private Material matGlass;
    private Material matDirtSand;
    private Material matCover;
    private Material matCoverAccent;
    private Material matTargetBody;
    private Material matTargetHead;
    private Material matTargetGrid;
    private Material matHitscanLine;
    private Material matLaneLine;
    private Material matSignBack;
    private Material matLoot;
    private Material matLootStripe;
    private Material matExtractionSolid;
    private Material matExtractionZone;
    private Material matSpawnVisual;

    [MenuItem("Tools/Faultline/Test Range Builder Window")]
    public static void ShowWindow()
    {
        GetWindow<TestRangeBuilder>("Test Range Builder");
    }

    [MenuItem("Tools/Faultline/Build Test Range")]
    public static void BuildDefault()
    {
        TestRangeBuilder temp = CreateInstance<TestRangeBuilder>();
        temp.BuildTestRange(false);
        DestroyImmediate(temp);
    }

    private void OnGUI()
    {
        GUILayout.Label("Faultline — Test Range Builder", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        wallThickness = EditorGUILayout.Slider("Толщина стен (м)", wallThickness, 0.15f, 0.5f);
        floorThickness = EditorGUILayout.Slider("Толщина пола (м)", floorThickness, 0.1f, 0.5f);
        createDirectionalLight = EditorGUILayout.Toggle("Создать Directional Light", createDirectionalLight);
        createRoofPanels = EditorGUILayout.Toggle("Потолки бункера / балки ангара", createRoofPanels);

        EditorGUILayout.Space(8);
        EditorGUILayout.HelpBox(
            "Состав карты 'Faultline_TestRange':\n" +
            "• 01_ArmoryHub — бункер, столы, мишени 5м и 15м\n" +
            "• 02_BallisticsRange — галерея 320×30м (10..300м + 25м HITSCAN LIMIT)\n" +
            "• 03_MaterialImpacts — Concrete, Metal, Wood, Glass, Dirt/Sand\n" +
            "• 04_CQB_Arena — ангар 40×40м, 2 уровня, пандусы, укрытия, двери\n" +
            "• 05_ExtractionAndLoot — лут-ящики и ExtractionZone_Alpha\n" +
            "• 06_NetworkSpawns — SpawnPoint_01..08 (тег SpawnPoint)\n" +
            "• 07_Lighting — холодный свет Faultline + лампы\n\n" +
            "Материалы: " + MaterialsFolder,
            MessageType.Info
        );

        EditorGUILayout.Space(8);

        if (GUILayout.Button("Построить / Перестроить Test Range", GUILayout.Height(36)))
        {
            BuildTestRange(true);
        }

        EditorGUILayout.Space(4);

        if (GUILayout.Button("Очистить сцену от Test Range", GUILayout.Height(28)))
        {
            ClearTestRange();
        }
    }

    public void BuildTestRange(bool askBeforeRebuild)
    {
        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
        {
            if (askBeforeRebuild && !EditorUtility.DisplayDialog(
                "Rebuild Test Range",
                $"Объект '{RootName}' уже существует на сцене. Перестроить его?",
                "Да, перестроить",
                "Отмена"))
            {
                return;
            }
            Undo.DestroyObjectImmediate(existing);
        }

        EnsureMaterialsFolderExists();
        EnsureTagExists(SpawnPointTag);
        LoadOrCreateMaterials();

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Faultline Test Range");

        BuildArmoryHub(root.transform);
        BuildBallisticsRange(root.transform);
        BuildMaterialImpacts(root.transform);
        BuildCQBArena(root.transform);
        BuildExtractionAndLoot(root.transform);
        BuildNetworkSpawns(root.transform);
        BuildLighting(root.transform);

        AssetDatabase.SaveAssets();
        Selection.activeGameObject = root;
        Debug.Log($"[TestRangeBuilder] Карта '{RootName}' успешно построена! Материалы сохранены в {MaterialsFolder}");
    }

    public static void ClearTestRange()
    {
        GameObject existing = GameObject.Find(RootName);
        if (existing == null)
        {
            Debug.LogWarning($"[TestRangeBuilder] Объект '{RootName}' не найден на сцене.");
            return;
        }

        Undo.DestroyObjectImmediate(existing);
        Debug.Log($"[TestRangeBuilder] Объект '{RootName}' удалён со сцены.");
    }

    // -------------------------------------------------------------------------
    // 01. ARMORY HUB (X: -15..15, Z: -22..0, Height: 4.5m)
    // -------------------------------------------------------------------------
    private void BuildArmoryHub(Transform root)
    {
        GameObject group = CreateGroup("01_ArmoryHub", root);
        float wt = wallThickness;
        float ft = floorThickness;
        float ceilingH = 4.5f;

        // Пол
        CreateStaticBox("Floor_Armory", group.transform, -15f - wt, 15f + wt, -ft, 0f, -22f - wt, 0f, matFloorDark);

        // Потолок
        if (createRoofPanels)
        {
            CreateStaticBox("Ceiling_Armory", group.transform, -15f - wt, 15f + wt, ceilingH, ceilingH + ft, -22f - wt, 0f, matCeiling);
        }

        // Южная и Западная глухие стены
        CreateStaticBox("Wall_South", group.transform, -15f - wt, 15f + wt, 0f, ceilingH, -22f - wt, -22f, matConcrete);
        CreateStaticBox("Wall_West", group.transform, -15f - wt, -15f, 0f, ceilingH, -22f, 0f, matConcrete);

        // Северная стена с широким выходом на баллистический тир (проём X: -10..10, высота 3.8м)
        CreateStaticBox("Wall_North_West", group.transform, -15f - wt, -10f, 0f, ceilingH, -wt, 0f, matConcrete);
        CreateStaticBox("Wall_North_East", group.transform, 10f, 15f + wt, 0f, ceilingH, -wt, 0f, matConcrete);
        CreateStaticBox("Wall_North_Header", group.transform, -10f, 10f, 3.8f, ceilingH, -wt, 0f, matConcrete);

        // Восточная стена с выходом к стенду материалов и CQB-ангару (проём Z: -16..-8, высота 3.2м)
        CreateStaticBox("Wall_East_South", group.transform, 15f, 15f + wt, 0f, ceilingH, -22f, -16f, matConcrete);
        CreateStaticBox("Wall_East_North", group.transform, 15f, 15f + wt, 0f, ceilingH, -8f, 0f, matConcrete);
        CreateStaticBox("Wall_East_Header", group.transform, 15f, 15f + wt, 3.2f, ceilingH, -16f, -8f, matConcrete);

        // Внутренняя перегородка крытого мини-тира для теста отдачи (5м и 15м)
        CreateStaticBox("RecoilBay_Divider", group.transform, -3.2f, -2.9f, 0f, ceilingH, -22f, -2.5f, matConcrete);
        CreateStaticBox("RecoilBay_Backstop", group.transform, -15f, -3.2f, 0f, 3.2f, -2.5f, -2.0f, matCover);

        // Линия огня в мини-тире (Z = -20)
        CreateStaticBox("RecoilBay_FiringLine", group.transform, -14.5f, -3.5f, 0.005f, 0.02f, -20.15f, -19.85f, matHitscanLine);
        CreateStaticBox("RecoilBay_Bench", group.transform, -13.5f, -4.5f, 0f, 0.9f, -19.4f, -18.7f, matWood);

        // Мишень 5 метров (от Z = -20 -> Z = -15)
        CreateTargetDummy("Target_Armory_5M", group.transform, new Vector3(-11.0f, 0f, -15.0f), 180f, false);
        CreateFloorMarkerLabel("Label_Armory_5M", group.transform, new Vector3(-11.0f, 0.02f, -15.9f), "5M RECOIL", Color.white, 2.2f);
        CreateStaticBox("Line_Armory_5M", group.transform, -14.5f, -3.5f, 0.005f, 0.02f, -15.1f, -14.9f, matLaneLine);

        // Мишень 15 метров (от Z = -20 -> Z = -5)
        CreateTargetDummy("Target_Armory_15M", group.transform, new Vector3(-7.0f, 0f, -5.0f), 180f, false);
        CreateFloorMarkerLabel("Label_Armory_15M", group.transform, new Vector3(-7.0f, 0.02f, -5.9f), "15M GROUPING", Color.white, 2.2f);
        CreateStaticBox("Line_Armory_15M", group.transform, -14.5f, -3.5f, 0.005f, 0.02f, -5.1f, -4.9f, matLaneLine);

        // Столы под оружие (восточная часть бункера)
        CreateWeaponTable("WeaponTable_Rifles", group.transform, new Vector3(5.0f, 0f, -19.2f), 5.0f, 1.0f);
        CreateWeaponTable("WeaponTable_SMG_Pistols", group.transform, new Vector3(11.0f, 0f, -19.2f), 4.0f, 1.0f);
        CreateWeaponTable("WeaponTable_Attachments", group.transform, new Vector3(8.0f, 0f, -10.5f), 4.5f, 1.0f);

        // Навигационные таблички
        CreateOverheadSign("Sign_ToRange", group.transform, new Vector3(0f, 3.6f, -0.4f), new Vector3(9.5f, 0.9f, 0.15f), "BALLISTICS RANGE  ▲  10M — 300M", 180f, 3.0f, Color.white);
        CreateOverheadSign("Sign_ToMaterialsCQB", group.transform, new Vector3(14.7f, 3.0f, -12.0f), new Vector3(6.8f, 0.9f, 0.15f), "MATERIALS & CQB ARENA  ►", -90f, 2.5f, Color.white);
        CreateOverheadSign("Sign_RecoilBay", group.transform, new Vector3(-9.0f, 3.1f, -2.7f), new Vector3(7.0f, 0.8f, 0.15f), "INDOOR RECOIL TEST (5M / 15M)", 180f, 2.4f, new Color(1f, 0.86f, 0.4f));
    }

    // -------------------------------------------------------------------------
    // 02. BALLISTICS RANGE (X: -15..15, Z: 0..320, Width: 30m, Length: 320m)
    // -------------------------------------------------------------------------
    private void BuildBallisticsRange(Transform root)
    {
        GameObject group = CreateGroup("02_BallisticsRange", root);
        float wt = wallThickness;
        float ft = floorThickness;
        float rangeLength = 320f;
        float halfW = 15f;
        float sideWallH = 6.0f;

        // Основной пол галереи
        CreateStaticBox("Floor_BallisticsRange", group.transform, -halfW - wt, halfW + wt, -ft, 0f, 0f, rangeLength + 2f, matFloorRange);

        // Боковые стены галереи
        CreateStaticBox("Wall_Range_West", group.transform, -halfW - wt, -halfW, 0f, sideWallH, 0f, rangeLength + 2f, matConcrete);
        CreateStaticBox("Wall_Range_East", group.transform, halfW, halfW + wt, 0f, sideWallH, 0f, rangeLength + 2f, matConcrete);

        // Дальний пулеуловитель (320м)
        CreateStaticBox("Backstop_320M", group.transform, -halfW - wt, halfW + wt, 0f, 10.0f, rangeLength, rangeLength + 2.0f, matDirtSand);

        // Разметка линии огня 0M
        CreateStaticBox("FiringLine_0M", group.transform, -halfW, halfW, 0.005f, 0.025f, 0.0f, 0.35f, matHitscanLine);
        CreateFloorMarkerLabel("Label_FiringLine_0M", group.transform, new Vector3(0f, 0.03f, 1.3f), "0M — FIRING LINE", new Color(1f, 0.78f, 0.2f), 4.0f);

        // Огневые столы на старте тира
        CreateWeaponTable("RangeBench_West", group.transform, new Vector3(-8.0f, 0f, 0.8f), 4.0f, 0.9f);
        CreateWeaponTable("RangeBench_Center", group.transform, new Vector3(0.0f, 0f, 0.8f), 4.0f, 0.9f);
        CreateWeaponTable("RangeBench_East", group.transform, new Vector3(8.0f, 0f, 0.8f), 4.0f, 0.9f);

        // Продольные направляющие полосы для наглядности коридора
        CreateStaticBox("LaneStripe_West", group.transform, -12.0f, -11.8f, 0.004f, 0.015f, 0f, rangeLength, matLaneLine);
        CreateStaticBox("LaneStripe_East", group.transform, 11.8f, 12.0f, 0.004f, 0.015f, 0f, rangeLength, matLaneLine);

        // Дистанции с шахматным смещением по X, чтобы мишени не перекрывали друг друга с линии X = 0
        float[] distances = { 10f, 25f, 50f, 100f, 150f, 200f, 300f };
        float[] targetXOffsets = { -9.5f, -6.2f, -3.0f, 0.0f, 3.2f, 6.5f, 10.0f };
        string[] labels =
        {
            "10M",
            "25M - HITSCAN LIMIT",
            "50M",
            "100M",
            "150M",
            "200M",
            "300M"
        };

        for (int i = 0; i < distances.Length; i++)
        {
            float dist = distances[i];
            float targetX = targetXOffsets[i];
            bool isHitscanLimit = Mathf.Approximately(dist, 25f);

            string markerPrefix = $"Dist_{Mathf.RoundToInt(dist)}M";
            Color accentColor = isHitscanLimit ? new Color(1f, 0.62f, 0.12f) : Color.white;
            Material lineMat = isHitscanLimit ? matHitscanLine : matLaneLine;

            // Поперечная линия дистанции
            float lineWidth = isHitscanLimit ? 0.55f : 0.25f;
            CreateStaticBox($"Line_{markerPrefix}", group.transform, -halfW, halfW, 0.006f, 0.025f, dist - lineWidth * 0.5f, dist + lineWidth * 0.5f, lineMat);

            // Надпись на полу
            CreateFloorMarkerLabel($"FloorLabel_{markerPrefix}", group.transform, new Vector3(targetX, 0.03f, dist - 1.4f), labels[i], accentColor, isHitscanLimit ? 4.2f : 3.2f);

            // Арка / боковая табличка дистанции
            float signWidth = isHitscanLimit ? 11.5f : 4.2f;
            float signHeight = isHitscanLimit ? 1.5f : 1.0f;
            float signY = isHitscanLimit ? 5.2f : 3.4f;

            if (isHitscanLimit)
            {
                // Заметные оранжевые пилоны и портал границы хитскан/баллистика
                CreateStaticBox("HitscanLimit_Pillar_W", group.transform, -halfW, -halfW + 0.5f, 0f, 5.8f, dist - 0.25f, dist + 0.25f, matHitscanLine);
                CreateStaticBox("HitscanLimit_Pillar_E", group.transform, halfW - 0.5f, halfW, 0f, 5.8f, dist - 0.25f, dist + 0.25f, matHitscanLine);
                CreateStaticBox("HitscanLimit_Beam", group.transform, -halfW, halfW, 5.5f, 5.8f, dist - 0.2f, dist + 0.2f, matHitscanLine);
                CreateOverheadSign($"Sign_{markerPrefix}", group.transform, new Vector3(0f, signY, dist - 0.25f), new Vector3(signWidth, signHeight, 0.2f), labels[i], 180f, 4.4f, new Color(1f, 0.72f, 0.18f));
            }
            else
            {
                // Чёткие таблички на стенах и над мишенью
                float sideX = (i % 2 == 0) ? -halfW + 2.4f : halfW - 2.4f;
                CreateStaticBox($"SignPost_{markerPrefix}", group.transform, sideX - 0.1f, sideX + 0.1f, 0f, signY - 0.3f, dist - 0.1f, dist + 0.1f, matCover);
                float fontSize = dist >= 200f ? 6.2f : (dist >= 100f ? 4.8f : 3.6f);
                Vector3 boardSize = dist >= 200f ? new Vector3(6.8f, 2.0f, 0.2f) : new Vector3(signWidth, signHeight, 0.2f);
                CreateOverheadSign($"Sign_{markerPrefix}", group.transform, new Vector3(targetX, dist >= 200f ? 5.2f : 3.8f, dist + 1.1f), boardSize, labels[i], 180f, fontSize, accentColor);
            }

            // Манекен (голова + тело + ноги) + калибровочный щит падения пули (Bullet Drop Grid)
            CreateTargetDummy($"Target_{markerPrefix}", group.transform, new Vector3(targetX, 0f, dist), 180f, true);
        }
    }

    // -------------------------------------------------------------------------
    // 03. MATERIAL IMPACTS (X: 15..60, Z: -22..18)
    // -------------------------------------------------------------------------
    private void BuildMaterialImpacts(Transform root)
    {
        GameObject group = CreateGroup("03_MaterialImpacts", root);
        float ft = floorThickness;

        // Соединительная площадка от ArmoryHub к стенду материалов и входу в CQB-арену
        CreateStaticBox("Floor_MaterialCourtyard", group.transform, 15f, 60f, -ft, 0f, -22f, 18f, matFloorDark);

        // Общий пулеуловитель позади стен (для проверки прострелов)
        CreateStaticBox("Backstop_Materials", group.transform, 19f, 56f, 0f, 4.2f, 9.5f, 10.2f, matConcrete);

        // Огневой рубеж напротив 5 стен
        CreateStaticBox("Materials_FiringLine", group.transform, 21f, 54f, 0.006f, 0.025f, -6.15f, -5.85f, matLaneLine);
        CreateFloorMarkerLabel("Label_MaterialsFiringLine", group.transform, new Vector3(37.6f, 0.03f, -7.2f), "MATERIAL IMPACT & PENETRATION STAND", Color.white, 3.6f);

        float wallZ = 6.0f;
        float wallW = 4.0f;
        float wallH = 3.2f;
        float startX = 24.0f;
        float spacing = 6.8f;

        // 1. Concrete (Бетон)
        CreateMaterialTestWall(
            "Wall_Concrete", group.transform,
            new Vector3(startX + spacing * 0f, 0f, wallZ),
            wallW, wallH, 0.35f, matConcrete, "CONCRETE\n(БЕТОН)", false
        );

        // 2. Metal (Металл)
        CreateMaterialTestWall(
            "Wall_Metal", group.transform,
            new Vector3(startX + spacing * 1f, 0f, wallZ),
            wallW, wallH, 0.14f, matMetal, "METAL\n(МЕТАЛЛ)", false
        );

        // 3. Wood (Дерево)
        CreateMaterialTestWall(
            "Wall_Wood", group.transform,
            new Vector3(startX + spacing * 2f, 0f, wallZ),
            wallW, wallH, 0.18f, matWood, "WOOD\n(ДЕРЕВО)", false
        );

        // 4. Glass (Стекло — полупрозрачный URP Lit + металлическая рама)
        CreateMaterialTestWall(
            "Wall_Glass", group.transform,
            new Vector3(startX + spacing * 3f, 0f, wallZ),
            wallW, wallH, 0.06f, matGlass, "GLASS\n(СТЕКЛО)", true
        );

        // 5. Dirt/Sand (Земля / Песок)
        CreateMaterialTestWall(
            "Wall_DirtSand", group.transform,
            new Vector3(startX + spacing * 4f, 0f, wallZ),
            wallW, wallH, 0.65f, matDirtSand, "DIRT / SAND\n(ЗЕМЛЯ)", false
        );
    }

    // -------------------------------------------------------------------------
    // 04. CQB ARENA (40×40m Tactical Hangar, X: 18..58, Z: 18..58, Height: 7m)
    // -------------------------------------------------------------------------
    private void BuildCQBArena(Transform root)
    {
        GameObject group = CreateGroup("04_CQB_Arena", root);
        float ax0 = 18f;
        float az0 = 18f;
        float size = 40f;
        float wallH = 7.0f;
        float wt = wallThickness;
        float ft = floorThickness;
        float deckY = 3.2f;

        // Пол ангара
        CreateStaticBox("Floor_CQBArena", group.transform, ax0, ax0 + size, -ft, 0f, az0, az0 + size, matFloorDark);

        // Внешние стены ангара
        // Южная стена (вход со стенда материалов: проём X: 35..41, высота 3.6м)
        CreateStaticBox("Wall_CQB_South_W", group.transform, ax0 - wt, ax0 + 17f, 0f, wallH, az0 - wt, az0, matConcrete);
        CreateStaticBox("Wall_CQB_South_E", group.transform, ax0 + 23f, ax0 + size + wt, 0f, wallH, az0 - wt, az0, matConcrete);
        CreateStaticBox("Wall_CQB_South_Header", group.transform, ax0 + 17f, ax0 + 23f, 3.6f, wallH, az0 - wt, az0, matConcrete);

        // Северная стена (глухая)
        CreateStaticBox("Wall_CQB_North", group.transform, ax0 - wt, ax0 + size + wt, 0f, wallH, az0 + size, az0 + size + wt, matConcrete);

        // Западная стена (боковой дверной проём Z: 35..41, высота 3.2м)
        CreateStaticBox("Wall_CQB_West_S", group.transform, ax0 - wt, ax0, 0f, wallH, az0, az0 + 17f, matConcrete);
        CreateStaticBox("Wall_CQB_West_N", group.transform, ax0 - wt, ax0, 0f, wallH, az0 + 23f, az0 + size, matConcrete);
        CreateStaticBox("Wall_CQB_West_Header", group.transform, ax0 - wt, ax0, 3.2f, wallH, az0 + 17f, az0 + 23f, matConcrete);

        // Восточная стена (выход к зоне эвакуации: проём Z: 35..41, высота 3.6м)
        CreateStaticBox("Wall_CQB_East_S", group.transform, ax0 + size, ax0 + size + wt, 0f, wallH, az0, az0 + 17f, matConcrete);
        CreateStaticBox("Wall_CQB_East_N", group.transform, ax0 + size, ax0 + size + wt, 0f, wallH, az0 + 23f, az0 + size, matConcrete);
        CreateStaticBox("Wall_CQB_East_Header", group.transform, ax0 + size, ax0 + size + wt, 3.6f, wallH, az0 + 17f, az0 + 23f, matConcrete);

        // Балки крыши и боковые секции перекрытий (центр остаётся открытым как зенитный фонарь)
        if (createRoofPanels)
        {
            CreateStaticBox("Roof_CQB_WestStrip", group.transform, ax0 - wt, ax0 + 11f, wallH, wallH + ft, az0 - wt, az0 + size + wt, matCeiling);
            CreateStaticBox("Roof_CQB_EastStrip", group.transform, ax0 + 29f, ax0 + size + wt, wallH, wallH + ft, az0 - wt, az0 + size + wt, matCeiling);

            for (int b = 0; b < 5; b++)
            {
                float bz = az0 + 4f + b * 8f;
                CreateStaticBox($"RoofBeam_{b + 1}", group.transform, ax0 + 11f, ax0 + 29f, wallH - 0.35f, wallH + 0.15f, bz - 0.25f, bz + 0.25f, matMetal);
            }
        }

        // Двухуровневые мостики и мезонины (высота 3.2м)
        CreateStaticBox("Mezzanine_West", group.transform, ax0 + 2f, ax0 + 8f, deckY - 0.25f, deckY, az0 + 12f, az0 + 28f, matMetal);
        CreateStaticBox("Mezzanine_East", group.transform, ax0 + 32f, ax0 + 38f, deckY - 0.25f, deckY, az0 + 12f, az0 + 28f, matMetal);
        CreateStaticBox("Bridge_Center", group.transform, ax0 + 8f, ax0 + 32f, deckY - 0.25f, deckY, az0 + 18.5f, az0 + 21.5f, matMetal);

        // Опорные колонны под мезонинами и мостиком
        CreateStaticBox("Pillar_MW_SW", group.transform, ax0 + 2.2f, ax0 + 2.6f, 0f, deckY - 0.25f, az0 + 12.2f, az0 + 12.6f, matCover);
        CreateStaticBox("Pillar_MW_NW", group.transform, ax0 + 2.2f, ax0 + 2.6f, 0f, deckY - 0.25f, az0 + 27.4f, az0 + 27.8f, matCover);
        CreateStaticBox("Pillar_MW_Mid", group.transform, ax0 + 7.4f, ax0 + 7.8f, 0f, deckY - 0.25f, az0 + 12.2f, az0 + 12.6f, matCover);
        CreateStaticBox("Pillar_MW_MidN", group.transform, ax0 + 7.4f, ax0 + 7.8f, 0f, deckY - 0.25f, az0 + 27.4f, az0 + 27.8f, matCover);

        CreateStaticBox("Pillar_ME_SE", group.transform, ax0 + 37.4f, ax0 + 37.8f, 0f, deckY - 0.25f, az0 + 12.2f, az0 + 12.6f, matCover);
        CreateStaticBox("Pillar_ME_NE", group.transform, ax0 + 37.4f, ax0 + 37.8f, 0f, deckY - 0.25f, az0 + 27.4f, az0 + 27.8f, matCover);
        CreateStaticBox("Pillar_ME_Mid", group.transform, ax0 + 32.2f, ax0 + 32.6f, 0f, deckY - 0.25f, az0 + 12.2f, az0 + 12.6f, matCover);
        CreateStaticBox("Pillar_ME_MidN", group.transform, ax0 + 32.2f, ax0 + 32.6f, 0f, deckY - 0.25f, az0 + 27.4f, az0 + 27.8f, matCover);

        // Низкие перила на мостике и балконах (для стрельбы стоя/присев)
        float railH = 0.95f;
        CreateStaticBox("Rail_Bridge_South", group.transform, ax0 + 8f, ax0 + 32f, deckY, deckY + railH, az0 + 18.5f, az0 + 18.65f, matCoverAccent);
        CreateStaticBox("Rail_Bridge_North", group.transform, ax0 + 8f, ax0 + 32f, deckY, deckY + railH, az0 + 21.35f, az0 + 21.5f, matCoverAccent);
        CreateStaticBox("Rail_MW_East_S", group.transform, ax0 + 7.85f, ax0 + 8f, deckY, deckY + railH, az0 + 12f, az0 + 18.5f, matCoverAccent);
        CreateStaticBox("Rail_MW_East_N", group.transform, ax0 + 7.85f, ax0 + 8f, deckY, deckY + railH, az0 + 21.5f, az0 + 28f, matCoverAccent);
        CreateStaticBox("Rail_ME_West_S", group.transform, ax0 + 32f, ax0 + 32.15f, deckY, deckY + railH, az0 + 12f, az0 + 18.5f, matCoverAccent);
        CreateStaticBox("Rail_ME_West_N", group.transform, ax0 + 32f, ax0 + 32.15f, deckY, deckY + railH, az0 + 21.5f, az0 + 28f, matCoverAccent);

        // Пандусы с точным совпадением верхней кромки (без ступенек и щелей)
        CreateRamp("Ramp_West_UpNorth", group.transform, ax0 + 5.0f, az0 + 4.5f, az0 + 12.0f, 3.0f, deckY, 0.22f, true, matConcrete);
        CreateRamp("Ramp_East_UpSouth", group.transform, ax0 + 35.0f, az0 + 28.0f, az0 + 35.5f, 3.0f, deckY, 0.22f, false, matConcrete);

        // Центральный лабиринт / shoot-house под мостом (X: 31..45, Z: 31..45)
        float sx0 = ax0 + 13f;
        float sz0 = az0 + 13f;
        float shH = 2.7f;

        // Южная стена лабиринта с дверным проёмом
        CreateStaticBox("SH_South_L", group.transform, sx0, sx0 + 6f, 0f, shH, sz0, sz0 + 0.25f, matWood);
        CreateStaticBox("SH_South_R", group.transform, sx0 + 8f, sx0 + 14f, 0f, shH, sz0, sz0 + 0.25f, matWood);
        CreateStaticBox("SH_South_Header", group.transform, sx0 + 6f, sx0 + 8f, 2.2f, shH, sz0, sz0 + 0.25f, matWood);

        // Северная стена лабиринта с дверным проёмом
        CreateStaticBox("SH_North_L", group.transform, sx0, sx0 + 6f, 0f, shH, sz0 + 13.75f, sz0 + 14f, matWood);
        CreateStaticBox("SH_North_R", group.transform, sx0 + 8f, sx0 + 14f, 0f, shH, sz0 + 13.75f, sz0 + 14f, matWood);
        CreateStaticBox("SH_North_Header", group.transform, sx0 + 6f, sx0 + 8f, 2.2f, shH, sz0 + 13.75f, sz0 + 14f, matWood);

        // Западная и восточная стены с узкими проходами
        CreateStaticBox("SH_West_S", group.transform, sx0, sx0 + 0.25f, 0f, shH, sz0 + 0.25f, sz0 + 5.5f, matWood);
        CreateStaticBox("SH_West_N", group.transform, sx0, sx0 + 0.25f, 0f, shH, sz0 + 8.5f, sz0 + 13.75f, matWood);
        CreateStaticBox("SH_East_S", group.transform, sx0 + 13.75f, sx0 + 14f, 0f, shH, sz0 + 0.25f, sz0 + 5.5f, matWood);
        CreateStaticBox("SH_East_N", group.transform, sx0 + 13.75f, sx0 + 14f, 0f, shH, sz0 + 8.5f, sz0 + 13.75f, matWood);

        // Внутренняя перегородка с проходом (тест Q/E наклонов и зачистки углов)
        CreateStaticBox("SH_Inner_CenterWall_W", group.transform, sx0 + 2.8f, sx0 + 6.0f, 0f, shH, sz0 + 6.85f, sz0 + 7.1f, matCover);
        CreateStaticBox("SH_Inner_CenterWall_E", group.transform, sx0 + 8.0f, sx0 + 11.2f, 0f, shH, sz0 + 6.85f, sz0 + 7.1f, matCover);

        // Приоткрытые створки дверей (для отработки углов)
        CreateDoorPanel("CQB_Door_South", group.transform, new Vector3(sx0 + 6.0f, 0f, sz0 + 0.25f), 1.9f, 2.2f, 0.08f, -55f, matCoverAccent);
        CreateDoorPanel("CQB_Door_North", group.transform, new Vector3(sx0 + 8.0f, 0f, sz0 + 13.75f), 1.9f, 2.2f, 0.08f, 125f, matCoverAccent);

        // Разноуровневые укрытия (0.95м — присев, 1.55м — наклоны Q/E, 2.4м — полный рост)
        // Юго-Запад
        CreateStaticBox("Cover_SW_Low", group.transform, ax0 + 10.0f, ax0 + 13.5f, 0f, 0.95f, az0 + 6.0f, az0 + 6.8f, matCover);
        CreateStaticBox("Cover_SW_Lean", group.transform, ax0 + 15.5f, ax0 + 16.0f, 0f, 1.55f, az0 + 7.5f, az0 + 10.5f, matCoverAccent);
        // Юго-Восток
        CreateStaticBox("Cover_SE_Tall", group.transform, ax0 + 25.0f, ax0 + 28.0f, 0f, 2.4f, az0 + 6.0f, az0 + 6.5f, matCover);
        CreateStaticBox("Cover_SE_Low", group.transform, ax0 + 29.0f, ax0 + 31.0f, 0f, 0.95f, az0 + 9.0f, az0 + 10.5f, matCoverAccent);
        // Северо-Запад
        CreateStaticBox("Cover_NW_L1", group.transform, ax0 + 9.5f, ax0 + 10.0f, 0f, 1.55f, az0 + 30.0f, az0 + 33.5f, matCoverAccent);
        CreateStaticBox("Cover_NW_L2", group.transform, ax0 + 10.0f, ax0 + 13.0f, 0f, 1.55f, az0 + 33.0f, az0 + 33.5f, matCoverAccent);
        CreateStaticBox("Cover_NW_Low", group.transform, ax0 + 15.0f, ax0 + 18.0f, 0f, 0.95f, az0 + 30.0f, az0 + 30.8f, matCover);
        // Северо-Восток
        CreateStaticBox("Cover_NE_Tall", group.transform, ax0 + 24.0f, ax0 + 24.5f, 0f, 2.4f, az0 + 30.0f, az0 + 34.0f, matCover);
        CreateStaticBox("Cover_NE_Lean", group.transform, ax0 + 27.5f, ax0 + 30.5f, 0f, 1.55f, az0 + 32.0f, az0 + 32.5f, matCoverAccent);

        // Вывески на входах в ангар
        CreateOverheadSign("Sign_CQB_Entrance", group.transform, new Vector3(ax0 + 20f, 4.1f, az0 - 0.3f), new Vector3(7.0f, 1.0f, 0.2f), "CQB ARENA  (40×40M)", 0f, 3.0f, Color.white);
        CreateOverheadSign("Sign_CQB_ToExtract", group.transform, new Vector3(ax0 + size - 0.3f, 4.1f, az0 + 20f), new Vector3(7.2f, 1.0f, 0.2f), "EXTRACTION ALPHA  ►", 90f, 2.8f, new Color(0.28f, 1f, 0.45f));
    }

    // -------------------------------------------------------------------------
    // 05. EXTRACTION & LOOT (X: 58..76, Z: 26..46 + ящики по всей карте)
    // -------------------------------------------------------------------------
    private void BuildExtractionAndLoot(Transform root)
    {
        GameObject group = CreateGroup("05_ExtractionAndLoot", root);
        float ft = floorThickness;

        // Дорожка от восточного выхода CQB-ангара к площадке эвакуации
        CreateStaticBox("Floor_ExtractWalkway", group.transform, 58f, 62f, -ft, 0f, 34f, 42f, matFloorDark);
        // Площадка эвакуации
        CreateStaticBox("Floor_ExtractionPad", group.transform, 62f, 76f, -ft, 0f, 26f, 46f, matFloorDark);

        // Зона эвакуации ExtractionZone_Alpha с триггер-коллайдером
        Vector3 extractCenter = new Vector3(69f, 0f, 38f);
        GameObject zoneRoot = new GameObject("ExtractionZone_Alpha");
        zoneRoot.transform.SetParent(group.transform, false);
        zoneRoot.transform.position = extractCenter;

        BoxCollider trigger = zoneRoot.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 2.0f, 0f);
        trigger.size = new Vector3(8.0f, 4.0f, 8.0f);

        zoneRoot.AddComponent<NetworkIdentity>();
        ExtractionZone extractionZone = zoneRoot.AddComponent<ExtractionZone>();
        SerializedObject ezSo = new SerializedObject(extractionZone);
        SerializedProperty zoneNameProp = ezSo.FindProperty("zoneName");
        if (zoneNameProp != null) zoneNameProp.stringValue = "ExtractionZone_Alpha";
        SerializedProperty durationProp = ezSo.FindProperty("extractionDuration");
        if (durationProp != null) durationProp.floatValue = 7.0f;
        ezSo.ApplyModifiedPropertiesWithoutUndo();

        // Подсвеченная зелёная плита на земле
        GameObject pad = CreateStaticBox("Extract_GlowPad", zoneRoot.transform, -4.0f, 4.0f, 0.01f, 0.06f, -4.0f, 4.0f, matExtractionZone);
        DestroyImmediate(pad.GetComponent<Collider>());

        // Полупрозрачная граница-купол / контур
        GameObject aura = CreateStaticBox("Extract_VolumeVisual", zoneRoot.transform, -4.0f, 4.0f, 0.06f, 3.2f, -4.0f, 4.0f, matExtractionZone);
        DestroyImmediate(aura.GetComponent<Collider>());
        aura.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // 4 угловых маяка
        Vector2[] corners =
        {
            new Vector2(-4.0f, -4.0f),
            new Vector2(4.0f, -4.0f),
            new Vector2(-4.0f, 4.0f),
            new Vector2(4.0f, 4.0f)
        };
        for (int i = 0; i < corners.Length; i++)
        {
            CreateStaticBox(
                $"Extract_Beacon_{i + 1}",
                zoneRoot.transform,
                corners[i].x - 0.18f, corners[i].x + 0.18f,
                0f, 1.5f,
                corners[i].y - 0.18f, corners[i].y + 0.18f,
                matExtractionSolid
            );
        }

        // Табличка EXTRACTION POINT
        CreateStaticBox("Extract_SignPole", zoneRoot.transform, -0.1f, 0.1f, 0f, 4.2f, 4.2f, 4.4f, matMetal);
        CreateOverheadSign("Extract_SignBoard", zoneRoot.transform, new Vector3(0f, 4.4f, 4.15f), new Vector3(6.0f, 1.5f, 0.18f), "EXTRACTION POINT\nALPHA", 0f, 3.6f, new Color(0.28f, 1f, 0.45f));

        // Ящики лута в разных зонах карты
        CreateLootContainer("LootContainer_Armory", group.transform, new Vector3(12.8f, 0f, -3.5f), 0f);
        CreateLootContainer("LootContainer_RangeStart", group.transform, new Vector3(12.5f, 0f, 4.0f), -20f);
        CreateLootContainer("LootContainer_Materials", group.transform, new Vector3(52.5f, 0f, -12.0f), 15f);
        CreateLootContainer("LootContainer_CQB_Center", group.transform, new Vector3(38.0f, 0f, 35.0f), 0f);
        CreateLootContainer("LootContainer_CQB_WestMezz", group.transform, new Vector3(23.0f, 3.2f, 44.5f), 90f);
        CreateLootContainer("LootContainer_CQB_EastMezz", group.transform, new Vector3(53.0f, 3.2f, 31.5f), -90f);
        CreateLootContainer("LootContainer_ExtractionStaging", group.transform, new Vector3(65.0f, 0f, 29.0f), 30f);
    }

    // -------------------------------------------------------------------------
    // 06. NETWORK SPAWNS (SpawnPoint_01 .. SpawnPoint_08)
    // -------------------------------------------------------------------------
    private void BuildNetworkSpawns(Transform root)
    {
        GameObject group = CreateGroup("06_NetworkSpawns", root);

        (Vector3 pos, float yaw)[] spawns =
        {
            (new Vector3(0.0f, 0.05f, -18.0f), 0f),      // 01: Armory Hub (лицом в тир)
            (new Vector3(-11.0f, 0.05f, -19.2f), 0f),   // 02: Recoil Bay (лицом к 5м/15м)
            (new Vector3(10.5f, 0.05f, 2.5f), 0f),      // 03: Ballistics Range start
            (new Vector3(37.6f, 0.05f, -14.0f), 0f),    // 04: Material Impacts apron
            (new Vector3(22.0f, 0.05f, 22.0f), 45f),    // 05: CQB SW
            (new Vector3(22.0f, 0.05f, 54.0f), 135f),   // 06: CQB NW
            (new Vector3(54.0f, 0.05f, 54.0f), -135f),  // 07: CQB NE
            (new Vector3(69.0f, 0.05f, 28.0f), -35f)    // 08: Extraction staging
        };

        for (int i = 0; i < spawns.Length; i++)
        {
            GameObject sp = new GameObject($"SpawnPoint_{i + 1:00}");
            sp.transform.SetParent(group.transform, false);
            sp.transform.position = spawns[i].pos;
            sp.transform.rotation = Quaternion.Euler(0f, spawns[i].yaw, 0f);

            TrySetTag(sp, SpawnPointTag);

            // Визуальный указатель направления (тег EditorOnly — вырезается в билдах)
            GameObject visual = new GameObject("EditorVisual_Direction");
            visual.transform.SetParent(sp.transform, false);
            TrySetTag(visual, "EditorOnly");

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "SpawnDisc";
            disc.transform.SetParent(visual.transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            disc.transform.localScale = new Vector3(1.1f, 0.02f, 1.1f);
            disc.GetComponent<Renderer>().sharedMaterial = matSpawnVisual;
            DestroyImmediate(disc.GetComponent<Collider>());
            TrySetTag(disc, "EditorOnly");

            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shaft.name = "ForwardArrow_Shaft";
            shaft.transform.SetParent(visual.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 0.08f, 0.45f);
            shaft.transform.localScale = new Vector3(0.14f, 0.06f, 0.7f);
            shaft.GetComponent<Renderer>().sharedMaterial = matSpawnVisual;
            DestroyImmediate(shaft.GetComponent<Collider>());
            TrySetTag(shaft, "EditorOnly");

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "ForwardArrow_Head";
            head.transform.SetParent(visual.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.08f, 0.85f);
            head.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            head.transform.localScale = new Vector3(0.32f, 0.06f, 0.32f);
            head.GetComponent<Renderer>().sharedMaterial = matSpawnVisual;
            DestroyImmediate(head.GetComponent<Collider>());
            TrySetTag(head, "EditorOnly");

            GameObject labelGo = new GameObject("SpawnLabel");
            labelGo.transform.SetParent(visual.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            labelGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            TextMeshPro tmp = labelGo.AddComponent<TextMeshPro>();
            tmp.text = $"SP {i + 1:00}";
            tmp.fontSize = 2.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.25f, 0.9f, 1f);
            tmp.rectTransform.sizeDelta = new Vector2(2f, 1f);
            TrySetTag(labelGo, "EditorOnly");
        }
    }

    // -------------------------------------------------------------------------
    // 07. LIGHTING
    // -------------------------------------------------------------------------
    private void BuildLighting(Transform root)
    {
        GameObject group = CreateGroup("07_Lighting", root);

        if (createDirectionalLight)
        {
            GameObject sunGo = new GameObject("DirectionalLight_FaultlineOvercast");
            sunGo.transform.SetParent(group.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.84f, 0.90f, 0.98f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
        }

        // Свет внутри ArmoryHub
        CreatePointLight("Light_Armory_RecoilBay_1", group.transform, new Vector3(-9.0f, 4.0f, -16.0f), 16f, 2.0f, new Color(1f, 0.95f, 0.88f));
        CreatePointLight("Light_Armory_RecoilBay_2", group.transform, new Vector3(-9.0f, 4.0f, -7.0f), 16f, 2.0f, new Color(1f, 0.95f, 0.88f));
        CreatePointLight("Light_Armory_Tables_1", group.transform, new Vector3(6.0f, 4.0f, -16.0f), 18f, 2.2f, new Color(0.92f, 0.96f, 1f));
        CreatePointLight("Light_Armory_Tables_2", group.transform, new Vector3(6.0f, 4.0f, -6.0f), 18f, 2.0f, new Color(0.92f, 0.96f, 1f));

        // Свет внутри CQB-ангара
        CreatePointLight("Light_CQB_SW", group.transform, new Vector3(26f, 6.2f, 26f), 22f, 2.2f, new Color(0.88f, 0.94f, 1f));
        CreatePointLight("Light_CQB_NW", group.transform, new Vector3(26f, 6.2f, 50f), 22f, 2.2f, new Color(0.88f, 0.94f, 1f));
        CreatePointLight("Light_CQB_SE", group.transform, new Vector3(50f, 6.2f, 26f), 22f, 2.2f, new Color(0.88f, 0.94f, 1f));
        CreatePointLight("Light_CQB_NE", group.transform, new Vector3(50f, 6.2f, 50f), 22f, 2.2f, new Color(0.88f, 0.94f, 1f));
        CreatePointLight("Light_CQB_ShootHouse", group.transform, new Vector3(38f, 2.5f, 38f), 14f, 1.8f, new Color(1f, 0.88f, 0.72f));

        // Подсветка зоны эвакуации
        CreatePointLight("Light_Extraction_Green", group.transform, new Vector3(69f, 3.8f, 38f), 18f, 3.2f, new Color(0.2f, 1f, 0.42f));
    }

    // -------------------------------------------------------------------------
    // BUILDER HELPERS
    // -------------------------------------------------------------------------
    private void CreateMaterialTestWall(
        string name, Transform parent, Vector3 groundCenter,
        float width, float height, float thickness,
        Material wallMat, string labelText, bool addMetalFrame)
    {
        GameObject wallRoot = new GameObject(name);
        wallRoot.transform.SetParent(parent, false);
        wallRoot.transform.position = groundCenter;

        CreateStaticBox(
            $"{name}_Panel",
            wallRoot.transform,
            -width * 0.5f, width * 0.5f,
            0f, height,
            -thickness * 0.5f, thickness * 0.5f,
            wallMat
        );

        if (addMetalFrame)
        {
            float frameT = 0.1f;
            CreateStaticBox($"{name}_Frame_L", wallRoot.transform, -width * 0.5f - frameT, -width * 0.5f, 0f, height, -0.09f, 0.09f, matMetal);
            CreateStaticBox($"{name}_Frame_R", wallRoot.transform, width * 0.5f, width * 0.5f + frameT, 0f, height, -0.09f, 0.09f, matMetal);
            CreateStaticBox($"{name}_Frame_T", wallRoot.transform, -width * 0.5f - frameT, width * 0.5f + frameT, height, height + frameT, -0.09f, 0.09f, matMetal);
            CreateStaticBox($"{name}_Frame_B", wallRoot.transform, -width * 0.5f - frameT, width * 0.5f + frameT, 0f, 0.12f, -0.09f, 0.09f, matMetal);
        }

        CreateOverheadSign(
            $"{name}_Sign",
            wallRoot.transform,
            new Vector3(0f, height + 0.78f, 0f),
            new Vector3(3.6f, 1.05f, 0.14f),
            labelText,
            0f,
            2.6f,
            Color.white
        );
    }

    private void CreateTargetDummy(string name, Transform parent, Vector3 groundPos, float yaw, bool addDropGrid)
    {
        GameObject dummy = new GameObject(name);
        dummy.transform.SetParent(parent, false);
        dummy.transform.position = groundPos;
        dummy.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        // Основание-подставка
        CreateStaticBox("Target_Base", dummy.transform, -0.45f, 0.45f, 0f, 0.08f, -0.35f, 0.35f, matCover);

        // Ноги / нижняя часть
        CreateStaticBox("Target_Legs", dummy.transform, -0.22f, 0.22f, 0.08f, 0.88f, -0.11f, 0.11f, matCover);

        // Тело (торс)
        GameObject body = CreateStaticBox("Target_Body", dummy.transform, -0.26f, 0.26f, 0.88f, 1.58f, -0.14f, 0.14f, matTargetBody);

        // Голова (зона хедшота)
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Target_Head";
        head.transform.SetParent(dummy.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.76f, 0f);
        head.transform.localScale = Vector3.one * 0.30f;
        head.isStatic = true;
        head.GetComponent<Renderer>().sharedMaterial = matTargetHead;

        // Вертикальный щит для визуальной оценки падения пули (bullet drop) — вынесен из-под манекена!
        if (addDropGrid)
        {
            string suffix = name.StartsWith("Target_Dist_") ? name.Substring("Target_Dist_".Length) : name;
            GameObject grid = CreateStaticBox($"DropGrid_{suffix}", parent, -0.95f, 0.95f, 0f, 3.6f, -1.0f, -0.9f, matTargetGrid);
            grid.transform.position = dummy.transform.TransformPoint(new Vector3(0f, 1.8f, -0.95f));
            grid.transform.rotation = dummy.transform.rotation;
            for (int tick = 1; tick <= 6; tick++)
            {
                float y = tick * 0.5f;
                GameObject line = CreateStaticBox($"DropTick_{tick * 50}cm", grid.transform, -0.5f, 0.5f, -0.5f + y / 3.6f - 0.004f, -0.5f + y / 3.6f + 0.004f, 0.48f, 0.54f, matLaneLine);
                DestroyImmediate(line.GetComponent<Collider>());
            }
        }

        // Компонент здоровья и хитбоксы головы/тела для хитмаркеров и проверки урона
        SetupTargetDummyDamage(dummy, body, head);
    }

    private static void SetupTargetDummyDamage(GameObject dummy, GameObject body, GameObject head)
    {
        if (InheritsFromTypeName(typeof(PlayerHealth), "NetworkBehaviour"))
        {
            System.Type netIdType = FindComponentType("NetworkIdentity");
            if (netIdType != null && dummy.GetComponent(netIdType) == null)
            {
                dummy.AddComponent(netIdType);
            }
        }

        PlayerHealth health = dummy.GetComponent<PlayerHealth>() ?? dummy.AddComponent<PlayerHealth>();
        ConfigurePlayerHealth(health, TeamSide.Blue, DummyHealthAmount);

        ConfigureHitboxComponent(head, health, HitZone.Head, 2.0f);
        ConfigureHitboxComponent(body, health, HitZone.Body, 1.0f);
    }

    private static void ConfigurePlayerHealth(PlayerHealth health, TeamSide team, float maxHealth)
    {
        if (health == null) return;

        health.SetTeam(team);

        SerializedObject so = new SerializedObject(health);

        SerializedProperty teamProp = so.FindProperty("team");
        if (teamProp != null && teamProp.propertyType == SerializedPropertyType.Enum)
        {
            int matchedIndex = System.Array.FindIndex(
                teamProp.enumNames,
                n => string.Equals(n, team.ToString(), System.StringComparison.OrdinalIgnoreCase)
            );
            teamProp.enumValueIndex = matchedIndex >= 0 ? matchedIndex : (int)team;
        }

        SerializedProperty maxHealthProp = so.FindProperty("maxHealth");
        if (maxHealthProp != null)
        {
            maxHealthProp.floatValue = maxHealth;
        }

        SerializedProperty autoRespawnProp = so.FindProperty("autoRespawnForTesting");
        if (autoRespawnProp != null)
        {
            autoRespawnProp.boolValue = true;
        }

        SerializedProperty respawnDelayProp = so.FindProperty("respawnDelay");
        if (respawnDelayProp != null)
        {
            respawnDelayProp.floatValue = 2.0f;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureHitboxComponent(GameObject part, MonoBehaviour targetHealth, HitZone zone, float multiplier)
    {
        if (part == null) return;

        Hitbox hitbox = part.GetComponent<Hitbox>() ?? part.AddComponent<Hitbox>();
        SerializedObject so = new SerializedObject(hitbox);

        SerializedProperty zoneProp = so.FindProperty("hitZone");
        if (zoneProp != null && zoneProp.propertyType == SerializedPropertyType.Enum)
        {
            int matchedIndex = System.Array.FindIndex(
                zoneProp.enumNames,
                n => string.Equals(n, zone.ToString(), System.StringComparison.OrdinalIgnoreCase)
            );
            zoneProp.enumValueIndex = matchedIndex >= 0 ? matchedIndex : (int)zone;
        }

        SerializedProperty multProp = so.FindProperty("damageMultiplier");
        if (multProp != null)
        {
            multProp.floatValue = multiplier;
        }

        SerializedProperty targetProp = so.FindProperty("damageableTarget");
        if (targetProp != null)
        {
            targetProp.objectReferenceValue = targetHealth;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static System.Type FindComponentType(string typeName)
    {
        System.Reflection.Assembly[] assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            System.Type[] types;
            try
            {
                types = assemblies[i].GetTypes();
            }
            catch (System.Reflection.ReflectionTypeLoadException ex)
            {
                types = ex.Types;
            }

            if (types == null) continue;

            for (int j = 0; j < types.Length; j++)
            {
                System.Type t = types[j];
                if (t == null) continue;
                if (t.Name == typeName && typeof(Component).IsAssignableFrom(t) && !t.IsAbstract)
                {
                    return t;
                }
            }
        }

        return null;
    }

    private static bool InheritsFromTypeName(System.Type type, string baseTypeName)
    {
        System.Type current = type;
        while (current != null)
        {
            if (current.Name == baseTypeName) return true;
            current = current.BaseType;
        }
        return false;
    }

    private void CreateWeaponTable(string name, Transform parent, Vector3 groundPos, float width, float depth)
    {
        GameObject table = new GameObject(name);
        table.transform.SetParent(parent, false);
        table.transform.position = groundPos;

        float h = 0.9f;
        CreateStaticBox("Top", table.transform, -width * 0.5f, width * 0.5f, h - 0.08f, h, -depth * 0.5f, depth * 0.5f, matWood);
        CreateStaticBox("Leg_FL", table.transform, -width * 0.5f + 0.1f, -width * 0.5f + 0.22f, 0f, h - 0.08f, -depth * 0.5f + 0.1f, -depth * 0.5f + 0.22f, matMetal);
        CreateStaticBox("Leg_FR", table.transform, width * 0.5f - 0.22f, width * 0.5f - 0.1f, 0f, h - 0.08f, -depth * 0.5f + 0.1f, -depth * 0.5f + 0.22f, matMetal);
        CreateStaticBox("Leg_BL", table.transform, -width * 0.5f + 0.1f, -width * 0.5f + 0.22f, 0f, h - 0.08f, depth * 0.5f - 0.22f, depth * 0.5f - 0.1f, matMetal);
        CreateStaticBox("Leg_BR", table.transform, width * 0.5f - 0.22f, width * 0.5f - 0.1f, 0f, h - 0.08f, depth * 0.5f - 0.22f, depth * 0.5f - 0.1f, matMetal);
    }

    private void CreateLootContainer(string name, Transform parent, Vector3 groundPos, float yaw)
    {
        GameObject crate = new GameObject(name);
        crate.transform.SetParent(parent, false);
        crate.transform.position = groundPos;
        crate.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        CreateStaticBox("Crate_Body", crate.transform, -0.55f, 0.55f, 0f, 0.65f, -0.35f, 0.35f, matLoot);
        CreateStaticBox("Crate_LidStripe", crate.transform, -0.56f, 0.56f, 0.65f, 0.72f, -0.36f, 0.36f, matLootStripe);

        crate.AddComponent<NetworkIdentity>();
        LootContainer lootContainer = crate.AddComponent<LootContainer>();
        ItemData[] items = Resources.LoadAll<ItemData>("Items");
        SerializedObject lcSo = new SerializedObject(lootContainer);
        SerializedProperty cNameProp = lcSo.FindProperty("containerName");
        if (cNameProp != null) cNameProp.stringValue = name;
        SerializedProperty openDistProp = lcSo.FindProperty("openDistance");
        if (openDistProp != null) openDistProp.floatValue = 2.5f;
        SerializedProperty tableProp = lcSo.FindProperty("possibleLoot");
        if (tableProp != null && items != null && items.Length > 0)
        {
            tableProp.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                tableProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
        lcSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject labelGo = new GameObject("Loot_Label");
        labelGo.transform.SetParent(crate.transform, false);
        labelGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        TextMeshPro tmp = labelGo.AddComponent<TextMeshPro>();
        tmp.text = "LOOT";
        tmp.fontSize = 2.6f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.85f, 0.2f);
        tmp.rectTransform.sizeDelta = new Vector2(2f, 0.8f);
    }

    private void CreateRamp(
        string name, Transform parent,
        float centerX, float zStart, float zEnd,
        float width, float riseHeight, float thickness,
        bool risesTowardsPlusZ, Material mat)
    {
        float run = Mathf.Abs(zEnd - zStart);
        float slopeLen = Mathf.Sqrt(run * run + riseHeight * riseHeight);
        float angleRad = Mathf.Atan2(riseHeight, run);
        float angleDeg = angleRad * Mathf.Rad2Deg;

        Vector3 mid = new Vector3(centerX, riseHeight * 0.5f, (zStart + zEnd) * 0.5f);
        Vector3 topNormal = risesTowardsPlusZ
            ? new Vector3(0f, Mathf.Cos(angleRad), -Mathf.Sin(angleRad))
            : new Vector3(0f, Mathf.Cos(angleRad), Mathf.Sin(angleRad));

        GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.name = name;
        ramp.transform.SetParent(parent, false);
        ramp.isStatic = true;
        ramp.transform.localPosition = mid - topNormal * (thickness * 0.5f);
        ramp.transform.localRotation = Quaternion.Euler(risesTowardsPlusZ ? -angleDeg : angleDeg, 0f, 0f);
        ramp.transform.localScale = new Vector3(width, thickness, slopeLen);
        if (mat != null) ramp.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private void CreateDoorPanel(string name, Transform parent, Vector3 hingePos, float width, float height, float thickness, float yawDeg, Material mat)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(parent, false);
        pivot.transform.position = hingePos;
        pivot.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

        CreateStaticBox("DoorLeaf", pivot.transform, 0f, width, 0f, height, -thickness * 0.5f, thickness * 0.5f, mat);
    }

    private void CreateOverheadSign(
        string name, Transform parent, Vector3 pos, Vector3 boardSize,
        string text, float yawDeg, float fontSize, Color textColor)
    {
        GameObject sign = new GameObject(name);
        sign.transform.SetParent(parent, false);
        sign.transform.position = pos;
        sign.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Board";
        board.transform.SetParent(sign.transform, false);
        board.transform.localScale = boardSize;
        board.isStatic = true;
        board.GetComponent<Renderer>().sharedMaterial = matSignBack;
        DestroyImmediate(board.GetComponent<Collider>());

        GameObject frontText = new GameObject("Text_Front");
        frontText.transform.SetParent(sign.transform, false);
        frontText.transform.localPosition = new Vector3(0f, 0f, -boardSize.z * 0.55f);
        frontText.transform.localRotation = Quaternion.identity;
        TextMeshPro tmpF = frontText.AddComponent<TextMeshPro>();
        tmpF.text = text;
        tmpF.fontSize = fontSize;
        tmpF.alignment = TextAlignmentOptions.Center;
        tmpF.color = textColor;
        tmpF.rectTransform.sizeDelta = new Vector2(boardSize.x * 0.94f, boardSize.y * 0.9f);

        GameObject backText = new GameObject("Text_Back");
        backText.transform.SetParent(sign.transform, false);
        backText.transform.localPosition = new Vector3(0f, 0f, boardSize.z * 0.55f);
        backText.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        TextMeshPro tmpB = backText.AddComponent<TextMeshPro>();
        tmpB.text = text;
        tmpB.fontSize = fontSize;
        tmpB.alignment = TextAlignmentOptions.Center;
        tmpB.color = textColor;
        tmpB.rectTransform.sizeDelta = new Vector2(boardSize.x * 0.94f, boardSize.y * 0.9f);
    }

    private void CreateFloorMarkerLabel(string name, Transform parent, Vector3 pos, string text, Color color, float fontSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = new Vector2(8f, 1.5f);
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

    private static void CreatePointLight(string name, Transform parent, Vector3 pos, float range, float intensity, Color color)
    {
        GameObject lightGo = new GameObject(name);
        lightGo.transform.SetParent(parent, false);
        lightGo.transform.position = pos;
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = range;
        l.intensity = intensity;
        l.color = color;
        l.shadows = LightShadows.Soft;
    }

    // -------------------------------------------------------------------------
    // MATERIALS & TAGS
    // -------------------------------------------------------------------------
    private void LoadOrCreateMaterials()
    {
        matConcrete = GetOrCreateLitMaterial("M_TR_Concrete", new Color(0.68f, 0.70f, 0.73f), 0.0f, 0.18f);
        matFloorDark = GetOrCreateLitMaterial("M_TR_FloorDark", new Color(0.30f, 0.32f, 0.35f), 0.05f, 0.25f);
        matFloorRange = GetOrCreateLitMaterial("M_TR_FloorRange", new Color(0.42f, 0.44f, 0.46f), 0.0f, 0.15f);
        matCeiling = GetOrCreateLitMaterial("M_TR_Ceiling", new Color(0.50f, 0.52f, 0.56f), 0.05f, 0.20f);
        matMetal = GetOrCreateLitMaterial("M_TR_Metal", new Color(0.46f, 0.50f, 0.55f), 0.85f, 0.62f);
        matWood = GetOrCreateLitMaterial("M_TR_Wood", new Color(0.56f, 0.39f, 0.22f), 0.0f, 0.22f);
        matGlass = GetOrCreateTransparentMaterial("M_TR_Glass", new Color(0.55f, 0.84f, 0.96f, 0.32f), 0.92f);
        matDirtSand = GetOrCreateLitMaterial("M_TR_DirtSand", new Color(0.62f, 0.51f, 0.35f), 0.0f, 0.08f);

        matCover = GetOrCreateLitMaterial("M_TR_Cover", new Color(0.28f, 0.31f, 0.35f), 0.10f, 0.28f);
        matCoverAccent = GetOrCreateLitMaterial("M_TR_CoverAccent", new Color(0.84f, 0.48f, 0.16f), 0.05f, 0.32f);

        matTargetBody = GetOrCreateLitMaterial("M_TR_TargetBody", new Color(0.86f, 0.84f, 0.80f), 0.0f, 0.20f);
        matTargetHead = GetOrCreateLitMaterial("M_TR_TargetHead", new Color(0.92f, 0.18f, 0.16f), 0.0f, 0.35f);
        matTargetGrid = GetOrCreateLitMaterial("M_TR_TargetGrid", new Color(0.16f, 0.18f, 0.21f), 0.0f, 0.15f);

        matHitscanLine = GetOrCreateEmissiveMaterial("M_TR_HitscanLine", new Color(1f, 0.58f, 0.10f), new Color(0.9f, 0.45f, 0.05f) * 1.4f);
        matLaneLine = GetOrCreateLitMaterial("M_TR_LaneLine", new Color(0.88f, 0.88f, 0.90f), 0.0f, 0.25f);
        matSignBack = GetOrCreateLitMaterial("M_TR_SignBack", new Color(0.11f, 0.12f, 0.14f), 0.25f, 0.35f);

        matLoot = GetOrCreateLitMaterial("M_TR_Loot", new Color(0.26f, 0.34f, 0.22f), 0.2f, 0.3f);
        matLootStripe = GetOrCreateLitMaterial("M_TR_LootStripe", new Color(0.95f, 0.72f, 0.12f), 0.1f, 0.4f);

        matExtractionSolid = GetOrCreateEmissiveMaterial("M_TR_ExtractionSolid", new Color(0.15f, 0.88f, 0.38f), new Color(0.12f, 0.95f, 0.38f) * 1.8f);
        matExtractionZone = GetOrCreateTransparentMaterial("M_TR_ExtractionZone", new Color(0.12f, 0.95f, 0.38f, 0.22f), 0.5f, true, new Color(0.12f, 0.95f, 0.38f) * 1.4f);

        matSpawnVisual = GetOrCreateEmissiveMaterial("M_TR_SpawnVisual", new Color(0.15f, 0.82f, 1.0f), new Color(0.10f, 0.72f, 1.0f) * 1.2f);
    }

    private static Shader FindLitShader()
    {
        return Shader.Find("Universal Render Pipeline/Lit")
            ?? Shader.Find("HDRP/Lit")
            ?? Shader.Find("Standard");
    }

    private static Material GetOrCreateLitMaterial(string fileName, Color color, float metallic, float smoothness)
    {
        string path = $"{MaterialsFolder}/{fileName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        mat = new Material(FindLitShader());
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static Material GetOrCreateEmissiveMaterial(string fileName, Color color, Color emissionColor)
    {
        string path = $"{MaterialsFolder}/{fileName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        mat = new Material(FindLitShader());
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", emissionColor);
            mat.EnableKeyword("_EMISSION");
        }

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static Material GetOrCreateTransparentMaterial(
        string fileName,
        Color color,
        float smoothness,
        bool emissive = false,
        Color emissionColor = default)
    {
        string path = $"{MaterialsFolder}/{fileName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        mat = new Material(FindLitShader());
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);

        // Настройка URP Lit в режим Transparent
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetShaderPassEnabled("ShadowCaster", false);
        mat.renderQueue = (int)RenderQueue.Transparent;

        if (emissive && mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", emissionColor);
            mat.EnableKeyword("_EMISSION");
        }

        AssetDatabase.CreateAsset(mat, path);
        return mat;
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

    private static void EnsureTagExists(string tagName)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return;

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        if (tagsProp == null) return;

        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            SerializedProperty t = tagsProp.GetArrayElementAtIndex(i);
            if (t.stringValue == tagName) return;
        }

        int insertIndex = tagsProp.arraySize;
        tagsProp.InsertArrayElementAtIndex(insertIndex);
        tagsProp.GetArrayElementAtIndex(insertIndex).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }

    private static void TrySetTag(GameObject go, string tagName)
    {
        try
        {
            go.tag = tagName;
        }
        catch (UnityException ex)
        {
            Debug.LogWarning($"[TestRangeBuilder] Не удалось назначить тег '{tagName}' объекту '{go.name}': {ex.Message}");
        }
    }
}
#endif