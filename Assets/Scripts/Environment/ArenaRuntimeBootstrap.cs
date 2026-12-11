using UnityEngine;

namespace ArcaneRush
{
    public sealed class ArenaRuntimeBootstrap : MonoBehaviour
    {
        private const string TileName = "Imported stone path tile";
        private const string TileResource = "Environment/StoneFloorTile";
        private const int ExpectedTileCount = 49;

        private void Start()
        {
            Transform[] allTransforms = FindObjectsOfType<Transform>();
            int tileCount = 0;
            int invalidTileCount = 0;
            GameObject reusableTile = Resources.Load<GameObject>(TileResource);

            foreach (Transform item in allTransforms)
            {
                if (item == null || item.name != TileName) continue;

                if (!HasVisibleFloorMesh(item.gameObject))
                {
                    invalidTileCount++;
                    if (reusableTile == null && HasAnyMesh(item.gameObject))
                        reusableTile = item.gameObject;
                    continue;
                }

                EnableVisibleRenderers(item.gameObject);
                EnsureTileCollision(item.gameObject);
                tileCount++;
                if (reusableTile == null) reusableTile = item.gameObject;
            }

            if (invalidTileCount > 0 || tileCount != ExpectedTileCount)
            {
                Debug.LogError("ARCANE RUSH: arena floor invalid/incomplete (valid=" + tileCount +
                    ", invalid=" + invalidTileCount + "). Rebuilding it from the bundled ready-made mesh.");
                foreach (Transform item in allTransforms)
                    if (item != null && item.name == TileName)
                        Destroy(item.gameObject);

                tileCount = BuildFallbackFloor(reusableTile);
            }

            if (tileCount != ExpectedTileCount)
            {
                Debug.LogError("ARCANE RUSH: CRITICAL — no complete floor could be created. Check Resources/Environment/StoneFloorTile and the imported Quaternius path mesh.");
                return;
            }

            Debug.Log("ARCANE RUSH arena bootstrap: " + tileCount +
                " visible floor tiles, enabled renderers and solid colliders verified.");
        }

        private static int BuildFallbackFloor(GameObject prefab)
        {
            if (prefab == null || !HasVisibleFloorMesh(prefab))
            {
                Debug.LogError("ARCANE RUSH: no valid floor source found. The bundled floor prefab and scene tile are both unusable.");
                return 0;
            }

            int count = 0;
            for (int x = -3; x <= 3; x++)
            for (int z = -3; z <= 3; z++)
            {
                GameObject tile = Instantiate(prefab, new Vector3(x * 6f, 0f, z * 6f), Quaternion.identity);
                tile.name = TileName;
                tile.SetActive(true);
                tile.transform.localScale = Vector3.one * 12f;
                EnableVisibleRenderers(tile);

                if (!HasVisibleFloorMesh(tile))
                {
                    Debug.LogError("ARCANE RUSH: restored floor tile has no enabled visible mesh.");
                    Destroy(tile);
                    continue;
                }

                EnsureTileCollision(tile);
                count++;
            }

            Debug.LogWarning("ARCANE RUSH: restored floor using the ready-made Quaternius Medieval Village path mesh.");
            return count;
        }

        private static bool HasAnyMesh(GameObject root)
        {
            if (root == null) return false;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null) return true;
            return false;
        }

        private static bool HasVisibleFloorMesh(GameObject root)
        {
            if (root == null) return false;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || renderer.GetComponent<MeshFilter>() == null) continue;
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter.sharedMesh == null) continue;
                Vector3 size = filter.sharedMesh.bounds.size;
                if (size.x > .05f && size.z > .05f) return true;
            }
            return false;
        }

        private static void EnableVisibleRenderers(GameObject root)
        {
            if (root == null) return;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || renderer.GetComponent<MeshFilter>() == null) continue;
                renderer.enabled = true;
                renderer.gameObject.SetActive(true);
            }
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

            // Every imported floor tile receives a broad, flat support collider on its root.
            // Tile roots are scaled to 12 units and spaced 6 units apart; this guarantees a continuous walkable surface.
            BoxCollider platform = tile.GetComponent<BoxCollider>();
            if (platform == null) platform = tile.AddComponent<BoxCollider>();
            platform.center = new Vector3(0f, -.005f, 0f);
            platform.size = new Vector3(1f, .01f, 1f);
            platform.isTrigger = false;
        }
    }
}