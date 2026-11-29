using System;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "GravityBoots/Quad Auto Tile")]
public class QuadAutoTile : TileBase
{
    public const int Fill = 0, EdgeH = 1, EdgeV = 2, Corner = 3, InnerCorner = 4;
    public const int StatesPerQuadrant = 5;
    public const int KeyCount = 625;

    [Serializable]
    public struct VariantSet
    {
        public int key;
        public Sprite[] sprites;
    }

    [Tooltip("Sprite compuesto para cada clave (índice = clave).")]
    public Sprite[] composites = new Sprite[KeyCount];
    [Tooltip("Alternativas para las claves más comunes (relleno, suelo, techo, paredes).")]
    public VariantSet[] variants = new VariantSet[0];
    public Tile.ColliderType colliderType = Tile.ColliderType.Grid;

    public override void RefreshTile(Vector3Int position, ITilemap tilemap)
    {
        for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
        {
            var p = position + new Vector3Int(x, y, 0);
            if (tilemap.GetTile(p) == this) tilemap.RefreshTile(p);
        }
    }

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        bool Empty(int dx, int dy) => tilemap.GetTile(position + new Vector3Int(dx, dy, 0)) != this;

        bool up = Empty(0, 1), down = Empty(0, -1), left = Empty(-1, 0), right = Empty(1, 0);
        int key = MakeKey(
            QuadrantState(up, left, Empty(-1, 1)),
            QuadrantState(up, right, Empty(1, 1)),
            QuadrantState(down, left, Empty(-1, -1)),
            QuadrantState(down, right, Empty(1, -1)));

        tileData.sprite = Pick(key, position);
        tileData.color = Color.white;
        tileData.transform = Matrix4x4.identity;
        tileData.flags = TileFlags.LockTransform;
        tileData.colliderType = colliderType;
    }

    public static int QuadrantState(bool sideH, bool sideV, bool diagonal)
    {
        if (sideH && sideV) return Corner;
        if (sideH) return EdgeH;
        if (sideV) return EdgeV;
        return diagonal ? InnerCorner : Fill;
    }

    public static int MakeKey(int topLeft, int topRight, int bottomLeft, int bottomRight) =>
        topLeft + StatesPerQuadrant * (topRight + StatesPerQuadrant * (bottomLeft + StatesPerQuadrant * bottomRight));

    Sprite Pick(int key, Vector3Int position)
    {
        foreach (var set in variants)
        {
            if (set.key != key || set.sprites == null || set.sprites.Length == 0) continue;
            int hash = (position.x * 73856093) ^ (position.y * 19349663);
            return set.sprites[(hash & 0x7fffffff) % set.sprites.Length];
        }
        return key >= 0 && key < composites.Length ? composites[key] : null;
    }
}
