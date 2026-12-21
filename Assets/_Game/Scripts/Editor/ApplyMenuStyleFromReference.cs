// ApplyMenuStyleFromReference.cs
// Put in Assets/Editor/ApplyMenuStyleFromReference.cs
// Uses Play-Bold SDF / Play-Regular SDF with proportions matched to the FAULTLINE reference (1920x1080),
// layered soft cyan tech-line glow + hotspot flare, subtle left vignette scrim, DEPLOY backdrop,
// title subtitle, top-right profile badge, and aligned footer.
// Leaves Divider and BackPhoto untouched.

using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public class ApplyMenuStyleFromReference : EditorWindow
{
    private const string CanvasName = "MainMenu_Canvas";
    private const string PanelName = "Main_Panel";
    private const string GeneratedFolder = "Assets/_Game/Art/UI/Generated";

    private const float LogoLeftX = 121f;
    private const float LineLeftX = 115f;
    private const float MenuTextX = 152f;

    private static readonly Color Cyan = new Color32(34, 211, 238, 255);
    private static readonly Color CyanCore = new Color32(165, 240, 255, 255);
    private static readonly Color CyanGlow = new Color32(0, 200, 255, 255);
    private static readonly Color Normal = new Color32(212, 220, 230, 255);
    private static readonly Color Dim = new Color32(164, 176, 194, 255);
    private static readonly Color FooterColor = new Color32(154, 168, 187, 220);
    private static readonly Color SubtitleColor = new Color32(110, 130, 153, 255);        // #6E8299
    private static readonly Color DeployBackdropColor = new Color32(8, 14, 24, 180);    // RGBA(8, 14, 24, 180)
    private static readonly Color DeployBorderColor = new Color32(0, 191, 255, 130);    // Translucent #00BFFF
    private static readonly Color ProfileBackdropColor = new Color32(8, 14, 24, 175);
    private static readonly Color ProfileStatusColor = new Color32(0, 191, 255, 255);   // #00BFFF
    private static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

    [MenuItem("Tools/FAULTLINE/Apply Menu Style From Reference (Fixed Layout)")]
    private static void Open() => GetWindow<ApplyMenuStyleFromReference>("FAULTLINE Menu Fix");

    private void OnGUI()
    {
        EditorGUILayout.LabelField("FAULTLINE — Menu Layout & AAA Polish", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Matches reference proportions (1920x1080): Play-Bold / Play-Regular SDF sizing, " +
            "DEPLOY translucent fade backdrop with 1px cyan outline, FAULTLINE subtitle, " +
            "top-right profile badge, subtle left scrim, and aligned footer. " +
            "Divider and BackPhoto are never modified or deleted.",
            MessageType.Info);

        if (GUILayout.Button("Repair Existing Menu Layout", GUILayout.Height(38)))
            Apply();
    }

    private static void Apply()
    {
        GameObject canvas = GameObject.Find(CanvasName);
        if (!canvas)
        {
            EditorUtility.DisplayDialog("FAULTLINE", "MainMenu_Canvas not found. Open the MainMenu scene first.", "OK");
            return;
        }

        GameObject panelObject = FindChild(canvas.transform, PanelName);
        if (!panelObject)
        {
            EditorUtility.DisplayDialog("FAULTLINE", "Main_Panel not found.", "OK");
            return;
        }

        RectTransform panel = panelObject.GetComponent<RectTransform>();
        if (!panel)
        {
            EditorUtility.DisplayDialog("FAULTLINE", "Main_Panel has no RectTransform.", "OK");
            return;
        }

        // Load Play-Bold SDF and Play-Regular SDF from anywhere in Assets.
        TMP_FontAsset playBold = FindFontAsset("Play-Bold");
        TMP_FontAsset playRegular = FindFontAsset("Play-Regular");
        if (!playBold) playBold = playRegular;
        if (!playRegular) playRegular = playBold;

        // Generate persistent soft gradient sprites for AAA line/glow falloff, left scrim, and DEPLOY backdrop.
        Sprite softGlowSprite = CreateOrUpdateGradientSprite("UI_GlowBar_Soft.png", 256, 64, GradientMode.GlowBar);
        Sprite glowCoreSprite = CreateOrUpdateGradientSprite("UI_GlowCore_Soft.png", 256, 32, GradientMode.GlowCore);
        Sprite hotspotFlareSprite = CreateOrUpdateGradientSprite("UI_HotspotFlare.png", 256, 64, GradientMode.HotspotFlare);
        Sprite lineFadeLeftSprite = CreateOrUpdateGradientSprite("UI_LineFadeLeft.png", 256, 8, GradientMode.FadeLeftOnly);
        Sprite lineFadeRightSprite = CreateOrUpdateGradientSprite("UI_LineFadeRight.png", 256, 8, GradientMode.FadeRightOnly);
        Sprite separatorFadeSprite = CreateOrUpdateGradientSprite("UI_SeparatorFade.png", 256, 8, GradientMode.FadeBothEnds);
        Sprite leftScrimSprite = CreateOrUpdateGradientSprite("UI_LeftScrim_Soft.png", 256, 8, GradientMode.LeftScrim);
        Sprite deployBackdropSprite = CreateOrUpdateGradientSprite("UI_DeployBackdrop_Fade.png", 256, 8, GradientMode.DeployBackdropFade);

        Undo.RegisterFullObjectHierarchyUndo(canvas, "Apply FAULTLINE AAA Menu Layout");

        // Keep 1080p vertical proportions consistent across Free Aspect and 16:9.
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
        }

        // Full-stretch Main_Panel.
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        panel.sizeDelta = Vector2.zero;

        Canvas.ForceUpdateCanvases();

        // Remove flat dark overlay tint on "Background" if present (never touches "BackPhoto").
        GameObject bgOverlay = FindDirectChild(canvas.transform, "Background");
        if (bgOverlay)
        {
            Image bgImage = bgOverlay.GetComponent<Image>();
            if (bgImage)
            {
                bgImage.color = Clear;
                bgImage.raycastTarget = false;
            }
        }

        // Add subtle left-to-right dark gradient scrim behind menu items so text pops like the reference.
        ConfigureLeftScrim(panel, leftScrimSprite);

        // Logo / Title + Subtitle
        GameObject titleObj = FindChild(panel, "Title");
        ConfigureTitle(titleObj, playBold);
        ConfigureTitleSubtitle(panel, titleObj, playRegular);

        // Primary hero button: DEPLOY (pure white, Play-Bold, matched cap height ~42px & width ~282px)
        GameObject spObj = FindChild(panel, "Btn_Singleplayer");
        if (spObj) spObj.SetActive(true);
        ConfigureButton(
            spObj,
            "DEPLOY",
            overrideLocalization: true,
            new Vector2(MenuTextX, -396f),
            new Vector2(500f, 64f),
            58f,
            11f,
            Color.white,
            playBold);

        // Translucent dark fade backdrop with 1px left/top cyan outline resting on Divider.
        ConfigureDeployBackdrop(spObj, panel, canvas.transform, deployBackdropSprite, lineFadeRightSprite);

        // Hide Btn_Multiplayer without deleting it.
        GameObject mpObj = FindChild(panel, "Btn_Multiplayer");
        if (mpObj) mpObj.SetActive(false);

        // Glowing cyan tech line if Hero_TechLine exists (Divider is never modified or deleted).
        ConfigureTechLine(
            FindChild(panel, "Hero_TechLine"),
            softGlowSprite,
            glowCoreSprite,
            hotspotFlareSprite,
            lineFadeLeftSprite,
            lineFadeRightSprite);

        // Secondary navigation buttons (Play-Regular, matched cap height ~20px & exact vertical cadence).
        ConfigureSecondaryNavButton(FindChild(panel, "Btn_Operators"), new Vector2(MenuTextX, -496f), playRegular);
        ConfigureSecondaryNavButton(FindChild(panel, "Btn_Loadout"), new Vector2(MenuTextX, -552f), playRegular);
        ConfigureSecondaryNavButton(FindChild(panel, "Btn_Missions"), new Vector2(MenuTextX, -608f), playRegular);
        ConfigureSecondaryNavButton(FindChild(panel, "Btn_Inventory"), new Vector2(MenuTextX, -663f), playRegular);
        ConfigureSecondaryNavButton(FindChild(panel, "Btn_Profile"), new Vector2(MenuTextX, -717f), playRegular);

        // Soft-fading thin separator between PROFILE and SETTINGS.
        GameObject separator = FindChild(panel, "Settings_Separator");
        if (separator)
        {
            RectTransform sepRect = separator.GetComponent<RectTransform>();
            if (sepRect)
                SetTopLeft(sepRect, new Vector2(90f, -807f), new Vector2(350f, 1.5f));

            Image sepImg = separator.GetComponent<Image>();
            if (sepImg)
            {
                sepImg.sprite = separatorFadeSprite;
                sepImg.type = Image.Type.Simple;
                sepImg.color = new Color(0.64f, 0.74f, 0.86f, 0.52f);
                sepImg.raycastTarget = false;
            }
        }

        // System buttons: SETTINGS & EXIT (matched cap height ~17px).
        ConfigureButton(
            FindChild(panel, "Btn_Settings"),
            "SETTINGS",
            overrideLocalization: false,
            new Vector2(MenuTextX, -831f),
            new Vector2(320f, 40f),
            23f,
            3.5f,
            Dim,
            playRegular);

        ConfigureButton(
            FindChild(panel, "Btn_Quit"),
            "EXIT",
            overrideLocalization: true,
            new Vector2(MenuTextX, -874f),
            new Vector2(320f, 40f),
            23f,
            3.5f,
            Dim,
            playRegular);

        // Keep VerticalLine aligned next to DEPLOY without changing its active state (often used on hover).
        GameObject markerObject = FindChild(panel, "VerticalLine");
        if (markerObject)
        {
            RectTransform marker = markerObject.GetComponent<RectTransform>();
            if (marker)
                SetTopLeft(marker, new Vector2(MenuTextX - 16f, -405f), new Vector2(3f, 46f));

            Graphic markerGraphic = markerObject.GetComponent<Graphic>();
            if (markerGraphic)
            {
                markerGraphic.color = Cyan;
                markerGraphic.raycastTarget = false;
            }
        }

        // Top-right profile badge (60px inset from top and right).
        ConfigureTopRightProfileBadge(panel, playBold, playRegular);

        // Footer polish with explicit bottom-left / bottom-right anchoring.
        AlignFooter(canvas.transform, playRegular);

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(panelObject);
        EditorSceneManager.MarkSceneDirty(canvas.scene);

        string fontStatus = (playBold && playRegular)
            ? $"Fonts applied: {playBold.name} & {playRegular.name}."
            : "Play SDF font not found in Assets — kept existing fonts.";

        EditorUtility.DisplayDialog(
            "FAULTLINE",
            $"Menu layout updated with AAA polish.\n{fontStatus}\nDivider and BackPhoto preserved.\nCheck Game view (16:9) before saving.",
            "OK");
    }

    private static void ConfigureLeftScrim(RectTransform panel, Sprite leftScrimSprite)
    {
        if (!panel || !leftScrimSprite) return;

        Image scrimImg = EnsureChildImage(panel, "Menu_LeftScrim", out RectTransform scrimRect);
        scrimRect.anchorMin = Vector2.zero;
        scrimRect.anchorMax = Vector2.one;
        scrimRect.pivot = new Vector2(0.5f, 0.5f);
        scrimRect.offsetMin = Vector2.zero;
        scrimRect.offsetMax = Vector2.zero;
        scrimRect.localScale = Vector3.one;
        scrimRect.localRotation = Quaternion.identity;
        scrimRect.SetAsFirstSibling();

        scrimImg.sprite = leftScrimSprite;
        scrimImg.type = Image.Type.Simple;
        scrimImg.color = new Color(0f, 0.015f, 0.03f, 0.55f);
        scrimImg.raycastTarget = false;
    }

    private static void ConfigureTitle(GameObject titleObject, TMP_FontAsset fallbackFont)
    {
        if (!titleObject) return;

        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        if (!titleRect) return;

        TMP_Text titleText = titleObject.GetComponent<TMP_Text>();
        if (titleText)
        {
            if (fallbackFont)
            {
                titleText.font = fallbackFont;
                titleText.fontSharedMaterial = fallbackFont.material;
            }
            SetTopLeft(titleRect, new Vector2(LogoLeftX, -220f), new Vector2(680f, 88f));
            titleText.alignment = TextAlignmentOptions.MidlineLeft;
            titleText.fontSize = 76f;
            titleText.fontStyle = FontStyles.UpperCase;
            titleText.characterSpacing = 6f;
            titleText.color = Color.white;
            titleText.faceColor = Color.white;
            titleText.enableAutoSizing = false;
            titleText.overflowMode = TextOverflowModes.Overflow;
            titleText.raycastTarget = false;
            return;
        }

        Image titleImage = titleObject.GetComponent<Image>();
        if (titleImage && titleImage.sprite)
        {
            titleImage.preserveAspect = true;
            titleImage.color = Color.white;
            titleImage.raycastTarget = false;

            const float targetVisibleWidth = 664f;
            const float targetVisibleBottomY = -300f;

            Rect spriteRect = titleImage.sprite.rect;
            float spriteAspect = spriteRect.height > 0f ? spriteRect.width / spriteRect.height : 4.7f;

            if (TryGetVisibleSpriteUVBounds(titleImage.sprite, out Rect uv))
            {
                float drawnW = targetVisibleWidth / uv.width;
                float drawnH = drawnW / spriteAspect;

                float posX = LogoLeftX - uv.xMin * drawnW;
                float posY = targetVisibleBottomY + (1f - uv.yMin) * drawnH;

                SetTopLeft(titleRect, new Vector2(posX, posY), new Vector2(drawnW, drawnH));
            }
            else
            {
                float drawnW = targetVisibleWidth;
                float drawnH = drawnW / spriteAspect;
                SetTopLeft(titleRect, new Vector2(LogoLeftX, targetVisibleBottomY + drawnH), new Vector2(drawnW, drawnH));
            }
        }
    }

    private static void ConfigureTitleSubtitle(RectTransform panel, GameObject titleObject, TMP_FontAsset fontAsset)
    {
        if (!panel) return;

        TextMeshProUGUI subtitle = EnsureChildTMP(panel, "Title_Subtitle", out RectTransform subRect);

        float subtitleY = -312f;
        if (titleObject && titleObject.transform is RectTransform titleRect)
        {
            if (titleObject.GetComponent<TMP_Text>())
                subtitleY = titleRect.anchoredPosition.y - titleRect.sizeDelta.y - 4f;
            else
                subtitleY = -312f;
        }

        SetTopLeft(subRect, new Vector2(LogoLeftX + 2f, subtitleY), new Vector2(680f, 24f));

        if (titleObject && titleObject.transform.parent == panel)
        {
            int titleIndex = titleObject.transform.GetSiblingIndex();
            subRect.SetSiblingIndex(Mathf.Min(titleIndex + 1, panel.childCount - 1));
        }

        if (fontAsset)
        {
            subtitle.font = fontAsset;
            subtitle.fontSharedMaterial = fontAsset.material;
        }

        subtitle.text = "TACTICAL OPERATIONS // PRE-ALPHA";
        subtitle.alignment = TextAlignmentOptions.MidlineLeft;
        subtitle.fontSize = 13f;
        subtitle.fontStyle = FontStyles.UpperCase;
        subtitle.characterSpacing = 12f;
        subtitle.color = SubtitleColor;
        subtitle.faceColor = Color.white;
        subtitle.enableAutoSizing = false;
        subtitle.overflowMode = TextOverflowModes.Overflow;
        subtitle.margin = Vector4.zero;
        subtitle.raycastTarget = false;
        subtitle.canvasRenderer.SetColor(Color.white);
        subtitle.canvasRenderer.SetAlpha(1f);

        EditorUtility.SetDirty(subtitle);
    }

    private static void ConfigureDeployBackdrop(
        GameObject deployObject,
        RectTransform panel,
        Transform canvasTransform,
        Sprite backdropFadeSprite,
        Sprite borderFadeRightSprite)
    {
        if (!deployObject || !panel) return;

        RectTransform deployRect = deployObject.GetComponent<RectTransform>();
        if (!deployRect) return;

        const float leftOffsetFromButton = LogoLeftX - MenuTextX; // Align left edge with FAULTLINE (-31f)
        const float topPadding = 2f;
        const float backdropWidth = 480f;

        float buttonTopY = deployRect.anchoredPosition.y; // -396f
        float backdropTopY = buttonTopY + topPadding;   // -394f
        float targetBottomY = -467f;

        // Read Divider's position (read-only) so the backdrop visually rests right on top of it.
        GameObject dividerObj = FindChild(panel, "Divider") ?? FindChild(canvasTransform, "Divider");
        if (dividerObj && dividerObj.transform is RectTransform dividerRect)
        {
            Vector3[] corners = new Vector3[4];
            dividerRect.GetWorldCorners(corners);
            float topWorldY = panel.InverseTransformPoint(corners[1]).y;
            float bottomWorldY = panel.InverseTransformPoint(corners[0]).y;
            float topFromPanelTop = topWorldY - panel.rect.yMax;
            float centerFromPanelTop = ((topWorldY + bottomWorldY) * 0.5f) - panel.rect.yMax;

            float candidateY = dividerRect.rect.height <= 8f ? topFromPanelTop : centerFromPanelTop;
            if (candidateY < buttonTopY - 45f && candidateY > buttonTopY - 95f)
                targetBottomY = candidateY;
        }

        float backdropHeight = Mathf.Max(64f, backdropTopY - targetBottomY);

        Image backdropImg = EnsureChildImage(deployRect, "Deploy_Backdrop", out RectTransform backdropRect);
        SetTopLeft(backdropRect, new Vector2(leftOffsetFromButton, topPadding), new Vector2(backdropWidth, backdropHeight));
        backdropRect.SetAsFirstSibling();

        backdropImg.sprite = backdropFadeSprite;
        backdropImg.type = Image.Type.Simple;
        backdropImg.color = DeployBackdropColor;
        backdropImg.raycastTarget = false;

        // 1px translucent cyan outline on left edge.
        Image leftBorder = EnsureChildImage(backdropRect, "Border_Left", out RectTransform leftBorderRect);
        leftBorderRect.anchorMin = new Vector2(0f, 0f);
        leftBorderRect.anchorMax = new Vector2(0f, 1f);
        leftBorderRect.pivot = new Vector2(0f, 0.5f);
        leftBorderRect.offsetMin = Vector2.zero;
        leftBorderRect.offsetMax = new Vector2(1f, 0f);
        leftBorderRect.localScale = Vector3.one;
        leftBorderRect.localRotation = Quaternion.identity;
        leftBorder.sprite = null;
        leftBorder.color = DeployBorderColor;
        leftBorder.raycastTarget = false;

        // 1px translucent cyan outline on top edge (fades out cleanly to the right with the backdrop).
        Image topBorder = EnsureChildImage(backdropRect, "Border_Top", out RectTransform topBorderRect);
        topBorderRect.anchorMin = new Vector2(0f, 1f);
        topBorderRect.anchorMax = new Vector2(1f, 1f);
        topBorderRect.pivot = new Vector2(0f, 1f);
        topBorderRect.offsetMin = new Vector2(1f, -1f);
        topBorderRect.offsetMax = Vector2.zero;
        topBorderRect.localScale = Vector3.one;
        topBorderRect.localRotation = Quaternion.identity;
        topBorder.sprite = borderFadeRightSprite;
        topBorder.type = Image.Type.Simple;
        topBorder.color = DeployBorderColor;
        topBorder.raycastTarget = false;

        EditorUtility.SetDirty(backdropImg);
        EditorUtility.SetDirty(leftBorder);
        EditorUtility.SetDirty(topBorder);
    }

    private static void ConfigureTopRightProfileBadge(
        RectTransform panel,
        TMP_FontAsset boldFont,
        TMP_FontAsset regularFont)
    {
        if (!panel) return;

        Image badgeBg = EnsureChildImage(panel, "Profile_Badge", out RectTransform badgeRect);
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.anchoredPosition = new Vector2(-60f, -60f);
        badgeRect.sizeDelta = new Vector2(320f, 58f);
        badgeRect.localScale = Vector3.one;
        badgeRect.localRotation = Quaternion.identity;

        badgeBg.sprite = null;
        badgeBg.color = ProfileBackdropColor;
        badgeBg.raycastTarget = false;

        // Right 2px cyan accent bar.
        Image rightAccent = EnsureChildImage(badgeRect, "Accent_Right", out RectTransform accentRect);
        accentRect.anchorMin = new Vector2(1f, 0f);
        accentRect.anchorMax = new Vector2(1f, 1f);
        accentRect.pivot = new Vector2(1f, 0.5f);
        accentRect.offsetMin = new Vector2(-2f, 0f);
        accentRect.offsetMax = Vector2.zero;
        accentRect.localScale = Vector3.one;
        accentRect.localRotation = Quaternion.identity;
        rightAccent.sprite = null;
        rightAccent.color = new Color32(0, 191, 255, 220);
        rightAccent.raycastTarget = false;

        // Subtle 1px tactical border around the block.
        Image topBorder = EnsureChildImage(badgeRect, "Border_Top", out RectTransform topRect);
        topRect.anchorMin = new Vector2(0f, 1f);
        topRect.anchorMax = new Vector2(1f, 1f);
        topRect.pivot = new Vector2(0.5f, 1f);
        topRect.offsetMin = new Vector2(0f, -1f);
        topRect.offsetMax = new Vector2(-2f, 0f);
        topRect.localScale = Vector3.one;
        topRect.localRotation = Quaternion.identity;
        topBorder.sprite = null;
        topBorder.color = new Color32(0, 191, 255, 70);
        topBorder.raycastTarget = false;

        Image bottomBorder = EnsureChildImage(badgeRect, "Border_Bottom", out RectTransform bottomRect);
        bottomRect.anchorMin = new Vector2(0f, 0f);
        bottomRect.anchorMax = new Vector2(1f, 0f);
        bottomRect.pivot = new Vector2(0.5f, 0f);
        bottomRect.offsetMin = Vector2.zero;
        bottomRect.offsetMax = new Vector2(-2f, 1f);
        bottomRect.localScale = Vector3.one;
        bottomRect.localRotation = Quaternion.identity;
        bottomBorder.sprite = null;
        bottomBorder.color = new Color32(0, 191, 255, 45);
        bottomBorder.raycastTarget = false;

        Image leftBorder = EnsureChildImage(badgeRect, "Border_Left", out RectTransform leftRect);
        leftRect.anchorMin = new Vector2(0f, 0f);
        leftRect.anchorMax = new Vector2(0f, 1f);
        leftRect.pivot = new Vector2(0f, 0.5f);
        leftRect.offsetMin = new Vector2(0f, 1f);
        leftRect.offsetMax = new Vector2(1f, -1f);
        leftRect.localScale = Vector3.one;
        leftRect.localRotation = Quaternion.identity;
        leftBorder.sprite = null;
        leftBorder.color = new Color32(0, 191, 255, 45);
        leftBorder.raycastTarget = false;

        // Nickname: "LINES"
        TextMeshProUGUI nickTmp = EnsureChildTMP(badgeRect, "Profile_Nickname", out RectTransform nickRect);
        nickRect.anchorMin = new Vector2(0f, 1f);
        nickRect.anchorMax = new Vector2(1f, 1f);
        nickRect.pivot = new Vector2(0.5f, 1f);
        nickRect.offsetMin = new Vector2(14f, -32f);
        nickRect.offsetMax = new Vector2(-16f, -9f);
        nickRect.localScale = Vector3.one;
        nickRect.localRotation = Quaternion.identity;

        if (boldFont)
        {
            nickTmp.font = boldFont;
            nickTmp.fontSharedMaterial = boldFont.material;
        }

        nickTmp.text = "LINES";
        nickTmp.alignment = TextAlignmentOptions.MidlineRight;
        nickTmp.fontSize = 18f;
        nickTmp.fontStyle = FontStyles.UpperCase;
        nickTmp.characterSpacing = 3f;
        nickTmp.color = Color.white;
        nickTmp.faceColor = Color.white;
        nickTmp.enableAutoSizing = false;
        nickTmp.overflowMode = TextOverflowModes.Overflow;
        nickTmp.margin = Vector4.zero;
        nickTmp.raycastTarget = false;
        nickTmp.canvasRenderer.SetColor(Color.white);
        nickTmp.canvasRenderer.SetAlpha(1f);

        // Status: "STATUS: ONLINE // EU-CENTRAL"
        TextMeshProUGUI statusTmp = EnsureChildTMP(badgeRect, "Profile_Status", out RectTransform statusRect);
        statusRect.anchorMin = new Vector2(0f, 0f);
        statusRect.anchorMax = new Vector2(1f, 0f);
        statusRect.pivot = new Vector2(0.5f, 0f);
        statusRect.offsetMin = new Vector2(14f, 8f);
        statusRect.offsetMax = new Vector2(-16f, 24f);
        statusRect.localScale = Vector3.one;
        statusRect.localRotation = Quaternion.identity;

        if (regularFont)
        {
            statusTmp.font = regularFont;
            statusTmp.fontSharedMaterial = regularFont.material;
        }

        statusTmp.text = "STATUS: ONLINE // EU-CENTRAL";
        statusTmp.alignment = TextAlignmentOptions.MidlineRight;
        statusTmp.fontSize = 11f;
        statusTmp.fontStyle = FontStyles.UpperCase;
        statusTmp.characterSpacing = 1.6f;
        statusTmp.color = ProfileStatusColor;
        statusTmp.faceColor = Color.white;
        statusTmp.enableAutoSizing = false;
        statusTmp.overflowMode = TextOverflowModes.Overflow;
        statusTmp.margin = Vector4.zero;
        statusTmp.raycastTarget = false;
        statusTmp.canvasRenderer.SetColor(Color.white);
        statusTmp.canvasRenderer.SetAlpha(1f);

        EditorUtility.SetDirty(badgeBg);
        EditorUtility.SetDirty(nickTmp);
        EditorUtility.SetDirty(statusTmp);
    }

    private static void ConfigureTechLine(
        GameObject techLine,
        Sprite glowSprite,
        Sprite glowCoreSprite,
        Sprite hotspotFlareSprite,
        Sprite fadeLeftSprite,
        Sprite fadeRightSprite)
    {
        if (!techLine) return;

        RectTransform techRect = techLine.GetComponent<RectTransform>();
        if (!techRect) return;

        // Top-left at (115, -467). All child segments use anchor (0,1) and pivot (0,0.5)
        // so screen y=-467 maps directly to local y=0 with mathematically exact joints.
        SetTopLeft(techRect, new Vector2(LineLeftX, -467f), new Vector2(650f, 36f));

        // 1) Wide soft cyan atmospheric glow beneath DEPLOY (extends subtly to left screen edge).
        Image glowBarImg = EnsureChildImage(techRect, "GlowBar", out RectTransform glowBarRect);
        SetLineRect(glowBarRect, new Vector2(-115f, 0f), new Vector2(590f, 56f), 0f);
        glowBarImg.sprite = glowSprite;
        glowBarImg.type = Image.Type.Simple;
        glowBarImg.color = new Color(CyanGlow.r, CyanGlow.g, CyanGlow.b, 0.44f);
        glowBarImg.raycastTarget = false;

        // 2) Tight luminous bloom hugging Seg_1 so the core reads emissive.
        Image glowCoreImg = EnsureChildImage(techRect, "GlowCore", out RectTransform glowCoreRect);
        SetLineRect(glowCoreRect, new Vector2(-45f, 0f), new Vector2(502f, 12f), 0f);
        glowCoreImg.sprite = glowCoreSprite;
        glowCoreImg.type = Image.Type.Simple;
        glowCoreImg.color = new Color(CyanGlow.r, CyanGlow.g, CyanGlow.b, 0.78f);
        glowCoreImg.raycastTarget = false;

        // 3) Subtle lens-flare hotspot right beneath the 'D' of DEPLOY (screen x ≈ 147px).
        Image hotspotImg = EnsureChildImage(techRect, "GlowHotspot", out RectTransform hotspotRect);
        hotspotRect.anchorMin = new Vector2(0f, 1f);
        hotspotRect.anchorMax = new Vector2(0f, 1f);
        hotspotRect.pivot = new Vector2(0.5f, 0.5f);
        hotspotRect.anchoredPosition = new Vector2(32f, 0f);
        hotspotRect.sizeDelta = new Vector2(320f, 26f);
        hotspotRect.localScale = Vector3.one;
        hotspotRect.localRotation = Quaternion.identity;
        hotspotImg.sprite = hotspotFlareSprite;
        hotspotImg.type = Image.Type.Simple;
        hotspotImg.color = new Color(CyanCore.r, CyanCore.g, CyanCore.b, 0.62f);
        hotspotImg.raycastTarget = false;

        // 4) Subtle glow on upper horizontal segment Seg_3.
        Image glowSeg3Img = EnsureChildImage(techRect, "GlowSeg3", out RectTransform glowSeg3Rect);
        SetLineRect(glowSeg3Rect, new Vector2(474f, 22f), new Vector2(155f, 10f), 0f);
        glowSeg3Img.sprite = fadeRightSprite;
        glowSeg3Img.type = Image.Type.Simple;
        glowSeg3Img.color = new Color(CyanGlow.r, CyanGlow.g, CyanGlow.b, 0.28f);
        glowSeg3Img.raycastTarget = false;

        // Keep glow layers behind crisp line segments.
        glowBarRect.SetSiblingIndex(0);
        glowCoreRect.SetSiblingIndex(1);
        hotspotRect.SetSiblingIndex(2);
        glowSeg3Rect.SetSiblingIndex(3);

        // 5) Crisp horizontal main segment: fades in from screen x=70px to full brightness by ~155px, ends at x=568px.
        Image seg1Img = EnsureChildImage(techRect, "Seg_1", out RectTransform seg1Rect);
        SetLineRect(seg1Rect, new Vector2(-45f, 0f), new Vector2(498f, 2f), 0f);
        seg1Img.sprite = fadeLeftSprite;
        seg1Img.type = Image.Type.Simple;
        seg1Img.color = CyanCore;
        seg1Img.raycastTarget = false;

        // 6) Crisp 45-degree diagonal stepping UP-RIGHT: rises 22px (from screen y=-467 to y=-445).
        Image seg2Img = EnsureChildImage(techRect, "Seg_2", out RectTransform seg2Rect);
        SetLineRect(seg2Rect, new Vector2(452.6f, -0.2f), new Vector2(32.0f, 2f), 45f);
        seg2Img.sprite = null;
        seg2Img.color = Cyan;
        seg2Img.raycastTarget = false;

        // 7) Crisp upper horizontal segment: screen x=589px fading cleanly out around x=744px.
        Image seg3Img = EnsureChildImage(techRect, "Seg_3", out RectTransform seg3Rect);
        SetLineRect(seg3Rect, new Vector2(474.4f, 22.0f), new Vector2(155f, 2f), 0f);
        seg3Img.sprite = fadeRightSprite;
        seg3Img.type = Image.Type.Simple;
        seg3Img.color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.90f);
        seg3Img.raycastTarget = false;

        seg1Rect.SetAsLastSibling();
        seg2Rect.SetAsLastSibling();
        seg3Rect.SetAsLastSibling();
    }

    private static void ConfigureSecondaryNavButton(GameObject go, Vector2 topLeftPosition, TMP_FontAsset fontAsset)
    {
        if (!go) return;

        RectTransform rect = go.GetComponent<RectTransform>();
        if (rect)
            SetTopLeft(rect, topLeftPosition, new Vector2(380f, 42f));

        Button button = go.GetComponent<Button>();
        if (button)
        {
            ColorBlock cb = button.colors;
            cb.normalColor = Color.white;
            cb.selectedColor = Color.white;
            cb.highlightedColor = Cyan;
            button.colors = cb;
        }

        TMP_Text label = FindLabel(go.transform);
        if (label)
        {
            if (fontAsset)
            {
                label.font = fontAsset;
                label.fontSharedMaterial = fontAsset.material;
            }

            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.fontSize = 27f;
            label.fontStyle = FontStyles.UpperCase;
            label.characterSpacing = 4.0f;
            label.color = Normal;
            label.faceColor = Color.white;
            label.enableAutoSizing = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.margin = Vector4.zero;
            label.raycastTarget = false;
            label.canvasRenderer.SetColor(Color.white);
            label.canvasRenderer.SetAlpha(1f);

            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0.5f);
            labelRect.anchorMax = new Vector2(1f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = new Vector2(0f, 40f);

            EditorUtility.SetDirty(label);
        }

        Image image = go.GetComponent<Image>();
        if (image)
        {
            image.color = Clear;
            image.raycastTarget = true;
        }

        Component hover = go.GetComponent("MenuButtonHover");
        if (hover)
        {
            SetFieldIfExists(hover, "normalColor", Normal);
            SetFieldIfExists(hover, "hoverColor", Cyan);
            EditorUtility.SetDirty(hover);
        }
    }

    private static void ConfigureButton(
        GameObject go,
        string labelText,
        bool overrideLocalization,
        Vector2 topLeftPosition,
        Vector2 size,
        float fontSize,
        float characterSpacing,
        Color normalColor,
        TMP_FontAsset fontAsset)
    {
        if (!go)
        {
            Debug.LogWarning("[FAULTLINE] Existing button not found: " + labelText);
            return;
        }

        RectTransform rect = go.GetComponent<RectTransform>();
        Button button = go.GetComponent<Button>();
        if (!rect || !button)
        {
            Debug.LogWarning("[FAULTLINE] Missing RectTransform/Button on " + go.name);
            return;
        }

        SetTopLeft(rect, topLeftPosition, size);

        // Reset Button ColorBlock so it never tints the TargetGraphic grey.
        ColorBlock cb = button.colors;
        cb.normalColor = Color.white;
        cb.selectedColor = Color.white;
        cb.highlightedColor = Cyan;
        button.colors = cb;

        TMP_Text label = FindLabel(go.transform);
        if (label)
        {
            MonoBehaviour locComp = null;
            foreach (MonoBehaviour component in label.GetComponents<MonoBehaviour>())
            {
                if (component && component.GetType().Name.ToLowerInvariant().Contains("localiz"))
                {
                    locComp = component;
                    break;
                }
            }

            if (overrideLocalization)
            {
                if (locComp) locComp.enabled = false;
                label.text = labelText;
            }
            else if (!locComp)
            {
                label.text = labelText;
            }

            if (fontAsset)
            {
                label.font = fontAsset;
                label.fontSharedMaterial = fontAsset.material;
            }

            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.UpperCase;
            label.characterSpacing = characterSpacing;
            label.color = normalColor;
            label.faceColor = Color.white;
            label.enableAutoSizing = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.margin = Vector4.zero;
            label.raycastTarget = false;
            label.canvasRenderer.SetColor(Color.white);
            label.canvasRenderer.SetAlpha(1f);

            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0.5f);
            labelRect.anchorMax = new Vector2(1f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = new Vector2(0f, size.y);

            EditorUtility.SetDirty(label);
        }

        Image image = go.GetComponent<Image>();
        if (image)
        {
            image.color = Clear;
            image.raycastTarget = true;
        }

        Component hover = go.GetComponent("MenuButtonHover");
        if (hover)
        {
            SetFieldIfExists(hover, "normalColor", normalColor);
            SetFieldIfExists(hover, "hoverColor", Cyan);
            EditorUtility.SetDirty(hover);
        }
    }

    private static void AlignFooter(Transform canvasTransform, TMP_FontAsset fontAsset)
    {
        GameObject accent = FindChild(canvasTransform, "Footer_AccentBar");
        if (accent && accent.transform is RectTransform accentRect)
        {
            SetBottomLeft(accentRect, new Vector2(54f, 65f), new Vector2(4f, 30f));
            Graphic accentGraphic = accent.GetComponent<Graphic>();
            if (accentGraphic)
            {
                accentGraphic.color = Cyan;
                accentGraphic.raycastTarget = false;
            }
        }

        GameObject brand = FindChild(canvasTransform, "Footer_BrandLabel");
        if (brand)
        {
            if (brand.transform is RectTransform brandRect)
                SetBottomLeft(brandRect, new Vector2(73f, 65f), new Vector2(380f, 28f));

            TMP_Text tmp = brand.GetComponent<TMP_Text>();
            if (tmp)
            {
                if (fontAsset)
                {
                    tmp.font = fontAsset;
                    tmp.fontSharedMaterial = fontAsset.material;
                }
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.fontSize = 15f;
                tmp.characterSpacing = 4.2f;
                tmp.color = FooterColor;
                tmp.faceColor = Color.white;
                tmp.enableAutoSizing = false;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.raycastTarget = false;
                tmp.canvasRenderer.SetColor(Color.white);
                tmp.canvasRenderer.SetAlpha(1f);
                EditorUtility.SetDirty(tmp);
            }
        }

        GameObject build = FindChild(canvasTransform, "LabelAlpha");
        if (build)
        {
            if (build.transform is RectTransform buildRect)
                SetBottomRight(buildRect, new Vector2(-56f, 65f), new Vector2(260f, 28f));

            TMP_Text tmp = build.GetComponent<TMP_Text>();
            if (tmp)
            {
                if (fontAsset)
                {
                    tmp.font = fontAsset;
                    tmp.fontSharedMaterial = fontAsset.material;
                }
                tmp.alignment = TextAlignmentOptions.MidlineRight;
                tmp.fontSize = 15f;
                tmp.characterSpacing = 4.2f;
                tmp.color = FooterColor;
                tmp.faceColor = Color.white;
                tmp.enableAutoSizing = false;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.raycastTarget = false;
                tmp.canvasRenderer.SetColor(Color.white);
                tmp.canvasRenderer.SetAlpha(1f);
                EditorUtility.SetDirty(tmp);
            }
        }
    }

    private enum GradientMode
    {
        GlowBar,
        GlowCore,
        HotspotFlare,
        FadeLeftOnly,
        FadeRightOnly,
        FadeBothEnds,
        LeftScrim,
        DeployBackdropFade
    }

    private static Sprite CreateOrUpdateGradientSprite(string fileName, int width, int height, GradientMode mode)
    {
        if (!Directory.Exists(GeneratedFolder))
            Directory.CreateDirectory(GeneratedFolder);

        string assetPath = Path.Combine(GeneratedFolder, fileName).Replace("\\", "/");
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            float v = (y + 0.5f) / height;
            float distY = Mathf.Abs(v - 0.5f) * 2f; // 0 in center, 1 at top/bottom edge
            float verticalAlpha = 1f;

            if (mode == GradientMode.GlowBar)
            {
                float c = Mathf.Cos(distY * Mathf.PI * 0.5f);
                verticalAlpha = c * c * c;
            }
            else if (mode == GradientMode.GlowCore)
            {
                float c = Mathf.Cos(distY * Mathf.PI * 0.5f);
                verticalAlpha = c * c * c * c;
            }
            else if (mode == GradientMode.HotspotFlare)
            {
                verticalAlpha = Mathf.Exp(-distY * distY * 14f);
            }

            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;
                float horizAlpha = 1f;

                switch (mode)
                {
                    case GradientMode.GlowBar:
                    {
                        float left = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.25f, u));
                        float right = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1f, u));
                        horizAlpha = left * right;
                        break;
                    }
                    case GradientMode.GlowCore:
                    {
                        float left = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.18f, u));
                        float right = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1f, u));
                        horizAlpha = left * right;
                        break;
                    }
                    case GradientMode.HotspotFlare:
                    {
                        float distX = Mathf.Abs(u - 0.5f) * 2f;
                        horizAlpha = Mathf.Exp(-distX * distX * 6.5f);
                        break;
                    }
                    case GradientMode.FadeLeftOnly:
                    {
                        horizAlpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.17f, u));
                        break;
                    }
                    case GradientMode.FadeRightOnly:
                    {
                        horizAlpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 1f, u));
                        break;
                    }
                    case GradientMode.FadeBothEnds:
                    {
                        float left = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.15f, u));
                        float right = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, u));
                        horizAlpha = left * right;
                        break;
                    }
                    case GradientMode.LeftScrim:
                    {
                        float t = Mathf.InverseLerp(0.06f, 0.48f, u);
                        horizAlpha = 1f - Mathf.SmoothStep(0f, 1f, t);
                        break;
                    }
                    case GradientMode.DeployBackdropFade:
                    {
                        float t = Mathf.InverseLerp(0.10f, 1.0f, u);
                        horizAlpha = 1f - Mathf.SmoothStep(0f, 1f, t);
                        break;
                    }
                }

                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(verticalAlpha * horizAlpha * 255f), 0, 255);
                pixels[y * width + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, false);

        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (ti)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static TMP_FontAsset FindFontAsset(string partialName)
    {
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        string target = partialName.ToLowerInvariant();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (fileName.Contains(target))
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }

        return null;
    }

    private static bool TryGetVisibleSpriteUVBounds(Sprite sprite, out Rect uvBounds)
    {
        uvBounds = new Rect(0f, 0f, 1f, 1f);
        if (!sprite || !sprite.texture) return false;

        Texture2D src = sprite.texture;
        Rect tr = sprite.textureRect;
        if (src.width <= 0 || src.height <= 0 || tr.width <= 0f || tr.height <= 0f) return false;

        float scale = Mathf.Min(1f, 512f / Mathf.Max(src.width, src.height));
        int rtW = Mathf.Max(16, Mathf.RoundToInt(src.width * scale));
        int rtH = Mathf.Max(16, Mathf.RoundToInt(src.height * scale));

        RenderTexture prev = RenderTexture.active;
        RenderTexture rt = RenderTexture.GetTemporary(rtW, rtH, 0, RenderTextureFormat.ARGB32);
        Texture2D readable = new Texture2D(rtW, rtH, TextureFormat.RGBA32, false);

        try
        {
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            readable.ReadPixels(new Rect(0, 0, rtW, rtH), 0, 0);
            readable.Apply(false, false);

            Color32[] pixels = readable.GetPixels32();

            int x0 = Mathf.Clamp(Mathf.FloorToInt(tr.xMin / src.width * rtW), 0, rtW - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(tr.xMax / src.width * rtW) - 1, x0, rtW - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(tr.yMin / src.height * rtH), 0, rtH - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(tr.yMax / src.height * rtH) - 1, y0, rtH - 1);

            int minX = x1 + 1, maxX = x0 - 1;
            int minY = y1 + 1, maxY = y0 - 1;

            for (int y = y0; y <= y1; y++)
            {
                int row = y * rtW;
                for (int x = x0; x <= x1; x++)
                {
                    Color32 c = pixels[row + x];
                    if (c.a > 150 && c.r > 140 && c.g > 160 && c.b > 160)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY) return false;

            float spanX = x1 - x0 + 1;
            float spanY = y1 - y0 + 1;
            float uMin = (minX - x0) / spanX;
            float uMax = (maxX - x0 + 1) / spanX;
            float vMin = (minY - y0) / spanY;
            float vMax = (maxY - y0 + 1) / spanY;

            if (uMax - uMin < 0.05f || vMax - vMin < 0.03f) return false;

            uvBounds = Rect.MinMaxRect(uMin, vMin, uMax, vMax);
            return true;
        }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            DestroyImmediate(readable);
        }
    }

    private static Image EnsureChildImage(Transform parent, string childName, out RectTransform rect)
    {
        Transform existing = parent.Find(childName);
        GameObject go;
        if (existing)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create " + childName);
            go.transform.SetParent(parent, false);
        }

        rect = go.GetComponent<RectTransform>();
        if (!rect) rect = Undo.AddComponent<RectTransform>(go);

        Image img = go.GetComponent<Image>();
        if (!img) img = Undo.AddComponent<Image>(go);

        go.SetActive(true);
        return img;
    }

    private static TextMeshProUGUI EnsureChildTMP(Transform parent, string childName, out RectTransform rect)
    {
        Transform existing = parent.Find(childName);
        GameObject go;
        if (existing)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            Undo.RegisterCreatedObjectUndo(go, "Create " + childName);
            go.transform.SetParent(parent, false);
        }

        rect = go.GetComponent<RectTransform>();
        if (!rect) rect = Undo.AddComponent<RectTransform>(go);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (!tmp) tmp = Undo.AddComponent<TextMeshProUGUI>(go);

        go.SetActive(true);
        return tmp;
    }

    private static TMP_Text FindLabel(Transform root)
    {
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            if (text.gameObject.name == "Label") return text;
        return root.GetComponentInChildren<TMP_Text>(true);
    }

    private static void SetTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static void SetBottomLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static void SetBottomRight(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static void SetLineRect(RectTransform rect, Vector2 position, Vector2 size, float angleZ)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.Euler(0f, 0f, angleZ);
    }

    private static GameObject FindDirectChild(Transform root, string objectName)
    {
        if (!root) return null;
        Transform child = root.Find(objectName);
        return child ? child.gameObject : null;
    }

    private static GameObject FindChild(Transform root, string objectName)
    {
        if (!root) return null;
        Transform direct = root.Find(objectName);
        if (direct) return direct.gameObject;

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == objectName) return child.gameObject;
        return null;
    }

    private static void SetFieldIfExists(Component component, string fieldName, Color value)
    {
        FieldInfo field = component.GetType().GetField(
            fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field != null && field.FieldType == typeof(Color))
            field.SetValue(component, value);
    }
}