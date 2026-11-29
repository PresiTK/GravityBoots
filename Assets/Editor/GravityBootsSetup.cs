using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class GravityBootsSetup
{
    const string PlaceholderDir = "Assets/Placeholders";
    const string PrefabDir = "Assets/Prefabs";
    const string SpritePath = PlaceholderDir + "/Square.png";
    const string CirclePath = PlaceholderDir + "/Circle.png";
    const string HeartPath = PlaceholderDir + "/Heart.png";
    const string GlassPrefabPath = PrefabDir + "/GlassPanel.prefab";
    const string ScenePath = "Assets/Scenes/GravityLevel.unity";
    const string TemplateScenePath = "Assets/Scenes/SampleScene.unity";

    const string PlayerArtDir = "Assets/Art/Player";
    const string PlayerIdlePath = PlayerArtDir + "/player_idle.png";
    const string PlayerWalkPath = PlayerArtDir + "/player_walk.png";
    const string PlayerFallPath = PlayerArtDir + "/player_fall.png";
    const string PlayerRollPath = PlayerArtDir + "/player_roll.png";
    const string PlayerFaceplantPath = PlayerArtDir + "/player_faceplant_64x48.png";
    const string CrushPath = PlayerArtDir + "/Crush/player_gravity_crush.png";
    const string CrushSmoothPath = PlayerArtDir + "/Crush/player_gravity_crush_smooth.png";
    const int CrushInBetweens = 2;
    const string BlackHolePath = "Assets/Art/Holes/black_hole.png";
    const string WhiteHolePath = "Assets/Art/Holes/white_hole.png";
    const string TornDir = PlayerArtDir + "/TornApart";
    const string TornStripPath = TornDir + "/torn_apart_strip.png";
    const string TornTopPath = TornDir + "/torn_top.png";
    const string TornLegsPath = TornDir + "/torn_legs.png";
    const string TornBloodPath = TornDir + "/torn_blood.png";
    const string TornPiecesDir = TornDir + "/Pieces";
    const string TornPiecesStripPath = TornPiecesDir + "/pieces_strip.png";
    const int PlayerPixelsPerUnit = 32;

    const int LayerSuelo = 6, LayerGlass = 7, LayerPlayer = 8, LayerFragmentos = 9, LayerPinchos = 10;
    static readonly Vector3 MinigameCenter = new Vector3(500f, 500f, 0f);

    [MenuItem("GravityBoots/Build Placeholder Level")]
    public static void Build()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ScenePath)
            LevelLayoutStore.SaveFromOpenScene();

        SetupLayers();
        Sprite sprite = CreateSquareSprite();
        CreateSpriteAsset(CirclePath, 64, FilterMode.Bilinear, (x, y) => x * x + y * y <= 1f);
        CreateSpriteAsset(HeartPath, 64, FilterMode.Bilinear, InsideHeart);
        ImportSheet(PlayerIdlePath, 32, 48);
        ImportSheet(PlayerWalkPath, 32, 48);
        ImportSheet(PlayerFallPath, 32, 48);
        ImportSheet(PlayerRollPath, 32, 48);
        ImportSheet(PlayerFaceplantPath, 64, 48);
        ImportTornApartArt();
        ImportSheet(CrushPath, 48, 48);
        PixelAlienArt.CreateSmoothCrushStrip(CrushPath, CrushSmoothPath, 48, CrushInBetweens);
        ImportSheet(CrushSmoothPath, 48, 48);
        ImportSheet(BlackHolePath, 64, 64, centerPivot: true);
        ImportSheet(WhiteHolePath, 64, 64, centerPivot: true);
        PixelAlienArt.CreateHoleRangeRingSprite();
        TileBase rockTile = PixelAlienArt.CreateRockTile();
        PixelAlienArt.CreateGlassPanelSprite();
        PixelAlienArt.CreateGlassShardSprite();
        PixelAlienArt.CreateGravityChevronTexture();
        ImportGroundPalette();
        CreatePalette(HoloPalettePath, PixelAlienArt.CreateHoloPlatformTile());
        CreatePalette(SpikesPalettePath, PixelAlienArt.CreateSpikeTile());
        GameObject glassPrefab = CreateGlassPrefab();
        CreateScene(sprite, rockTile, glassPrefab);
        Debug.Log("GravityBoots: nivel placeholder generado en " + ScenePath);
    }

    static void SetupLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(LayerSuelo).stringValue = "Suelo";
        layers.GetArrayElementAtIndex(LayerGlass).stringValue = "Glass";
        layers.GetArrayElementAtIndex(LayerPlayer).stringValue = "Player";
        layers.GetArrayElementAtIndex(LayerFragmentos).stringValue = "Fragmentos";
        layers.GetArrayElementAtIndex(LayerPinchos).stringValue = "Pinchos";
        tagManager.ApplyModifiedProperties();

        Physics2D.IgnoreLayerCollision(LayerPlayer, LayerFragmentos, true);
    }

    static Sprite CreateSquareSprite()
    {
        return CreateSpriteAsset(SpritePath, 16, FilterMode.Point, (x, y) => true);
    }

    static Sprite CreateSpriteAsset(string path, int size, FilterMode filter, Func<float, float, bool> inside)
    {
        Directory.CreateDirectory(PlaceholderDir);
        if (!File.Exists(path))
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float x = (px + 0.5f) / size * 2f - 1f;
                float y = (py + 0.5f) / size * 2f - 1f;
                pixels[py * size + px] = inside(x, y) ? Color.white : Color.clear;
            }
            tex.SetPixels(pixels);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = size;
        importer.filterMode = filter;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static bool InsideHeart(float x, float y)
    {
        x *= 1.2f;
        y = y * 1.17f + 0.12f;
        float a = x * x + y * y - 1f;
        return a * a * a - x * x * y * y * y <= 0f;
    }

    static GameObject CreateGlassPrefab()
    {
        Directory.CreateDirectory(PrefabDir);
        var root = BuildGlass("GlassPanel", 4f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, GlassPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject BuildGlass(string name, float length)
    {
        var panel = AssetDatabase.LoadAssetAtPath<Sprite>(PixelAlienArt.GlassPanelPath);
        var shard = AssetDatabase.LoadAssetAtPath<Sprite>(PixelAlienArt.GlassShardPath);
        const float height = 0.5f, fragSize = 0.25f;

        var root = new GameObject(name);
        root.layer = LayerGlass;
        var sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = panel;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = new Vector2(length, height);
        sr.sortingOrder = 5;
        var box = root.AddComponent<BoxCollider2D>();
        box.size = new Vector2(length, height);
        root.AddComponent<BreakableGlass>();

        int cols = Mathf.RoundToInt(length / fragSize), rows = Mathf.RoundToInt(height / fragSize);
        var rng = new System.Random(name.GetHashCode());
        for (int y = 0; y < rows; y++)
        for (int x = 0; x < cols; x++)
        {
            var frag = new GameObject($"Fragment_{x}_{y}");
            frag.layer = LayerFragmentos;
            frag.transform.SetParent(root.transform, false);
            frag.transform.localPosition = new Vector3(-length / 2 + fragSize * (x + 0.5f), -height / 2 + fragSize * (y + 0.5f), 0f);
            frag.transform.localRotation = Quaternion.Euler(0f, 0f, 90f * rng.Next(4));
            var fsr = frag.AddComponent<SpriteRenderer>();
            fsr.sprite = shard;
            fsr.sortingOrder = 5;
            frag.AddComponent<BoxCollider2D>();
            var rb = frag.AddComponent<Rigidbody2D>();
            rb.mass = 0.05f;
            frag.SetActive(false);
        }
        return root;
    }

    static void CreateScene(Sprite sprite, TileBase tile, GameObject glassPrefab)
    {
        if (!File.Exists(ScenePath))
            AssetDatabase.CopyAsset(TemplateScenePath, ScenePath);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (var go in scene.GetRootGameObjects())
        {
            if (go.name != "Main Camera" && go.name != "Global Light 2D")
                UnityEngine.Object.DestroyImmediate(go);
        }

        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        tile = AssetDatabase.LoadAssetAtPath<QuadAutoTile>(PixelAlienArt.RockTilePath);
        glassPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GlassPrefabPath);

        BuildTilemap(tile);
        BuildHoloTilemap(AssetDatabase.LoadAssetAtPath<AnimatedTile>(PixelAlienArt.HoloTilePath));
        BuildSpikesTilemap();

        PlaceGlass(glassPrefab, "Glass_Pozo", new Vector3(78f, -74.75f, 0f), 0f);
        PlaceGlass(glassPrefab, "Glass_Tunel", new Vector3(190.5f, -88f, 0f), 90f);
        var giro = BuildGlass("Glass_Giro", 6f);
        giro.transform.SetPositionAndRotation(new Vector3(157.5f, -27f, 0f), Quaternion.Euler(0f, 0f, 90f));

        var player = BuildPlayer(sprite);
        var cam = Camera.main != null ? Camera.main.gameObject : GameObject.Find("Main Camera");
        cam.GetComponent<Camera>().orthographicSize = 8f;
        cam.GetComponent<Camera>().backgroundColor = new Color32(0x1A, 0x13, 0x26, 0xFF);
        cam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);

        var follow = cam.GetComponent<CameraFollow>();
        if (follow == null) follow = cam.AddComponent<CameraFollow>();
        var inertia = player.GetComponent<InertiaCalculator>();
        var so = new SerializedObject(follow);
        so.FindProperty("target").objectReferenceValue = player.transform;
        so.FindProperty("inertia").objectReferenceValue = inertia;

        var tornSo = new SerializedObject(player.GetComponent<TornApartSequence>());
        tornSo.FindProperty("cameraFollow").objectReferenceValue = follow;
        tornSo.ApplyModifiedPropertiesWithoutUndo();
        so.ApplyModifiedPropertiesWithoutUndo();

        var impact = new SerializedObject(player.GetComponent<PlayerImpact>());
        impact.FindProperty("groundLayers").intValue = 1 << LayerSuelo;
        impact.FindProperty("glassLayers").intValue = 1 << LayerGlass;
        impact.FindProperty("spikeLayers").intValue = 1 << LayerPinchos;
        impact.FindProperty("cameraFollow").objectReferenceValue = follow;
        var minigame = BuildMinigame(cam);
        impact.FindProperty("reviveMinigame").objectReferenceValue = minigame;
        impact.ApplyModifiedPropertiesWithoutUndo();

        var levelFlow = new GameObject("Level").AddComponent<LevelFlow>();
        var lso = new SerializedObject(levelFlow);
        lso.FindProperty("reviveMinigame").objectReferenceValue = minigame;
        lso.ApplyModifiedPropertiesWithoutUndo();

        BuildHints();
        BuildGoal(sprite, levelFlow);
        BuildGravityIndicator(player.GetComponent<GravityPlayer>());
        MenuSetup.AddGameplayUI(scene);

        EditorSceneManager.SaveScene(scene);
        MenuSetup.SetBuildScenes();
    }

    static void BuildTilemap(TileBase tile)
    {
        var grid = new GameObject("Grid");
        grid.AddComponent<Grid>();

        var tmGo = new GameObject("Suelo");
        tmGo.layer = LayerSuelo;
        tmGo.transform.SetParent(grid.transform, false);
        var tilemap = tmGo.AddComponent<Tilemap>();
        tmGo.AddComponent<TilemapRenderer>();

        if (!LevelLayoutStore.TryApply("Suelo", tilemap)) PaintDefaultLevel(tilemap, tile);

        var rb = tmGo.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var tmCollider = tmGo.AddComponent<TilemapCollider2D>();
        tmCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
        var composite = tmGo.AddComponent<CompositeCollider2D>();
        tmCollider.ProcessTilemapChanges();
        composite.GenerateGeometry();
    }

    static void PaintDefaultLevel(Tilemap tilemap, TileBase tile)
    {
        var level = new CellGrid(-2, -93, 218, 31);

        level.Clear(0, 0, 29, 11);
        level.Fill(12, 0, 13, 8);
        level.Fill(22, 3, 23, 11);
        level.Clear(30, 0, 33, 2);

        level.Clear(34, 0, 63, 29);
        level.Clear(64, 24, 79, 27);

        level.Clear(76, -75, 79, 23);

        level.Clear(60, -90, 99, -76);
        level.Clear(100, -90, 190, -87);

        level.Clear(191, -90, 215, -80);
        level.Clear(208, -79, 213, -25);
        level.Clear(157, -30, 207, -25);

        level.Clear(140, -34, 156, -22);

        var positions = level.SolidCells();
        var tiles = new TileBase[positions.Length];
        for (int i = 0; i < tiles.Length; i++) tiles[i] = tile;
        tilemap.SetTiles(positions, tiles);
    }

    static void BuildHoloTilemap(TileBase holoTile)
    {
        var grid = GameObject.Find("Grid");
        var go = new GameObject("Holo");
        go.layer = LayerSuelo;
        go.transform.SetParent(grid.transform, false);
        go.AddComponent<HoloSurface>();
        var tilemap = go.AddComponent<Tilemap>();
        var renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = 1;

        if (!LevelLayoutStore.TryApply("Holo", tilemap))
        {
            for (int x = 40; x <= 45; x++) tilemap.SetTile(new Vector3Int(x, 9, 0), holoTile);
            for (int x = 50; x <= 55; x++) tilemap.SetTile(new Vector3Int(x, 17, 0), holoTile);
        }

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var collider = go.AddComponent<TilemapCollider2D>();
        collider.compositeOperation = Collider2D.CompositeOperation.Merge;
        var composite = go.AddComponent<CompositeCollider2D>();
        collider.ProcessTilemapChanges();
        composite.GenerateGeometry();
    }

    const string GroundPalettePath = "Assets/Art/Tiles/Palettes/GroundPalette.prefab";

    [MenuItem("GravityBoots/Importar tiles del suelo (paleta)")]
    public static void ImportGroundPalette()
    {
        var rock = AssetDatabase.LoadAssetAtPath<TileBase>(PixelAlienArt.RockTilePath);
        if (rock == null) rock = PixelAlienArt.CreateRockTile();
        var loose = PixelAlienArt.CreateGroundTiles();

        if (AssetDatabase.LoadAssetAtPath<GameObject>(GroundPalettePath) != null)
            AssetDatabase.DeleteAsset(GroundPalettePath);
        string folder = Path.GetDirectoryName(GroundPalettePath).Replace('\\', '/');
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();

        var palette = UnityEditor.Tilemaps.GridPaletteUtility.CreateNewPalette(
            folder, Path.GetFileNameWithoutExtension(GroundPalettePath), GridLayout.CellLayout.Rectangle,
            GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
        if (palette == null) return;

        string path = AssetDatabase.GetAssetPath(palette);
        var contents = PrefabUtility.LoadPrefabContents(path);
        var tilemap = contents.GetComponentInChildren<Tilemap>();
        if (tilemap != null)
        {
            tilemap.SetTile(new Vector3Int(0, 0, 0), rock);
            for (int i = 0; i < loose.Length; i++)
            {
                int row = i / PixelAlienArt.GroundColumns, col = i % PixelAlienArt.GroundColumns;
                tilemap.SetTile(new Vector3Int(2 + col, -row, 0), loose[i]);
            }
        }
        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
        Debug.Log("GravityBoots: paleta del suelo creada en " + GroundPalettePath + " (" + loose.Length + " tiles sueltos + roca autoconectable).");
    }

    const string HoloPalettePath = "Assets/Art/Tiles/Palettes/HoloPalette.prefab";
    const string SpikesPalettePath = "Assets/Art/Tiles/Palettes/SpikesPalette.prefab";

    static void BuildSpikesTilemap()
    {
        var spikes = AssetDatabase.LoadAssetAtPath<TileBase>(PixelAlienArt.SpikeTilePath);
        var grid = GameObject.Find("Grid");
        var go = new GameObject("Pinchos");
        go.layer = LayerPinchos;
        go.transform.SetParent(grid.transform, false);
        var tilemap = go.AddComponent<Tilemap>();
        var renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = 2;

        if (!LevelLayoutStore.TryApply("Pinchos", tilemap))
        {
            for (int x = 12; x <= 13; x++) tilemap.SetTile(new Vector3Int(x, 9, 0), spikes);
            for (int x = 61; x <= 68; x++) tilemap.SetTile(new Vector3Int(x, -90, 0), spikes);
            for (int y = 8; y <= 14; y++) tilemap.SetTile(new Vector3Int(34, y, 0), spikes);
            for (int x = 61; x <= 68; x++) tilemap.SetTile(new Vector3Int(x, -76, 0), spikes);
        }

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var collider = go.AddComponent<TilemapCollider2D>();
        collider.isTrigger = true;
        collider.ProcessTilemapChanges();
    }

    static void CreatePalette(string palettePath, params TileBase[] tiles)
    {
        if (tiles == null || tiles.Length == 0 || AssetDatabase.LoadAssetAtPath<GameObject>(palettePath) != null) return;
        string folder = Path.GetDirectoryName(palettePath).Replace('\\', '/');
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();

        var palette = UnityEditor.Tilemaps.GridPaletteUtility.CreateNewPalette(
            folder, Path.GetFileNameWithoutExtension(palettePath), GridLayout.CellLayout.Rectangle,
            GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
        if (palette == null) return;

        string path = AssetDatabase.GetAssetPath(palette);
        var contents = PrefabUtility.LoadPrefabContents(path);
        var tilemap = contents.GetComponentInChildren<Tilemap>();
        if (tilemap != null)
            for (int i = 0; i < tiles.Length; i++) tilemap.SetTile(new Vector3Int(i * 2, 0, 0), tiles[i]);
        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    class CellGrid
    {
        readonly int minX, minY;
        readonly bool[,] solid;

        public CellGrid(int xMin, int yMin, int xMax, int yMax)
        {
            minX = xMin;
            minY = yMin;
            solid = new bool[xMax - xMin + 1, yMax - yMin + 1];
            Set(xMin, yMin, xMax, yMax, true);
        }

        public void Fill(int xMin, int yMin, int xMax, int yMax) => Set(xMin, yMin, xMax, yMax, true);
        public void Clear(int xMin, int yMin, int xMax, int yMax) => Set(xMin, yMin, xMax, yMax, false);

        void Set(int xMin, int yMin, int xMax, int yMax, bool value)
        {
            for (int x = xMin; x <= xMax; x++)
            for (int y = yMin; y <= yMax; y++)
                solid[x - minX, y - minY] = value;
        }

        public Vector3Int[] SolidCells()
        {
            var cells = new System.Collections.Generic.List<Vector3Int>();
            for (int x = 0; x < solid.GetLength(0); x++)
            for (int y = 0; y < solid.GetLength(1); y++)
                if (solid[x, y]) cells.Add(new Vector3Int(x + minX, y + minY, 0));
            return cells.ToArray();
        }
    }

    static void PlaceGlass(GameObject prefab, string name, Vector3 position, float rotation)
    {
        var glass = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        glass.name = name;
        glass.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, rotation));
    }

    static GameObject CreateCellTrigger(string name, Transform parent, int xMin, int yMin, int xMax, int yMax)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((xMin + xMax + 1) / 2f, (yMin + yMax + 1) / 2f, 0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(xMax - xMin + 1, yMax - yMin + 1);
        return go;
    }

    static void BuildHints()
    {
        var root = new GameObject("Hints").transform;
        foreach (var def in TutorialContent.Hints)
        {
            var go = CreateCellTrigger(def.name, root, def.xMin, def.yMin, def.xMax, def.yMax);
            var so = new SerializedObject(go.AddComponent<HintZone>());
            so.FindProperty("title").stringValue = def.title;
            so.FindProperty("text").stringValue = def.text;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void BuildGravityIndicator(GravityPlayer player)
    {
        var chevronTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PixelAlienArt.GravityChevronsPath);

        var root = new GameObject("GravityIndicator", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvas.pixelPerfect = false;
        var scaler = root.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var group = root.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var tint = CreateUiChild("Tint", root.transform);
        Stretch(tint);
        var tintImage = tint.gameObject.AddComponent<UnityEngine.UI.Image>();
        tintImage.color = new Color32(0x14, 0x10, 0x1E, 0x30);
        tintImage.raycastTarget = false;

        var rotating = CreateUiChild("Rotating", root.transform);
        rotating.anchorMin = rotating.anchorMax = rotating.pivot = new Vector2(0.5f, 0.5f);
        rotating.sizeDelta = new Vector2(2203f, 2203f);

        var chevrons = CreateUiChild("Chevrons", rotating);
        Stretch(chevrons);
        var chevronImage = chevrons.gameObject.AddComponent<UnityEngine.UI.RawImage>();
        chevronImage.texture = chevronTex;
        chevronImage.raycastTarget = false;

        var indicator = root.AddComponent<GravityIndicatorUI>();
        var so = new SerializedObject(indicator);
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("canvas").objectReferenceValue = canvas;
        so.FindProperty("rotating").objectReferenceValue = rotating;
        so.FindProperty("chevrons").objectReferenceValue = chevronImage;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static RectTransform CreateUiChild(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void BuildGoal(Sprite sprite, LevelFlow levelFlow)
    {
        var goal = CreateCellTrigger("Goal", null, 140, -34, 156, -22);
        var lg = goal.AddComponent<LevelGoal>();
        var so = new SerializedObject(lg);
        so.FindProperty("levelFlow").objectReferenceValue = levelFlow;
        so.ApplyModifiedPropertiesWithoutUndo();

        var flag = new GameObject("GoalFlag");
        flag.transform.SetParent(goal.transform, false);
        flag.transform.position = new Vector3(141f, -28f, 0f);
        flag.transform.localScale = new Vector3(1f, 6f, 1f);
        var sr = flag.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(0.2f, 0.9f, 0.35f);
        sr.sortingOrder = 5;
    }

    static GameObject BuildPlayer(Sprite sprite)
    {
        var player = new GameObject("Player");
        player.layer = LayerPlayer;
        player.transform.position = new Vector3(4f, 0.5f, 0f);

        var rb = player.AddComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.freezeRotation = true;

        var col = player.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.9f, 0.9f);
        var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(PlaceholderDir + "/PlayerNoFriction.physicsMaterial2D");
        if (mat == null)
        {
            mat = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(mat, PlaceholderDir + "/PlayerNoFriction.physicsMaterial2D");
        }
        col.sharedMaterial = mat;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(player.transform, false);
        var body = new GameObject("Sprite");
        body.transform.SetParent(visual.transform, false);
        body.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        var bsr = body.AddComponent<SpriteRenderer>();
        var idle = LoadSheet(PlayerIdlePath);
        bsr.sprite = idle.Length > 0 ? idle[0] : sprite;
        bsr.sortingOrder = 10;

        const int cols = 2, rows = 4;
        const float fragAreaW = 0.66f, fragAreaH = 1.4f;
        var rowColors = new[]
        {
            new Color(0.12f, 0.12f, 0.18f),
            new Color(0.18f, 0.2f, 0.32f),
            new Color(0.85f, 0.65f, 0.5f),
            new Color(0.5f, 0.3f, 0.18f),
        };
        for (int y = 0; y < rows; y++)
        for (int x = 0; x < cols; x++)
        {
            float fw = fragAreaW / cols, fh = fragAreaH / rows;
            var frag = new GameObject($"Fragment_{x}_{y}");
            frag.layer = LayerFragmentos;
            frag.transform.SetParent(visual.transform, false);
            frag.transform.localPosition = new Vector3(-fragAreaW / 2f + fw * (x + 0.5f), -0.45f + fh * (y + 0.5f), 0f);
            frag.transform.localScale = new Vector3(fw * 0.95f, fh * 0.95f, 1f);
            var fsr = frag.AddComponent<SpriteRenderer>();
            fsr.sprite = sprite;
            fsr.color = rowColors[y];
            fsr.sortingOrder = 10;
            frag.AddComponent<BoxCollider2D>();
            var frb = frag.AddComponent<Rigidbody2D>();
            frb.mass = 0.2f;
            frag.SetActive(false);
        }

        var shatter = player.AddComponent<Shatterable>();
        var sso = new SerializedObject(shatter);
        sso.FindProperty("fragmentImpulse").floatValue = 4f;
        sso.FindProperty("fragmentLifetime").floatValue = 0f;
        sso.ApplyModifiedPropertiesWithoutUndo();

        var gp = player.AddComponent<GravityPlayer>();
        var gso = new SerializedObject(gp);
        gso.FindProperty("visual").objectReferenceValue = visual.transform;
        gso.ApplyModifiedPropertiesWithoutUndo();

        player.AddComponent<InertiaCalculator>();
        player.AddComponent<PlayerImpact>();

        var anim = player.AddComponent<PlayerAnimator>();
        var aso = new SerializedObject(anim);
        aso.FindProperty("spriteRenderer").objectReferenceValue = bsr;
        SetSprites(aso.FindProperty("idle"), idle);
        SetSprites(aso.FindProperty("walk"), LoadSheet(PlayerWalkPath));
        SetSprites(aso.FindProperty("fall"), LoadSheet(PlayerFallPath));
        SetSprites(aso.FindProperty("roll"), LoadSheet(PlayerRollPath));
        SetSprites(aso.FindProperty("faceplant"), LoadSheet(PlayerFaceplantPath));
        aso.ApplyModifiedPropertiesWithoutUndo();

        var torn = player.AddComponent<TornApartSequence>();
        var tso = new SerializedObject(torn);
        SetSprites(tso.FindProperty("frames"), LoadSheet(TornStripPath));
        tso.FindProperty("topHalf").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(TornTopPath);
        tso.FindProperty("legs").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(TornLegsPath);
        tso.FindProperty("bloodPool").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(TornBloodPath);
        SetSprites(tso.FindProperty("pieces"), LoadTornPieces());
        tso.ApplyModifiedPropertiesWithoutUndo();
        player.AddComponent<GravityCurse>();

        var crush = player.AddComponent<GravityCrush>();
        var cso = new SerializedObject(crush);
        SetSprites(cso.FindProperty("crushFrames"), LoadSheet(CrushSmoothPath));
        cso.FindProperty("spriteBody").objectReferenceValue = body.transform;
        SetSprites(cso.FindProperty("blackHoleFrames"), LoadSheet(BlackHolePath));
        SetSprites(cso.FindProperty("whiteHoleFrames"), LoadSheet(WhiteHolePath));
        cso.FindProperty("radiusRing").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(PixelAlienArt.HoleRangeRingPath);
        cso.FindProperty("visual").objectReferenceValue = visual.transform;
        cso.FindProperty("blockingLayers").intValue = (1 << LayerSuelo) | (1 << LayerGlass);
        cso.ApplyModifiedPropertiesWithoutUndo();
        return player;
    }

    static void SetSprites(SerializedProperty array, Sprite[] sprites)
    {
        array.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    static void ImportSheet(string path, int frameWidth, int frameHeight, bool centerPivot = false)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null)
        {
            Debug.LogWarning("GravityBoots: no se encuentra " + path);
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PlayerPixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 8192;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        int count = width / frameWidth;
        string baseName = Path.GetFileNameWithoutExtension(path);
        var existing = provider.GetSpriteRects();
        var rects = new SpriteRect[count];
        for (int i = 0; i < count; i++)
        {
            string name = $"{baseName}_{i}";
            var old = Array.Find(existing, r => r.name == name);
            rects[i] = new SpriteRect
            {
                name = name,
                spriteID = old != null ? old.spriteID : GUID.Generate(),
                rect = new Rect(i * frameWidth, height - frameHeight, frameWidth, frameHeight),
                alignment = centerPivot ? SpriteAlignment.Center : SpriteAlignment.BottomCenter,
                pivot = centerPivot ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f),
            };
        }
        provider.SetSpriteRects(rects);

        var nameIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameIds != null)
            nameIds.SetNameFileIdPairs(Array.ConvertAll(rects, r => new SpriteNameFileIdPair(r.name, r.spriteID)));

        provider.Apply();
        importer.SaveAndReimport();
    }

    static Sprite ImportSingleSprite(string path, Vector2 pivot)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null)
        {
            Debug.LogWarning("GravityBoots: no se encuentra " + path);
            return null;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PlayerPixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void ImportTornApartArt()
    {
        ImportSheet(TornStripPath, 32, 80);
        ImportSheet(TornPiecesStripPath, 8, 8, centerPivot: true);
        ImportSingleSprite(TornTopPath, new Vector2(0.5f, 0f));
        ImportSingleSprite(TornLegsPath, new Vector2(0.5f, 0f));
        ImportSingleSprite(TornBloodPath, new Vector2(0.5f, 0f));
        foreach (var path in LoosePiecePaths())
            ImportSingleSprite(path, new Vector2(0.5f, 0.5f));
    }

    static System.Collections.Generic.IEnumerable<string> LoosePiecePaths()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TornPiecesDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileName(path).StartsWith("piece_")) yield return path;
        }
    }

    static Sprite[] LoadTornPieces()
    {
        var pieces = new System.Collections.Generic.List<Sprite>(LoadSheet(TornPiecesStripPath));
        foreach (var path in LoosePiecePaths())
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) pieces.Add(sprite);
        }
        return pieces.ToArray();
    }

    [MenuItem("GravityBoots/Quitar gravedad maldita")]
    static void ClearGravityCurse()
    {
        TornApartSequence.SetCursed(false);
        Debug.Log("GravityBoots: gravedad maldita quitada.");
    }

    [MenuItem("GravityBoots/Activar gravedad maldita (prueba)")]
    static void SetGravityCurse()
    {
        TornApartSequence.SetCursed(true);
        Debug.Log("GravityBoots: gravedad maldita activada para la próxima partida.");
    }

    static Sprite[] LoadSheet(string path)
    {
        var sprites = new System.Collections.Generic.List<Sprite>();
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite s) sprites.Add(s);
        sprites.Sort((a, b) => FrameIndex(a.name).CompareTo(FrameIndex(b.name)));
        return sprites.ToArray();
    }

    static int FrameIndex(string spriteName)
    {
        int underscore = spriteName.LastIndexOf('_');
        return underscore >= 0 && int.TryParse(spriteName.Substring(underscore + 1), out int i) ? i : 0;
    }

    static ReviveMinigame BuildMinigame(GameObject gameplayCam)
    {
        var heartSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HeartPath);
        var circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);

        var root = new GameObject("ReviveMinigame");
        root.transform.position = MinigameCenter;

        var camGo = UnityEngine.Object.Instantiate(gameplayCam, root.transform);
        camGo.name = "MinigameCamera";
        camGo.tag = "Untagged";
        UnityEngine.Object.DestroyImmediate(camGo.GetComponent<CameraFollow>());
        UnityEngine.Object.DestroyImmediate(camGo.GetComponent<AudioListener>());
        camGo.transform.position = MinigameCenter + new Vector3(0f, 0f, -10f);
        var cam = camGo.GetComponent<Camera>();
        cam.orthographicSize = 6f;
        cam.backgroundColor = new Color(0.25f, 0.03f, 0.06f);
        cam.enabled = false;

        var heart = new GameObject("Heart");
        heart.transform.SetParent(root.transform, false);
        heart.transform.localScale = new Vector3(1.8f, 1.8f, 1f);
        heart.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        var hsr = heart.AddComponent<SpriteRenderer>();
        hsr.sprite = heartSprite;
        hsr.color = new Color(0.35f, 0.3f, 0.32f);
        hsr.sortingOrder = 10;

        var fill = new GameObject("Fill");
        fill.transform.SetParent(heart.transform, false);
        fill.transform.localScale = Vector3.zero;
        var fsr = fill.AddComponent<SpriteRenderer>();
        fsr.sprite = heartSprite;
        fsr.color = new Color(1f, 0.15f, 0.25f);
        fsr.sortingOrder = 11;

        var minigame = root.AddComponent<ReviveMinigame>();
        var so = new SerializedObject(minigame);
        so.FindProperty("minigameCamera").objectReferenceValue = cam;
        so.FindProperty("gameplayCamera").objectReferenceValue = gameplayCam.GetComponent<Camera>();
        so.FindProperty("heart").objectReferenceValue = heart.transform;
        so.FindProperty("heartFill").objectReferenceValue = fill.transform;
        so.FindProperty("cellSprite").objectReferenceValue = circleSprite;
        so.FindProperty("bulletSprite").objectReferenceValue = circleSprite;
        so.ApplyModifiedPropertiesWithoutUndo();
        return minigame;
    }
}
