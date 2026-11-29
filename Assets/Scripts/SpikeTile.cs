using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "GravityBoots/Spike Tile")]
public class SpikeTile : TileBase
{
    public Sprite sprite;
    [Tooltip("Capa de los tilemaps que cuentan como superficie para apoyar los pinchos.")]
    public string surfaceLayer = "Suelo";

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        tileData.sprite = sprite;
        tileData.color = Color.white;
        tileData.flags = TileFlags.LockTransform;
        tileData.colliderType = Tile.ColliderType.Sprite;
        tileData.transform = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, AngleFor(position, tilemap)), Vector3.one);
    }

    float AngleFor(Vector3Int position, ITilemap tilemap)
    {
        var own = tilemap.GetComponent<Tilemap>();
        if (own == null || own.transform.parent == null) return 0f;
        if (IsSurface(own, position + Vector3Int.down)) return 0f;
        if (IsSurface(own, position + Vector3Int.up)) return 180f;
        if (IsSurface(own, position + Vector3Int.left)) return -90f;
        if (IsSurface(own, position + Vector3Int.right)) return 90f;
        return 0f;
    }

    bool IsSurface(Tilemap own, Vector3Int cell)
    {
        int layer = LayerMask.NameToLayer(surfaceLayer);
        foreach (Transform sibling in own.transform.parent)
        {
            if (sibling == own.transform || sibling.gameObject.layer != layer) continue;
            var map = sibling.GetComponent<Tilemap>();
            if (map != null && map.HasTile(cell)) return true;
        }
        return false;
    }
}
