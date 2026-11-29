using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class PixelAlienArt
{
    public const string TilesDir = "Assets/Art/Tiles";
    public const string GroundSourcePath = TilesDir + "/tiles_ground.png";
    public const string RockAtlasPath = TilesDir + "/rock_autotile_atlas.png";
    public const string RockTilePath = TilesDir + "/RockAutoTile.asset";
    public const string GlassDir = "Assets/Art/Glass";
    public const string GlassPanelPath = GlassDir + "/glass_panel.png";
    public const string GlassShardPath = GlassDir + "/glass_shard.png";

    public const int PixelsPerUnit = 32;
    const int Sub = 16;
    const int Cell = 32;
    const int Pad = 2;
    const int Slot = Cell + Pad * 2;

    static readonly Color32 MetalOutline = Hex("14141E");
    static readonly Color32 MetalDark = Hex("2E3242");
    static readonly Color32 MetalShadow = Hex("484E60");
    static readonly Color32 Metal = Hex("646C80");
    static readonly Color32 MetalLight = Hex("8A92A6");
    static readonly Color32 MetalHighlight = Hex("B0B8C8");
    static readonly Color32 GlassDark = Hex("1E6E78");
    static readonly Color32 GlassCyan = Hex("3CC8D2");
    static readonly Color32 GlassShine = Hex("96FAF5");

    static readonly Vector2Int TopLeft = new(0, 0), Top = new(1, 0), TopRight = new(2, 0);
    static readonly Vector2Int SideLeft = new(0, 2), FillMain = new(1, 2), SideRight = new(2, 2);
    static readonly Vector2Int TopVar1 = new(2, 3), TopVar2 = new(3, 3);
    static readonly Vector2Int BottomLeft = new(0, 4), Bottom = new(1, 4), BottomRight = new(2, 4);
    static readonly Vector2Int InnerTL = new(0, 5), InnerTR = new(1, 5), InnerBL = new(2, 5), InnerBR = new(3, 5);
    static readonly Vector2Int FillCrack = new(0, 6), FillPebbles = new(1, 6), FillCrystal = new(2, 6), SideLeftVar = new(3, 6);

    static readonly int[] VariantKeys =
    {
        QuadAutoTile.MakeKey(0, 0, 0, 0),
        QuadAutoTile.MakeKey(1, 1, 0, 0),
        QuadAutoTile.MakeKey(0, 0, 1, 1),
        QuadAutoTile.MakeKey(2, 0, 2, 0),
        QuadAutoTile.MakeKey(0, 2, 0, 2),
    };
    const int VariantsPerKey = 6;

    public static QuadAutoTile CreateRockTile()
    {
        var source = LoadPixels(GroundSourcePath, out int srcW, out int srcH);
        if (source == null) return null;

        int total = QuadAutoTile.KeyCount + VariantKeys.Length * VariantsPerKey;
        int cols = 32;
        int rows = Mathf.CeilToInt(total / (float)cols);
        int atlasW = cols * Slot, atlasH = rows * Slot;
        var atlas = new Color32[atlasW * atlasH];
        var rng = new System.Random(1234);

        var cell = new Color32[Cell * Cell];
        for (int i = 0; i < total; i++)
        {
            bool isVariant = i >= QuadAutoTile.KeyCount;
            int key = isVariant ? VariantKeys[(i - QuadAutoTile.KeyCount) / VariantsPerKey] : i;
            ComposeCell(source, srcW, srcH, key, isVariant ? rng : null, cell);
            BlitExtruded(cell, atlas, atlasW, (i % cols) * Slot, (rows - 1 - i / cols) * Slot);
        }

        Directory.CreateDirectory(TilesDir);
        SavePng(RockAtlasPath, atlas, atlasW, atlasH);

        var rects = new List<Rect>();
        var names = new List<string>();
        for (int i = 0; i < total; i++)
        {
            rects.Add(new Rect((i % cols) * Slot + Pad, (rows - 1 - i / cols) * Slot + Pad, Cell, Cell));
            names.Add("rock_" + i);
        }
        var sprites = ImportSlices(RockAtlasPath, rects, names, new Vector2(0.5f, 0.5f), Vector4.zero);

        var tile = AssetDatabase.LoadAssetAtPath<QuadAutoTile>(RockTilePath);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<QuadAutoTile>();
            AssetDatabase.CreateAsset(tile, RockTilePath);
        }
        tile.composites = new Sprite[QuadAutoTile.KeyCount];
        Array.Copy(sprites, tile.composites, QuadAutoTile.KeyCount);
        tile.variants = new QuadAutoTile.VariantSet[VariantKeys.Length];
        for (int v = 0; v < VariantKeys.Length; v++)
        {
            var set = new Sprite[VariantsPerKey + 1];
            set[0] = sprites[VariantKeys[v]];
            Array.Copy(sprites, QuadAutoTile.KeyCount + v * VariantsPerKey, set, 1, VariantsPerKey);
            tile.variants[v] = new QuadAutoTile.VariantSet { key = VariantKeys[v], sprites = set };
        }
        tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.Grid;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        return tile;
    }

    static void ComposeCell(Color32[] src, int srcW, int srcH, int key, System.Random rng, Color32[] cell)
    {
        int s = key;
        int tl = s % 5; s /= 5;
        int tr = s % 5; s /= 5;
        int bl = s % 5; s /= 5;
        int br = s % 5;

        CopySub(src, srcW, srcH, PickSub(tl, true, true, rng), cell, 0, Sub);
        CopySub(src, srcW, srcH, PickSub(tr, true, false, rng), cell, Sub, Sub);
        CopySub(src, srcW, srcH, PickSub(bl, false, true, rng), cell, 0, 0);
        CopySub(src, srcW, srcH, PickSub(br, false, false, rng), cell, Sub, 0);
    }

    static Vector2Int PickSub(int state, bool top, bool left, System.Random rng)
    {
        switch (state)
        {
            case QuadAutoTile.Corner:
                return top ? (left ? TopLeft : TopRight) : (left ? BottomLeft : BottomRight);
            case QuadAutoTile.EdgeH:
                if (top) return Choose(rng, Top, (TopVar1, 0.25), (TopVar2, 0.25));
                return Bottom;
            case QuadAutoTile.EdgeV:
                if (left) return Choose(rng, SideLeft, (SideLeftVar, 0.3));
                return SideRight;
            case QuadAutoTile.InnerCorner:
                return top ? (left ? InnerTL : InnerTR) : (left ? InnerBL : InnerBR);
            default:
                return Choose(rng, FillMain, (FillCrack, 0.15), (FillPebbles, 0.15), (FillCrystal, 0.06));
        }
    }

    static Vector2Int Choose(System.Random rng, Vector2Int main, params (Vector2Int sub, double chance)[] options)
    {
        if (rng == null) return main;
        double roll = rng.NextDouble();
        foreach (var (sub, chance) in options)
        {
            if (roll < chance) return sub;
            roll -= chance;
        }
        return main;
    }

    static void CopySub(Color32[] src, int srcW, int srcH, Vector2Int sub, Color32[] cell, int dstX, int dstY)
    {
        int srcX0 = sub.x * Sub;
        int srcY0 = srcH - (sub.y + 1) * Sub;
        for (int y = 0; y < Sub; y++)
        for (int x = 0; x < Sub; x++)
            cell[(dstY + y) * Cell + dstX + x] = src[(srcY0 + y) * srcW + srcX0 + x];
    }

    static void BlitExtruded(Color32[] cell, Color32[] atlas, int atlasW, int slotX, int slotY)
    {
        for (int y = -Pad; y < Cell + Pad; y++)
        for (int x = -Pad; x < Cell + Pad; x++)
        {
            int cx = Mathf.Clamp(x, 0, Cell - 1), cy = Mathf.Clamp(y, 0, Cell - 1);
            atlas[(slotY + Pad + y) * atlasW + slotX + Pad + x] = cell[cy * Cell + cx];
        }
    }

    public static Sprite CreateGlassPanelSprite()
    {
        const int size = 16, border = 2, center = size - border * 2;
        var px = new Color32[size * size];
        for (int row = 0; row < size; row++)
        for (int x = 0; x < size; x++)
        {
            Color32 c;
            if (x == 0 || x == size - 1) c = MetalOutline;
            else if (x == 1 || x == size - 2) c = row == 0 || row == size - 1 ? MetalOutline : MetalShadow;
            else
            {
                int cx = x - border;
                switch (row)
                {
                    case 0: c = MetalOutline; break;
                    case 1: c = MetalHighlight; break;
                    case 2: c = Metal; break;
                    case 3: c = MetalShadow; break;
                    case 12: c = Metal; break;
                    case 13: c = MetalShadow; break;
                    case 14: c = MetalDark; break;
                    case 15: c = MetalOutline; break;
                    case 4: c = WithAlpha(GlassShine, 150); break;
                    case 11: c = WithAlpha(GlassDark, 190); break;
                    default:
                        int d = (cx + row) % center;
                        if (d == 0 || d == 1) c = WithAlpha(GlassShine, 220);
                        else if (d == 5) c = WithAlpha(GlassShine, 140);
                        else c = WithAlpha(GlassCyan, 130);
                        break;
                }
            }
            px[(size - 1 - row) * size + x] = c;
        }

        Directory.CreateDirectory(GlassDir);
        SavePng(GlassPanelPath, px, size, size);
        return ImportSingle(GlassPanelPath, new Vector4(border, 0, border, 0));
    }

    public static Sprite CreateGlassShardSprite()
    {
        const int size = 8;
        var px = new Color32[size * size];
        for (int row = 0; row < size; row++)
        for (int x = 0; x < size; x++)
        {
            Color32 c;
            bool cut = x + row < 3 || (size - 1 - x) + (size - 1 - row) < 2;
            bool edge = x == 0 || row == 0 || x == size - 1 || row == size - 1 || x + row == 3 || (size - 1 - x) + (size - 1 - row) == 2;
            if (cut) c = new Color32(0, 0, 0, 0);
            else if (edge) c = WithAlpha(GlassDark, 230);
            else if (x - row == 1 || x - row == 2) c = WithAlpha(GlassShine, 230);
            else c = WithAlpha(GlassCyan, 170);
            px[(size - 1 - row) * size + x] = c;
        }

        Directory.CreateDirectory(GlassDir);
        SavePng(GlassShardPath, px, size, size);
        return ImportSingle(GlassShardPath, Vector4.zero);
    }

    public const string UiDir = "Assets/Art/UI";
    public const string GravityChevronsPath = UiDir + "/gravity_chevrons.png";

    public static Texture2D CreateGravityChevronTexture()
    {
        const int size = 32;
        var px = new Color32[size * size];
        void Chevron(int left, int bottom)
        {
            for (int i = 0; i <= 13; i++)
            {
                int d = Mathf.RoundToInt(Mathf.Abs(i - 6.5f) - 0.5f);
                int x = left + i, y = bottom + d;
                px[y * size + x] = WithAlpha(GlassShine, 95);
                px[(y + 1) * size + x] = WithAlpha(GlassCyan, 70);
                px[(y + 2) * size + x] = WithAlpha(GlassDark, 40);
            }
        }
        Chevron(1, 4);
        Chevron(17, 20);

        Directory.CreateDirectory(UiDir);
        SavePng(GravityChevronsPath, px, size, size);
        return ImportUiTexture(GravityChevronsPath, TextureWrapMode.Repeat);
    }

    public const string UiPanelPath = UiDir + "/ui_panel.png";
    public const string UiButtonPath = UiDir + "/ui_button.png";
    public const string UiButtonHoverPath = UiDir + "/ui_button_hover.png";
    public const string UiButtonPressedPath = UiDir + "/ui_button_pressed.png";
    public const string UiSliderTrackPath = UiDir + "/ui_slider_track.png";
    public const string UiSliderFillPath = UiDir + "/ui_slider_fill.png";
    public const string UiSliderHandlePath = UiDir + "/ui_slider_handle.png";
    static readonly Color32 PanelFill = Hex("1A1326");

    public static void CreateUiSprites()
    {
        Directory.CreateDirectory(UiDir);
        SaveUi(UiPanelPath, 16, 16, 5, (x, y, w, h) =>
            Bevel(x, y, w, h, MetalLight, MetalDark, Metal, WithAlpha(PanelFill, 235)));
        SaveUi(UiButtonPath, 16, 16, 5, (x, y, w, h) =>
            Bevel(x, y, w, h, MetalHighlight, MetalShadow, Metal, Metal));
        SaveUi(UiButtonHoverPath, 16, 16, 5, (x, y, w, h) =>
            Bevel(x, y, w, h, GlassShine, GlassDark, GlassCyan, MetalLight));
        SaveUi(UiButtonPressedPath, 16, 16, 5, (x, y, w, h) =>
            Bevel(x, y, w, h, MetalShadow, MetalLight, MetalShadow, MetalShadow));
        SaveUi(UiSliderTrackPath, 16, 8, 3, (x, y, w, h) =>
            Bevel(x, y, w, h, MetalDark, MetalShadow, MetalDark, WithAlpha(PanelFill, 255)));
        SaveUi(UiSliderFillPath, 16, 8, 3, (x, y, w, h) =>
            Bevel(x, y, w, h, GlassShine, GlassDark, GlassCyan, GlassCyan));
        SaveUi(UiSliderHandlePath, 8, 14, 0, (x, y, w, h) =>
        {
            Color32 c = Bevel(x, y, w, h, MetalHighlight, MetalShadow, Metal, Metal);
            if (x >= 3 && x <= 4 && y >= 3 && y < h - 3) c = GlassShine;
            return c;
        });
    }

    static Color32 Bevel(int x, int y, int w, int h, Color32 light, Color32 dark, Color32 ring, Color32 fill)
    {
        bool corner = (x == 0 || x == w - 1) && (y == 0 || y == h - 1);
        if (corner) return new Color32(0, 0, 0, 0);
        if (x == 0 || y == 0 || x == w - 1 || y == h - 1) return MetalOutline;
        if (y == h - 2 || x == 1) return light;
        if (y == 1 || x == w - 2) return dark;
        if (y == h - 3 || y == 2 || x == 2 || x == w - 3) return ring;
        return fill;
    }

    static void SaveUi(string path, int w, int h, int border, Func<int, int, int, int, Color32> pixel)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            px[y * w + x] = pixel(x, y, w, h);
        SavePng(path, px, w, h);
        ImportSingle(path, new Vector4(border, border, border, border));
    }

    public const string GroundTilesDir = TilesDir + "/Ground";
    public const int GroundColumns = 4, GroundRows = 7;

    public static Tile[] CreateGroundTiles()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(GroundSourcePath);
        if (importer == null) return new Tile[0];
        importer.GetSourceTextureWidthAndHeight(out int texW, out int texH);

        var rects = new List<Rect>();
        var names = new List<string>();
        for (int r = 0; r < GroundRows; r++)
        for (int c = 0; c < GroundColumns; c++)
        {
            rects.Add(new Rect(c * Sub, texH - (r + 1) * Sub, Sub, Sub));
            names.Add($"ground_r{r}_c{c}");
        }
        var sprites = ImportSlices(GroundSourcePath, rects, names, new Vector2(0.5f, 0.5f), Vector4.zero, Sub);

        Directory.CreateDirectory(GroundTilesDir);
        var tiles = new Tile[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            string path = $"{GroundTilesDir}/{names[i]}.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprites[i];
            tile.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(tile);
            tiles[i] = tile;
        }
        AssetDatabase.SaveAssets();
        return tiles;
    }

    public const string HoloStripPath = TilesDir + "/holo_platform.png";
    public const string HoloTilePath = TilesDir + "/HoloPlatformTile.asset";
    const int HoloFrames = 4;

    public static AnimatedTile CreateHoloPlatformTile()
    {
        const int size = 32;
        int w = size * HoloFrames;
        var px = new Color32[w * size];
        for (int f = 0; f < HoloFrames; f++)
        {
            float flicker = f == 2 ? 0.8f : 1f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool edge = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                bool inner = x == 1 || y == 1 || x == size - 2 || y == size - 2;
                bool corner = (x < 4 || x > size - 5) && (y < 4 || y > size - 5) && (x < 2 || x > size - 3 || y < 2 || y > size - 3);
                bool scan = (y + f) % 4 == 0;

                Color32 c;
                if (corner) c = WithAlpha(GlassShine, 255);
                else if (edge) c = WithAlpha(GlassShine, 190);
                else if (inner) c = WithAlpha(GlassCyan, 120);
                else if (scan) c = WithAlpha(GlassShine, 75);
                else c = WithAlpha(GlassCyan, 40);
                c.a = (byte)(c.a * flicker);
                px[y * w + f * size + x] = c;
            }
        }

        Directory.CreateDirectory(TilesDir);
        SavePng(HoloStripPath, px, w, size);
        var rects = new List<Rect>();
        var names = new List<string>();
        for (int f = 0; f < HoloFrames; f++)
        {
            rects.Add(new Rect(f * size, 0, size, size));
            names.Add("holo_platform_" + f);
        }
        var sprites = ImportSlices(HoloStripPath, rects, names, new Vector2(0.5f, 0.5f), Vector4.zero);

        var tile = AssetDatabase.LoadAssetAtPath<AnimatedTile>(HoloTilePath);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<AnimatedTile>();
            AssetDatabase.CreateAsset(tile, HoloTilePath);
        }
        tile.m_AnimatedSprites = sprites;
        tile.m_MinSpeed = 6f;
        tile.m_MaxSpeed = 6f;
        tile.m_TileColliderType = UnityEngine.Tilemaps.Tile.ColliderType.Grid;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        return tile;
    }

    public const string SpikesSpritePath = TilesDir + "/spikes.png";
    public const string SpikeTilePath = TilesDir + "/SpikesTile.asset";

    public static SpikeTile CreateSpikeTile()
    {
        const int size = 32;
        var px = new Color32[size * size];
        void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < size && y < size) px[y * size + x] = c; }

        for (int x = 0; x < size; x++)
        {
            Set(x, 0, MetalOutline);
            Set(x, 1, MetalShadow);
            Set(x, 2, Metal);
            Set(x, 3, MetalLight);
            Set(x, 4, MetalOutline);
        }

        for (int s = 0; s < 4; s++)
        {
            int left = s * 8;
            for (int y = 5; y < 23; y++)
            {
                float half = 4f * (1f - (y - 5) / 18f);
                float cx = left + 3.5f;
                for (int x = left; x < left + 8; x++)
                {
                    float d = x - cx;
                    if (Mathf.Abs(d) > half) continue;
                    bool outline = Mathf.Abs(d) > half - 1f;
                    Color32 c = outline ? MetalOutline : d < 0f ? MetalHighlight : MetalLight;
                    if (y >= 19 && !outline) c = MetalHighlight;
                    Set(x, y, c);
                }
            }
        }

        Directory.CreateDirectory(TilesDir);
        SavePng(SpikesSpritePath, px, size, size);
        var sprite = ImportSingle(SpikesSpritePath, Vector4.zero);

        var tile = AssetDatabase.LoadAssetAtPath<SpikeTile>(SpikeTilePath);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<SpikeTile>();
            AssetDatabase.CreateAsset(tile, SpikeTilePath);
        }
        tile.sprite = sprite;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        return tile;
    }

    public static void CreateSmoothCrushStrip(string sourcePath, string destPath, int frameSize, int inBetweens)
    {
        var src = LoadPixels(sourcePath, out int srcW, out int srcH);
        if (src == null) return;
        int frames = srcW / frameSize;
        int outFrames = frames + (frames - 1) * inBetweens;
        int outW = outFrames * frameSize;
        var dst = new Color32[outW * frameSize];

        var heights = new int[frames];
        for (int f = 0; f < frames; f++)
        {
            int top = 0;
            for (int y = 0; y < frameSize; y++)
            for (int x = 0; x < frameSize; x++)
                if (src[y * srcW + f * frameSize + x].a > 0) top = y + 1;
            heights[f] = Mathf.Max(1, top);
        }

        int o = 0;
        for (int f = 0; f < frames; f++)
        {
            CopyFrameScaled(src, srcW, f * frameSize, frameSize, heights[f], heights[f], dst, outW, o++ * frameSize);
            if (f == frames - 1) break;
            for (int j = 1; j <= inBetweens; j++)
            {
                int target = Mathf.RoundToInt(Mathf.Lerp(heights[f], heights[f + 1], j / (float)(inBetweens + 1)));
                CopyFrameScaled(src, srcW, f * frameSize, frameSize, heights[f], target, dst, outW, o++ * frameSize);
            }
        }

        SavePng(destPath, dst, outW, frameSize);
    }

    static void CopyFrameScaled(Color32[] src, int srcW, int srcX, int size, int fromHeight, int toHeight,
                                Color32[] dst, int dstW, int dstX)
    {
        toHeight = Mathf.Clamp(toHeight, 1, size);
        for (int y = 0; y < toHeight; y++)
        {
            int sy = Mathf.Min(fromHeight - 1, Mathf.FloorToInt((y + 0.5f) * fromHeight / toHeight));
            for (int x = 0; x < size; x++)
                dst[y * dstW + dstX + x] = src[sy * srcW + srcX + x];
        }
    }

    public const string HoleRangeRingPath = "Assets/Art/Holes/hole_range_ring.png";

    public static Sprite CreateHoleRangeRingSprite()
    {
        const int size = 128;
        const float c = (size - 1) / 2f;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x - c, dy = y - c;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            if (dist < 61.5f || dist >= 63.5f) continue;
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 180f;
            bool dash = Mathf.Repeat(angle, 10f) < 6f;
            if (!dash) continue;
            px[y * size + x] = dist < 62.5f ? WithAlpha(GlassShine, 200) : WithAlpha(GlassDark, 170);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(HoleRangeRingPath));
        SavePng(HoleRangeRingPath, px, size, size);
        return ImportSingle(HoleRangeRingPath, Vector4.zero);
    }

    static Texture2D ImportUiTexture(string path, TextureWrapMode wrap)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = wrap;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Color32[] LoadPixels(string assetPath, out int width, out int height)
    {
        width = height = 0;
        if (!File.Exists(assetPath))
        {
            Debug.LogWarning("PixelAlienArt: no se encuentra " + assetPath);
            return null;
        }
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(assetPath));
        width = tex.width;
        height = tex.height;
        var pixels = tex.GetPixels32();
        UnityEngine.Object.DestroyImmediate(tex);
        return pixels;
    }

    static void SavePng(string path, Color32[] pixels, int width, int height)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    }

    static TextureImporter ConfigurePixelArt(string path, SpriteImportMode mode, int pixelsPerUnit = PixelsPerUnit)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = mode;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 4096;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        return importer;
    }

    static Sprite ImportSingle(string path, Vector4 border)
    {
        var importer = ConfigurePixelArt(path, SpriteImportMode.Single);
        importer.spriteBorder = border;
        importer.spritePivot = new Vector2(0.5f, 0.5f);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite[] ImportSlices(string path, List<Rect> rects, List<string> names, Vector2 pivot, Vector4 border,
                                 int pixelsPerUnit = PixelsPerUnit)
    {
        var importer = ConfigurePixelArt(path, SpriteImportMode.Multiple, pixelsPerUnit);
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        var existing = provider.GetSpriteRects();
        var spriteRects = new SpriteRect[rects.Count];
        for (int i = 0; i < rects.Count; i++)
        {
            var old = Array.Find(existing, r => r.name == names[i]);
            spriteRects[i] = new SpriteRect
            {
                name = names[i],
                spriteID = old != null ? old.spriteID : GUID.Generate(),
                rect = rects[i],
                alignment = SpriteAlignment.Custom,
                pivot = pivot,
                border = border,
            };
        }
        provider.SetSpriteRects(spriteRects);
        var nameIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameIds != null)
            nameIds.SetNameFileIdPairs(Array.ConvertAll(spriteRects, r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();

        var byName = new Dictionary<string, Sprite>();
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite sprite) byName[sprite.name] = sprite;
        var result = new Sprite[names.Count];
        for (int i = 0; i < names.Count; i++) byName.TryGetValue(names[i], out result[i]);
        return result;
    }

    static Color32 WithAlpha(Color32 c, byte a) => new Color32(c.r, c.g, c.b, a);

    static Color32 Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }
}
