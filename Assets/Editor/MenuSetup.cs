using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MenuSetup
{
    const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    const string GameScenePath = "Assets/Scenes/GravityLevel.unity";
    const string TemplateScenePath = "Assets/Scenes/SampleScene.unity";
    const string SkyPath = "Assets/Art/Background/bg_sky_320x180.png";
    const string MountainsPath = "Assets/Art/Background/bg_mountains_320x180.png";
    const string IdlePath = "Assets/Art/Player/player_idle.png";

    const float UiPixelScale = 0.52f;

    static readonly Color Cyan = new Color32(0x96, 0xFA, 0xF5, 0xFF);
    static readonly Color Ink = new Color32(0x14, 0x14, 0x1E, 0xFF);
    static readonly Color Light = new Color32(0xE6, 0xE8, 0xF0, 0xFF);

    struct UiSprites
    {
        public Sprite panel, button, buttonHover, buttonPressed, track, fill, handle;
    }

    [MenuItem("GravityBoots/Crear menús y tutorial")]
    public static void CreateAll()
    {
        if (!EnsureTmpEssentials())
        {
            Debug.LogWarning("GravityBoots: importando los recursos de TextMeshPro. Cuando termine, vuelve a ejecutar 'Crear menús y tutorial'.");
            return;
        }

        AudioSetup.CreateAudio();
        PixelAlienArt.CreateUiSprites();
        ImportBackground(SkyPath);
        ImportBackground(MountainsPath);

        var game = SceneManager.GetActiveScene();
        if (game.path != GameScenePath)
        {
            Debug.LogError("GravityBoots: abre " + GameScenePath + " antes de crear los menús.");
            return;
        }
        if (game.isDirty) EditorSceneManager.SaveScene(game);
        LevelLayoutStore.SaveFromOpenScene();

        BuildMainMenuScene();
        AddGameplayUI(game);
        ApplyTutorialHints(game);
        EditorSceneManager.SaveScene(game);
        SetBuildScenes();
        Debug.Log("GravityBoots: menú principal, menú de pausa y tutorial listos.");
    }

    static bool EnsureTmpEssentials()
    {
        var settings = Resources.Load<TMPro.TMP_Settings>("TMP Settings");
        if (settings != null && TMPro.TMP_Settings.defaultFontAsset != null) return true;
        TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
        return false;
    }

    public static void SetBuildScenes()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuPath, true),
            new EditorBuildSettingsScene(GameScenePath, true),
        };
    }

    static void BuildMainMenuScene()
    {
        var active = SceneManager.GetActiveScene();
        if (!File.Exists(MainMenuPath)) AssetDatabase.CopyAsset(TemplateScenePath, MainMenuPath);
        var scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go.name != "Main Camera" && go.name != "Global Light 2D") Object.DestroyImmediate(go);

            var sprites = LoadUiSprites();
            CreateEventSystem();
            var canvas = CreateCanvas("MainMenuCanvas", 0);

            Stretch(CreateImage("Sky", canvas, AssetDatabase.LoadAssetAtPath<Sprite>(SkyPath)));
            Stretch(CreateImage("Mountains", canvas, AssetDatabase.LoadAssetAtPath<Sprite>(MountainsPath)));

            var shadow = CreateText("TitleShadow", canvas, "GRAVITY BOOTS", 150, Ink, TMPro.TextAlignmentOptions.Center);
            Place(shadow.rectTransform, new Vector2(0.5f, 1f), new Vector2(8, -188), new Vector2(1600, 200));
            var title = CreateText("Title", canvas, "GRAVITY BOOTS", 150, Cyan, TMPro.TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -180), new Vector2(1600, 200));
            title.fontStyle = shadow.fontStyle = TMPro.FontStyles.Bold;

            var idle = LoadSprites(IdlePath);
            var alien = CreateImage("Alien", canvas, idle.Length > 0 ? idle[0] : null);
            alien.preserveAspect = true;
            Place(alien.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-560, -60), new Vector2(256, 384));
            var anim = alien.gameObject.AddComponent<UiSpriteAnimator>();
            var aso = new SerializedObject(anim);
            var framesProp = aso.FindProperty("frames");
            framesProp.arraySize = idle.Length;
            for (int i = 0; i < idle.Length; i++) framesProp.GetArrayElementAtIndex(i).objectReferenceValue = idle[i];
            aso.ApplyModifiedPropertiesWithoutUndo();

            var main = new GameObject("MainPanel", typeof(RectTransform)).GetComponent<RectTransform>();
            main.SetParent(canvas, false);
            Place(main, new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(560, 420));
            var layout = main.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 30;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            var play = CreateButton(main, "JUGAR", sprites, 60);
            var options = CreateButton(main, "OPCIONES", sprites, 60);
            var quit = CreateButton(main, "SALIR", sprites, 60);

            var footer = CreateText("Controls", canvas,
                "Flechas: moverse   ·   WASD: cambiar la gravedad (3 hasta tocar suelo)   ·   Esc: pausa",
                30, Light, TMPro.TextAlignmentOptions.Center);
            Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(1800, 50));

            var optionsPanel = BuildOptionsPanel(canvas, sprites);

            var menu = canvas.gameObject.AddComponent<MainMenu>();
            var so = new SerializedObject(menu);
            so.FindProperty("mainPanel").objectReferenceValue = main.gameObject;
            so.FindProperty("options").objectReferenceValue = optionsPanel;
            so.FindProperty("playButton").objectReferenceValue = play;
            so.FindProperty("optionsButton").objectReferenceValue = options;
            so.FindProperty("quitButton").objectReferenceValue = quit;
            so.ApplyModifiedPropertiesWithoutUndo();

            var cam = GameObject.Find("Main Camera");
            if (cam != null) cam.GetComponent<Camera>().backgroundColor = new Color32(0x1A, 0x13, 0x26, 0xFF);

            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static void AddGameplayUI(Scene scene)
    {
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == "PauseCanvas" || go.name == "TutorialCanvas" || go.name == "EventSystem") Object.DestroyImmediate(go);

        var sprites = LoadUiSprites();
        CreateEventSystem();

        var tutorial = CreateCanvas("TutorialCanvas", 20);
        tutorial.gameObject.AddComponent<CanvasGroup>();
        var panel = CreateImage("HintPanel", tutorial, sprites.panel);
        Sliced(panel);
        Place(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(1400, 220));
        var heading = CreateText("Title", panel.rectTransform, "", 34, Cyan, TMPro.TextAlignmentOptions.TopLeft);
        heading.fontStyle = TMPro.FontStyles.Bold;
        Fill(heading.rectTransform, new Vector2(40, 150), new Vector2(-40, -22));
        var body = CreateText("Text", panel.rectTransform, "", 30, Light, TMPro.TextAlignmentOptions.TopLeft);
        body.enableAutoSizing = true;
        body.fontSizeMin = 20;
        body.fontSizeMax = 30;
        Fill(body.rectTransform, new Vector2(40, 22), new Vector2(-40, -70));
        var hint = tutorial.gameObject.AddComponent<HintPanelUI>();
        var hso = new SerializedObject(hint);
        hso.FindProperty("panel").objectReferenceValue = panel.rectTransform;
        hso.FindProperty("title").objectReferenceValue = heading;
        hso.FindProperty("body").objectReferenceValue = body;
        hso.ApplyModifiedPropertiesWithoutUndo();

        var pause = CreateCanvas("PauseCanvas", 50);
        var root = new GameObject("Root", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(pause, false);
        Stretch(root);
        var dim = CreateImage("Dim", root, null);
        dim.color = new Color32(0x0B, 0x08, 0x12, 0xB4);
        Stretch(dim.rectTransform);

        var pausePanel = CreateImage("PausePanel", root, sprites.panel);
        Sliced(pausePanel);
        Place(pausePanel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 700));
        var pauseTitle = CreateText("Title", pausePanel.rectTransform, "PAUSA", 80, Cyan, TMPro.TextAlignmentOptions.Center);
        pauseTitle.fontStyle = TMPro.FontStyles.Bold;
        Place(pauseTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -80), new Vector2(600, 100));
        var buttons = new GameObject("Buttons", typeof(RectTransform)).GetComponent<RectTransform>();
        buttons.SetParent(pausePanel.rectTransform, false);
        Place(buttons, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(520, 460));
        var layout = buttons.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.spacing = 22;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        var resume = CreateButton(buttons, "CONTINUAR", sprites, 46);
        var options = CreateButton(buttons, "OPCIONES", sprites, 46);
        var restart = CreateButton(buttons, "REINICIAR", sprites, 46);
        var menu = CreateButton(buttons, "MENÚ PRINCIPAL", sprites, 46);

        var optionsPanel = BuildOptionsPanel(root, sprites);

        var pauseMenu = pause.gameObject.AddComponent<PauseMenu>();
        var pso = new SerializedObject(pauseMenu);
        pso.FindProperty("root").objectReferenceValue = root.gameObject;
        pso.FindProperty("pausePanel").objectReferenceValue = pausePanel.gameObject;
        pso.FindProperty("options").objectReferenceValue = optionsPanel;
        pso.FindProperty("resumeButton").objectReferenceValue = resume;
        pso.FindProperty("optionsButton").objectReferenceValue = options;
        pso.FindProperty("restartButton").objectReferenceValue = restart;
        pso.FindProperty("menuButton").objectReferenceValue = menu;
        pso.ApplyModifiedPropertiesWithoutUndo();
        root.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
    }

    public static void ApplyTutorialHints(Scene scene)
    {
        GameObject hintsRoot = null;
        foreach (var go in scene.GetRootGameObjects()) if (go.name == "Hints") hintsRoot = go;
        if (hintsRoot == null) hintsRoot = new GameObject("Hints");

        foreach (var def in TutorialContent.Hints)
        {
            var t = hintsRoot.transform.Find(def.name);
            var go = t != null ? t.gameObject : new GameObject(def.name);
            go.transform.SetParent(hintsRoot.transform, false);
            go.transform.position = new Vector3((def.xMin + def.xMax + 1) / 2f, (def.yMin + def.yMax + 1) / 2f, 0f);
            var box = go.GetComponent<BoxCollider2D>();
            if (box == null) box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.offset = Vector2.zero;
            box.size = new Vector2(def.xMax - def.xMin + 1, def.yMax - def.yMin + 1);
            var zone = go.GetComponent<HintZone>();
            if (zone == null) zone = go.AddComponent<HintZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("title").stringValue = def.title;
            so.FindProperty("text").stringValue = def.text;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    static OptionsPanel BuildOptionsPanel(RectTransform parent, UiSprites sprites)
    {
        var panel = CreateImage("OptionsPanel", parent, sprites.panel);
        Sliced(panel);
        Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1100, 700));
        var title = CreateText("Title", panel.rectTransform, "OPCIONES", 80, Cyan, TMPro.TextAlignmentOptions.Center);
        title.fontStyle = TMPro.FontStyles.Bold;
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -80), new Vector2(900, 100));

        var (master, masterValue) = CreateVolumeRow(panel.rectTransform, "SONIDO", 140, sprites);
        var (music, musicValue) = CreateVolumeRow(panel.rectTransform, "MÚSICA", 20, sprites);
        var (sfx, sfxValue) = CreateVolumeRow(panel.rectTransform, "SFX", -100, sprites);

        var back = CreateButton(panel.rectTransform, "VOLVER", sprites, 46);
        Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(420, 100));

        var options = panel.gameObject.AddComponent<OptionsPanel>();
        var so = new SerializedObject(options);
        so.FindProperty("masterSlider").objectReferenceValue = master;
        so.FindProperty("musicSlider").objectReferenceValue = music;
        so.FindProperty("sfxSlider").objectReferenceValue = sfx;
        so.FindProperty("masterValue").objectReferenceValue = masterValue;
        so.FindProperty("musicValue").objectReferenceValue = musicValue;
        so.FindProperty("sfxValue").objectReferenceValue = sfxValue;
        so.FindProperty("backButton").objectReferenceValue = back;
        so.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);
        return options;
    }

    static (UnityEngine.UI.Slider, TMPro.TextMeshProUGUI) CreateVolumeRow(RectTransform parent, string label, float y, UiSprites sprites)
    {
        var text = CreateText(label + "Label", parent, label, 44, Light, TMPro.TextAlignmentOptions.Left);
        Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-330, y), new Vector2(260, 80));

        var slider = CreateSlider(parent, label + "Slider", sprites);
        Place((RectTransform)slider.transform, new Vector2(0.5f, 0.5f), new Vector2(90, y), new Vector2(520, 56));

        var value = CreateText(label + "Value", parent, "80%", 40, Cyan, TMPro.TextAlignmentOptions.Right);
        Place(value.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(430, y), new Vector2(150, 80));
        return (slider, value);
    }

    static RectTransform CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        return (RectTransform)go.transform;
    }

    static void CreateEventSystem()
    {
        if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
    }

    static UnityEngine.UI.Image CreateImage(string name, RectTransform parent, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<UnityEngine.UI.Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    static void Sliced(UnityEngine.UI.Image image)
    {
        image.type = UnityEngine.UI.Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = UiPixelScale;
    }

    static TMPro.TextMeshProUGUI CreateText(string name, RectTransform parent, string text, float size, Color color,
                                            TMPro.TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TMPro.TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
        return tmp;
    }

    static UnityEngine.UI.Button CreateButton(RectTransform parent, string label, UiSprites sprites, float fontSize)
    {
        var image = CreateImage(label + "Button", parent, sprites.button);
        Sliced(image);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
        button.spriteState = new UnityEngine.UI.SpriteState
        {
            highlightedSprite = sprites.buttonHover,
            selectedSprite = sprites.buttonHover,
            pressedSprite = sprites.buttonPressed,
        };
        var text = CreateText("Label", image.rectTransform, label, fontSize, Ink, TMPro.TextAlignmentOptions.Center);
        text.fontStyle = TMPro.FontStyles.Bold;
        Stretch(text.rectTransform);
        return button;
    }

    static UnityEngine.UI.Slider CreateSlider(RectTransform parent, string name, UiSprites sprites)
    {
        var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(parent, false);

        var track = CreateImage("Background", root, sprites.track);
        Sliced(track);
        Stretch(track.rectTransform);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(root, false);
        Stretch(fillArea);
        var fill = CreateImage("Fill", fillArea, sprites.fill);
        Sliced(fill);
        Stretch(fill.rectTransform);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
        handleArea.SetParent(root, false);
        Stretch(handleArea);
        handleArea.offsetMin = new Vector2(16, 0);
        handleArea.offsetMax = new Vector2(-16, 0);
        var handle = CreateImage("Handle", handleArea, sprites.handle);
        handle.raycastTarget = true;
        handle.rectTransform.sizeDelta = new Vector2(48, 84);

        var slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;
        return slider;
    }

    static void Stretch(UnityEngine.UI.Image image) => Stretch(image.rectTransform);

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Fill(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
    {
        Stretch(rt);
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static UiSprites LoadUiSprites() => new UiSprites
    {
        panel = AssetDatabase.LoadAssetAtPath<Sprite>(PixelAlienArt.UiPanelPath),
        button = AssetDatabase.LoadAssetAtPath<Sprite>(PixelAlienArt.UiButtonPath),
        buttonHover = AssetDatabase.LoadAssetAtPath<Sprite>(PixelAlienArt.UiButtonHoverPath),
        buttonPressed = AssetDatabase.LoadAssetAtPath<Sprite>(PixelAlienArt.UiButtonPressedPath),
        track = AssetDatabase.LoadAssetAtPath<Sprite>(PixelAlienArt.UiSliderTrackPath),
        fill = AssetDatabase.LoadAssetAtPath<Sprite>(PixelAlienArt.UiSliderFillPath),
        handle = AssetDatabase.LoadAssetAtPath<Sprite>(PixelAlienArt.UiSliderHandlePath),
    };

    static Sprite[] LoadSprites(string path)
    {
        var list = new System.Collections.Generic.List<Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path)) if (a is Sprite s) list.Add(s);
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return list.ToArray();
    }

    static void ImportBackground(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
    }
}
