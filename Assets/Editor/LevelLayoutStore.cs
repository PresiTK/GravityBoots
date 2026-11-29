using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class LevelLayoutStore
{
    public const string LayoutPath = "Assets/Levels/GravityLevel_tilemaps.json";
    public static readonly string[] TilemapNames = { "Suelo", "Holo", "Pinchos" };

    [Serializable]
    class TilemapLayout
    {
        public string name;
        public List<string> tileGuids = new List<string>();
        public List<int> cells = new List<int>();
    }

    [Serializable]
    class LevelLayout
    {
        public List<TilemapLayout> tilemaps = new List<TilemapLayout>();
    }

    public static bool HasSavedLayout => File.Exists(LayoutPath);

    [MenuItem("GravityBoots/Guardar diseño de los tilemaps")]
    public static void SaveFromOpenSceneMenu()
    {
        if (!SaveFromOpenScene()) Debug.LogWarning("GravityBoots: no hay Grid con tilemaps del nivel en la escena abierta.");
    }

    public static bool SaveFromOpenScene()
    {
        var grid = GameObject.Find("Grid");
        if (grid == null) return false;

        var layout = new LevelLayout();
        foreach (var name in TilemapNames)
        {
            var child = grid.transform.Find(name);
            var tilemap = child != null ? child.GetComponent<Tilemap>() : null;
            if (tilemap == null) continue;

            var entry = new TilemapLayout { name = name };
            var index = new Dictionary<TileBase, int>();
            tilemap.CompressBounds();
            foreach (var pos in tilemap.cellBounds.allPositionsWithin)
            {
                var tile = tilemap.GetTile(pos);
                if (tile == null) continue;
                if (!index.TryGetValue(tile, out int i))
                {
                    string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(tile));
                    if (string.IsNullOrEmpty(guid)) continue;
                    i = entry.tileGuids.Count;
                    entry.tileGuids.Add(guid);
                    index[tile] = i;
                }
                entry.cells.Add(pos.x);
                entry.cells.Add(pos.y);
                entry.cells.Add(i);
            }
            layout.tilemaps.Add(entry);
        }
        if (layout.tilemaps.Count == 0) return false;

        Directory.CreateDirectory(Path.GetDirectoryName(LayoutPath));
        File.WriteAllText(LayoutPath, JsonUtility.ToJson(layout));
        AssetDatabase.ImportAsset(LayoutPath);

        int total = 0;
        foreach (var t in layout.tilemaps) total += t.cells.Count / 3;
        Debug.Log($"GravityBoots: diseño de tilemaps guardado en {LayoutPath} ({total} celdas).");
        return true;
    }

    public static bool TryApply(string name, Tilemap tilemap)
    {
        if (!HasSavedLayout) return false;
        var layout = JsonUtility.FromJson<LevelLayout>(File.ReadAllText(LayoutPath));
        var entry = layout?.tilemaps.Find(t => t.name == name);
        if (entry == null) return false;

        var tiles = new TileBase[entry.tileGuids.Count];
        for (int i = 0; i < tiles.Length; i++)
            tiles[i] = AssetDatabase.LoadAssetAtPath<TileBase>(AssetDatabase.GUIDToAssetPath(entry.tileGuids[i]));

        int count = entry.cells.Count / 3;
        var positions = new Vector3Int[count];
        var cellTiles = new TileBase[count];
        for (int c = 0; c < count; c++)
        {
            positions[c] = new Vector3Int(entry.cells[c * 3], entry.cells[c * 3 + 1], 0);
            cellTiles[c] = tiles[entry.cells[c * 3 + 2]];
        }
        tilemap.SetTiles(positions, cellTiles);
        return true;
    }
}
