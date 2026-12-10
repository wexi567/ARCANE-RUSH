using UnityEngine;

namespace ArcaneRush
{
    public sealed class ArenaRuntimeBootstrap : MonoBehaviour
    {
        private const string TileName = "Imported stone path tile";
        private const string TileResource = "Environment/StoneFloorTile";

        private void Start()
        {
            int tileCount = 0;
            foreach (Transform item in FindObjectsOfType<Transform>())
            {
                if (item == null || item.name != TileName) continue;
                EnsureTileCollision(item.gameObject);
                tileCount++;
            }

            if (tileCount == 0)
                tileCount = BuildFallbackFloor();

            Debug.Log("ARCANE RUSH arena bootstrap: " + tileCount + " floor tiles verified.");
        }

        private static int BuildFallbackFloor()
        {
            GameObject prefab = Resources.Load<GameObject>(TileResource);
            if (prefab == null)
            {
                Debug.LogError("ARCANE RUSH: fallback floor prefab is missing from Resources/Environment/StoneFloorTile.");
                return 0;
            }

            int count = 0;
            for (int x = -3; x <= 3; x++)
            for (int z = -3; z <= 3; z++)
            {
                GameObject tile = Instantiate(prefab, new Vector3(x * 6f, 0f, z * 6f), Quaternion.identity);
                tile.name = TileName;
                tile.transform.localScale = Vector3.one * 12f;
                EnsureTileCollision(tile);
                count++;
            }

            Debug.LogWarning("ARCANE RUSH: arena floor was missing; restored it from the bundled ready-made tile asset.");
            return count;
        }

        private static void EnsureTileCollision(GameObject tile)
        {
            int meshCount = 0;
            foreach (MeshFilter filter in tile.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                BoxCollider collider = filter.GetComponent<BoxCollider>();
                if (collider == null) collider = filter.gameObject.AddComponent<BoxCollider>();
                Bounds bounds = filter.sharedMesh.bounds;
                collider.center = bounds.center;
                collider.size = new Vector3(
                    Mathf.Max(bounds.size.x, .1f),
                    Mathf.Max(bounds.size.y, .08f),
                    Mathf.Max(bounds.size.z, .1f));
                collider.isTrigger = false;
                meshCount++;
            }

            if (meshCount == 0 && tile.GetComponent<Collider>() == null)
            {
                BoxCollider fallback = tile.AddComponent<BoxCollider>();
                fallback.size = new Vector3(1f, .08f, 1f);
                fallback.isTrigger = false;
            }
        }
    }
}
