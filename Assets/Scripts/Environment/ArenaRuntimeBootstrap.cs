using UnityEngine;

namespace ArcaneRush
{
    public sealed class ArenaRuntimeBootstrap : MonoBehaviour
    {
        private const string TileName = "Imported stone path tile";
        private const string TileResource = "Environment/StoneFloorTile";
        private const int ExpectedTileCount = 169;

        private void Start()
        {
            GameObject basicFloor = GameObject.Find("Basic Arena | Floor");
            if (basicFloor != null && HasVisibleFloorMesh(basicFloor) && HasSolidColliders(basicFloor))
            {
                EnableVisibleRenderers(basicFloor);
                Debug.Log("ARCANE RUSH arena bootstrap: basic arena floor and collision verified; no fallback floor needed.");
                return;
            }

            GameObject island = GameObject.Find("Breeze Island 2 | map");
            if (island != null && HasVisibleFloorMesh(island) && HasSolidColliders(island))
            {
                EnableVisibleRenderers(island);
                Debug.Log("ARCANE RUSH arena bootstrap: Breeze Island 2 mesh and walkable colliders verified; emergency tile floor not required.");
                return;
            }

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
                Debug.LogError("ARCANE RUSH: imported floor source is unavailable. Creating a guaranteed visible emergency floor.");
                return BuildEmergencyFloor();
            }

            int count = 0;
            for (int x = -6; x <= 6; x++)
            for (int z = -6; z <= 6; z++)
            {
                GameObject tile = Instantiate(prefab, new Vector3(x * 12f, 0f, z * 12f), Quaternion.identity);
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

            if (count != ExpectedTileCount)
            {
                Debug.LogError("ARCANE RUSH: imported floor fallback was incomplete (" + count + "/169). Replacing it with a guaranteed visible floor.");
                foreach (Transform item in FindObjectsOfType<Transform>())
                    if (item != null && item.name == TileName)
                        Destroy(item.gameObject);
                return BuildEmergencyFloor();
            }

            Debug.LogWarning("ARCANE RUSH: restored floor using the ready-made Quaternius Medieval Village path mesh.");
            return count;
        }

        private static int BuildEmergencyFloor()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null)
            {
                Debug.LogError("ARCANE RUSH: no supported shader is available for the emergency floor.");
                return 0;
            }

            Mesh mesh = new Mesh { name = "ARCANE RUSH | Emergency walkable floor mesh" };
            mesh.vertices = new[]
            {
                new Vector3(-.5f, 0f, -.5f),
                new Vector3(-.5f, 0f, .5f),
                new Vector3(.5f, 0f, .5f),
                new Vector3(.5f, 0f, -.5f)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 0f)
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            Material material = new Material(shader);
            material.name = "ARCANE RUSH | Emergency stone floor material";
            material.color = new Color(.24f, .29f, .34f, 1f);

            int created = 0;
            for (int x = -6; x <= 6; x++)
            for (int z = -6; z <= 6; z++)
            {
                GameObject tile = new GameObject(TileName);
                tile.transform.position = new Vector3(x * 6f, 0f, z * 6f);
                tile.transform.localScale = Vector3.one * 12f;
                MeshFilter filter = tile.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                MeshRenderer renderer = tile.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                BoxCollider collider = tile.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, -.01f, 0f);
                collider.size = new Vector3(1f, .02f, 1f);
                collider.isTrigger = false;
                created++;
            }

            Debug.LogWarning("ARCANE RUSH: emergency floor created: " + created +
                " visible tiles with solid colliders. Imported island/floor assets were unavailable.");
            return created;
        }

        private static bool HasSolidColliders(GameObject root)
        {
            if (root == null) return false;
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
                if (collider != null && !collider.isTrigger) return true;
            return false;
        }

        private static bool HasAnyMesh(GameObject root)
        {
            if (root == null) return false;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null) return true;
            return false;
        }

        private static bool HasRenderableGeometry(Renderer renderer)
        {
            if (renderer == null) return false;

            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null) return true;

            SkinnedMeshRenderer skinned = renderer as SkinnedMeshRenderer;
            return skinned != null && skinned.sharedMesh != null;
        }

        private static bool HasVisibleFloorMesh(GameObject root)
        {
            if (root == null) return false;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || !HasRenderableGeometry(renderer)) continue;
                // Renderer.bounds is in world space and remains valid when imported GLB
                // meshes are nested, scaled, or represented by a skinned renderer.
                Vector3 size = renderer.bounds.size;
                if (size.x > .05f && size.z > .05f) return true;
            }
            return false;
        }

        private static void EnableVisibleRenderers(GameObject root)
        {
            if (root == null) return;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || !HasRenderableGeometry(renderer)) continue;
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