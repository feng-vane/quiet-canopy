using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Atelier.V2;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Atelier.Authoring
{
    /// <summary>
    /// Additive, reversible architectural authoring. Existing transforms, colliders,
    /// mount surfaces and the saved residential arrangement are never edited.
    /// Call ApplyToOpenScene after the edition authors and before saving the scene.
    /// </summary>
    public static partial class ArchitectureRefinement
    {
        const string ScenePath = "Assets/LivingAtelier/Scenes/LivingAtelier_V3.unity";
        const string LayoutPath = "Assets/LivingAtelier/SurfaceStudio/ResidentialCourse.asset";
        const string AssetRoot = "Assets/LivingAtelier/Art/QuietCanopy/";
        const string RestorePath = "Assets/LivingAtelier/Scripts/Editor/QuietCanopyRestore.json";
        public const string RootName = "Quiet Canopy • architectural refinement";
        const string Revision = "quiet-canopy-3";
        const float FloorY = -.0015f; // 3.5 mm above the original slab; below all plinth tops.

        [Serializable] sealed class RendererState { public string id; public bool enabled; }
        [Serializable] sealed class RestoreState
        {
            public string scene;
            public List<RendererState> renderers = new List<RendererState>();
        }
        sealed class OriginalState
        {
            public readonly Dictionary<Transform, Matrix4x4> transforms;
            public readonly Dictionary<Collider, string> colliders;
            public readonly string layout;
            public OriginalState(Scene scene)
            {
                transforms = Components<Transform>(scene).ToDictionary(t => t, t => t.localToWorldMatrix);
                colliders = Components<Collider>(scene).ToDictionary(c => c, c => EditorJsonUtility.ToJson(c));
                layout = Hash(LayoutPath);
            }
            public void Verify()
            {
                if (layout != Hash(LayoutPath)) throw new InvalidDataException("ResidentialCourse changed during architectural authoring.");
                if (transforms.Any(p => !p.Key || p.Key.localToWorldMatrix != p.Value))
                    throw new InvalidDataException("An existing scene transform changed during architectural authoring.");
                if (colliders.Any(p => !p.Key || EditorJsonUtility.ToJson(p.Key) != p.Value))
                    throw new InvalidDataException("An existing collision or support boundary changed during architectural authoring.");
            }
        }

        static T[] Components<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
        static string Hash(string path)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "");
        }
        static GameObject FindRoot(Scene scene) => scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);

        [MenuItem("Atelier/V3/Apply Quiet Canopy Architecture")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath);
            }
            Directory.CreateDirectory(".local/scene-backups");
            string backup = ".local/scene-backups/LivingAtelier_before_QuietCanopy.unity";
            if (!File.Exists(backup)) File.Copy(ScenePath, backup);
            ApplyToOpenScene();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void ApplyToOpenScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("Quiet Canopy only authors the V3 scene.");
            Restore(scene);
            var previous = FindRoot(scene);
            RemoveShell(previous);
            var original = new OriginalState(scene);
            var saved = new RestoreState { scene = ScenePath };
            var root = new GameObject(RootName);
            var existing = Components<Renderer>(scene).Where(r => !r.transform.IsChildOf(root.transform)).ToArray();
            try
            {
                Directory.CreateDirectory(AssetRoot);
                AssetDatabase.Refresh();
                foreach (var r in existing.Where(r => ReplaceDecoration(r.gameObject.name) || DirectoryPart(r) || BenchPart(r) || SupersededCaption(r) || Plinth(r.name) || Plate(r.name)))
                {
                    saved.renderers.Add(new RendererState { id = GlobalObjectId.GetGlobalObjectIdSlow(r).ToString(), enabled = r.enabled });
                    r.enabled = false;
                    EditorUtility.SetDirty(r);
                }
                var botanical = SurfaceScan("Botanical terrazzo","terrazzo_tiles",new Color(.89f,.93f,.88f),1.11f,.25f,.65f);
                var furniture = SurfaceScan("Warm mineral floor","terrazzo_tiles",new Color(.96f,.93f,.88f),1.11f,.22f,.69f);
                var wood = SurfaceScan("Canopy oak","oak_veneer_01",new Color(.98f,.97f,.95f),1.2f,.22f,.77f);
                var brass = Finish("Fine bronze inlay", "Brass", new Color(.52f, .43f, .25f), .43f);
                var studioWood = SurfaceScan("Study oak floor","oak_veneer_01",new Color(.87f,.84f,.77f),1.2f,.25f,.83f);

                // Broad, curved fields leave a continuous six-metre central stone promenade.
                Floor(root.transform, "West botanical field", new Vector2(-8.12f, -17.34f), new Vector2(4.61f, 10.0f), 1.65f, botanical, brass, -.10f);
                Floor(root.transform, "East furniture field", new Vector2(8.10f, -17.34f), new Vector2(4.59f, 10.0f), 1.85f, furniture, brass, .12f);
                Floor(root.transform, "Workshop timber field", new Vector2(19.10f, -17), new Vector2(5.28f, 6.40f), 2.1f, studioWood, brass, 0);
                Floor(root.transform, "Window study timber field", new Vector2(-5.73f, 3.52f), new Vector2(2.87f, 2.96f), .62f, studioWood, brass, 0);
                Floor(root.transform, "Living room mineral field", new Vector2(-5.73f, -3.31f), new Vector2(2.87f, 3.18f), .70f, furniture, brass, 0);
                Floor(root.transform, "Family room mineral field", new Vector2(5.75f, -.04f), new Vector2(2.84f, 6.46f), .85f, furniture, brass, 0);

                GalleryInterior(root.transform, existing, brass, wood);
                Validate(root, existing);
                original.Verify();
                File.WriteAllText(RestorePath, JsonUtility.ToJson(saved, true), new UTF8Encoding(false));
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                WriteAudit(root, original, saved);
                Debug.Log("QUIET_CANOPY_PASS " + Revision + " — architectural geometry applied; existing layout, transforms and collisions preserved.");
            }
            catch
            {
                foreach (var state in saved.renderers) RestoreRenderer(state);
                RemoveShell(root);
                throw;
            }
        }

        static bool ReplaceDecoration(string name) => name=="馆南 / 石窗台" || name=="Garden terrace beyond glazing" || name.StartsWith("Distant ridge ") || name=="馆南 / 玻璃" || name=="馆南 / 窗框" ||
            name=="西翼 / 展窗" || name=="西翼 / 细框" || name=="工坊 / 透明外窗" || name=="工坊 / 窗框" ||
            name=="自由工坊 / 解锁门" || name=="自由工坊 / 解锁门 fin" || name == "采光廊顶" || name == "展馆 / 天窗椽" ||
            name == "Pergola rafter" || name == "Side roof" || name == "Stone joint" || name == "展线 / 石地嵌条" || name == "工坊窄木梁" || name == "工坊檐";

        [MenuItem("Atelier/V3/Remove Quiet Canopy Architecture")]
        public static void Remove()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("Open the V3 scene before removing Quiet Canopy.");
            Restore(scene);
            var root = FindRoot(scene);
            RemoveShell(root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Quiet Canopy removed; original architectural renderer states restored.");
        }
        static void RemoveShell(GameObject root)
        {
            if(!root)return;
            var environment=Object.FindObjectOfType<Atelier.StudioEnvironment>();
            if(environment)
            {
                environment.wallFaces=environment.wallFaces.Where(r=>r&&!r.transform.IsChildOf(root.transform)).ToArray();
                EditorUtility.SetDirty(environment);
            }
            Object.DestroyImmediate(root);
        }
        static void Restore(Scene scene)
        {
            if (!File.Exists(RestorePath)) return;
            var saved = JsonUtility.FromJson<RestoreState>(File.ReadAllText(RestorePath));
            if (saved == null || saved.scene != scene.path) return;
            foreach (var state in saved.renderers) RestoreRenderer(state);
        }
        static void RestoreRenderer(RendererState state)
        {
            if (!GlobalObjectId.TryParse(state.id, out var id)) return;
            var r = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Renderer;
            if (!r) return;
            r.enabled = state.enabled;
            EditorUtility.SetDirty(r);
        }

        static Material Finish(string name, string source, Color? color, float smoothness)
        {
            string path = AssetRoot + name + ".mat";
            var sourceMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/LivingAtelier/Art/Materials/" + source + ".mat");
            if (!sourceMaterial) throw new InvalidDataException("Missing architecture material: " + source);
            var result = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!result) { result = new Material(sourceMaterial); AssetDatabase.CreateAsset(result, path); }
            else result.CopyPropertiesFromMaterial(sourceMaterial);
            result.name = name;
            if (color.HasValue) result.SetColor("_BaseColor", color.Value);
            result.SetFloat("_Smoothness", smoothness);
            result.SetTextureScale("_BaseMap", Vector2.one);
            EditorUtility.SetDirty(result);
            return result;
        }

        static void Store(Transform parent, string name, Mesh mesh, Material material, bool overhead = false)
        {
            string path = AssetRoot + name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            mesh.name = name;
            if (saved) { EditorUtility.CopySerialized(mesh, saved); Object.DestroyImmediate(mesh); }
            else { saved = mesh; AssetDatabase.CreateAsset(saved, path); }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = overhead ? 8 : 2; // Ignore Raycast; decoration must never steal an interaction hit.
            go.AddComponent<MeshFilter>().sharedMesh = saved;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = name.Contains("field") || name.Contains("inlay") ? ShadowCastingMode.Off : ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        static List<Vector3> RoundedField(Vector2 center, Vector2 half, float radius, float skew)
        {
            var points = new List<Vector3>();
            for (int corner = 0; corner < 4; corner++)
            {
                float sx = corner == 0 || corner == 3 ? 1 : -1;
                float sz = corner < 2 ? 1 : -1;
                var c = center + new Vector2(sx * (half.x - radius), sz * (half.y - radius));
                for (int j = 0; j <= 16; j++)
                {
                    float a = (corner * 90 + j * 90f / 16) * Mathf.Deg2Rad;
                    float x = c.x + radius * Mathf.Cos(a), z = c.y + radius * Mathf.Sin(a);
                    x += skew * Mathf.Sin((z - center.y) / half.y * Mathf.PI);
                    points.Add(new Vector3(x, FloorY, z));
                }
            }
            return points;
        }
        static void Floor(Transform root, string name, Vector2 center, Vector2 half, float radius, Material surface, Material edge, float skew)
        {
            var points = RoundedField(center, half, radius, skew);
            var floor = new MeshDraft();
            var inlay = new MeshDraft();
            var middle = new Vector3(center.x, FloorY, center.y);
            for (int i = 0; i < points.Count; i++)
            {
                var a = points[i]; var b = points[(i + 1) % points.Count];
                floor.Triangle(middle, b, a);
                var outward = new Vector3(b.z - a.z, 0, a.x - b.x).normalized * .012f;
                inlay.Quad(a + Vector3.up * .0007f, b + Vector3.up * .0007f, b + outward + Vector3.up * .0007f, a + outward + Vector3.up * .0007f);
            }
            Store(root, name, floor.Build(), surface);
            Store(root, name + " bronze inlay", inlay.Build(), edge);
        }

        static Vector3 LeafPoint(Vector2 center, Vector2 half, float y, float skew, float radius, float angle)
        {
            float x = half.x * radius * Mathf.Cos(angle);
            float z = half.y * radius * Mathf.Sin(angle);
            // Asymmetric taper and a lifted rim create a continuous, gently folded soffit.
            x *= 1 + .055f * Mathf.Sin(angle);
            x += skew * z;
            float lift = .14f * radius * radius + .07f * Mathf.Sin(angle) * radius;
            return new Vector3(center.x + x, y + lift, center.y + z);
        }
        static void Canopy(Transform root, Renderer[] existing, string name, Vector2 center, Vector2 half, float y, float skew, Material shell, Material wood, Material supports = null)
        {
            // Include the small asymmetric rim beyond the ellipse and tall models whose
            // bounds begin above a normal standing-height survey box.
            var area = new Bounds(new Vector3(center.x, 10, center.y), new Vector3(half.x * 2 + 1, 20, half.y * 2 + .3f));
            // Actual exhibit meshes, including taller saved models, determine clearance.
            foreach (var exhibit in existing.Where(r => r.GetComponentInParent<Exhibit>() && r.bounds.Intersects(area)))
                y = Mathf.Max(y, exhibit.bounds.max.y + .30f);
            var top = new MeshDraft();
            const int segments = 80, rings = 10;
            for (int ring = 0; ring < rings; ring++)
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
                    var p = LeafPoint(center, half, y, skew, ring / (float)rings, a);
                    var q = LeafPoint(center, half, y, skew, ring / (float)rings, b);
                    var r = LeafPoint(center, half, y, skew, (ring + 1f) / rings, b);
                    var s = LeafPoint(center, half, y, skew, (ring + 1f) / rings, a);
                    if (ring == 0) { top.Triangle(p, s, r); top.Triangle(p + Vector3.up * .13f, r + Vector3.up * .13f, s + Vector3.up * .13f); }
                    else { top.Quad(s, r, q, p); top.Quad(p + Vector3.up * .13f, q + Vector3.up * .13f, r + Vector3.up * .13f, s + Vector3.up * .13f); }
                    if (ring == rings - 1) top.Quad(r, s, s + Vector3.up * .13f, r + Vector3.up * .13f);
                }
            Store(root, name + " shell", top.Build(smooth: true), shell, true);
            // Three continuous curved ribs clarify the shell thickness without a dense grid.
            var ribs = new MeshDraft();
            foreach (float latitude in new[] { -.58f, 0, .58f })
            {
                float span = Mathf.Sqrt(1 - latitude * latitude) * .94f;
                for (int i = 0; i < 36; i++)
                {
                    Vector3 At(float t)
                    {
                        float x = Mathf.Lerp(-span, span, t), z = latitude;
                        return LeafPoint(center, half, y, skew, Mathf.Sqrt(x * x + z * z), Mathf.Atan2(z, x)) - Vector3.up * .025f;
                    }
                    var a = At(i / 36f); var b = At((i + 1f) / 36);
                    var d = new Vector3(0, 0, .045f);
                    ribs.Quad(a + d, b + d, b - d, a - d);
                    ribs.Quad(a - d - Vector3.up * .045f, b - d - Vector3.up * .045f, b + d - Vector3.up * .045f, a + d - Vector3.up * .045f);
                    ribs.Quad(a + d, b + d, b + d - Vector3.up * .045f, a + d - Vector3.up * .045f);
                    ribs.Quad(b - d, a - d, a - d - Vector3.up * .045f, b - d - Vector3.up * .045f);
                }
            }
            Store(root, name + " curved oak ribs", ribs.Build(smooth: true), wood, true);
            if (supports) CanopySupports(root, existing, name, center, half, y, skew, supports);
        }

        static void CanopySupports(Transform root, Renderer[] existing, string name, Vector2 center, Vector2 half, float y, float skew, Material material)
        {
            var draft = new MeshDraft();
            int side = center.x < 0 ? -1 : 1;
            foreach (float latitude in new[] { -.48f, .48f })
            {
                float z = center.y + latitude * half.y;
                Renderer anchor;
                if (side < 0)
                    anchor = existing.Where(r => r.name == "西翼 / 细框")
                        .OrderBy(r => Mathf.Abs(r.bounds.center.z - z)).FirstOrDefault();
                else
                    anchor = existing.FirstOrDefault(r => (r.name == "展馆 / 工坊共墙 south" || r.name == "展馆 / 工坊共墙 north") &&
                        r.bounds.min.z < z && r.bounds.max.z > z);
                if (!anchor) throw new InvalidDataException("A canopy cantilever has no existing perimeter anchor: " + name);
                var foot = new Vector3(anchor.bounds.center.x, 3.59f, side < 0 ? anchor.bounds.center.z : z);
                if (!anchor.bounds.Contains(foot)) throw new InvalidDataException("A canopy connection misses its perimeter frame: " + name);
                var hub = new Vector3(foot.x - side * 1.10f, y - .10f, z);
                Beam(draft, foot, hub, .070f, .060f);
                // A small round plate overlaps the actual wall/mullion, rather than stopping in the air.
                Beam(draft, foot + Vector3.right * side * .045f, foot - Vector3.right * side * .065f, .115f, .115f);
                for (int branch = 0; branch < 2; branch++)
                {
                    float x = side * (branch == 0 ? .70f : .28f);
                    float v = latitude + (branch == 0 ? -.12f : .12f);
                    var contact = LeafPoint(center, half, y, skew, Mathf.Sqrt(x * x + v * v), Mathf.Atan2(v, x));
                    Beam(draft, hub, contact + Vector3.up * .018f, .060f, .050f);
                    Beam(draft, contact - Vector3.up * .035f, contact + Vector3.up * .015f, .105f, .105f);
                }
            }
            var mesh = draft.Build(smooth: true);
            if (mesh.bounds.min.y <= 3.45f) throw new InvalidDataException("Canopy support clearance is below 3.45 m: " + name);
            // Each new arm stays in its own outer wing, away from the central promenade.
            if (side < 0 ? mesh.bounds.max.x >= -3.0f : mesh.bounds.min.x <= 3.0f)
                throw new InvalidDataException("A canopy support enters the central promenade: " + name);
            Store(root, name + " perimeter cantilevers", mesh, material, true);
        }

        static void Beam(MeshDraft mesh, Vector3 from, Vector3 to, float startRadius, float endRadius)
        {
            var axis = (to - from).normalized;
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) < .9f ? Vector3.up : Vector3.forward).normalized;
            var v = Vector3.Cross(axis, u);
            const int sides = 12;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides;
                var p = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                var q = u * Mathf.Cos(b) + v * Mathf.Sin(b);
                mesh.Quad(from + p * startRadius, from + q * startRadius, to + q * endRadius, to + p * endRadius);
                mesh.Triangle(from, from + q * startRadius, from + p * startRadius);
                mesh.Triangle(to, to + p * endRadius, to + q * endRadius);
            }
        }

        static void WallRibbon(Transform root, string name, float x, float z0, float z1, float height, float bow, Material material)
        {
            var wall = new MeshDraft();
            float direction = Mathf.Sign(bow);
            for (int i = 0; i < 48; i++)
            {
                Vector3 At(float t) => new Vector3(x + bow * Mathf.Sin(Mathf.PI * t), 0, Mathf.Lerp(z0, z1, t));
                float a = i / 48f, b = (i + 1f) / 48;
                var p = At(a); var q = At(b);
                var pt = p + Vector3.up * (height + .18f * Mathf.Sin(Mathf.PI * a));
                var qt = q + Vector3.up * (height + .18f * Mathf.Sin(Mathf.PI * b));
                var thickness = Vector3.right * (direction * .24f);
                wall.Quad(p, pt, qt, q);
                wall.Quad(q + thickness, qt + thickness, pt + thickness, p + thickness);
                wall.Quad(pt, pt + thickness, qt + thickness, qt);
                if (i == 0) wall.Quad(p + thickness, pt + thickness, pt, p);
                if (i == 47) wall.Quad(q, qt, qt + thickness, q + thickness);
            }
            // Both windings are intentional: these external bays are seen through the glass
            // and from outside, independent of the existing room's collision surfaces.
            Store(root, name, wall.Build(doubleSided: true, smooth: true), material);
        }
        sealed class MeshDraft
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> triangles = new List<int>();
            public void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f) return;
                int start = vertices.Count;
                var normal = Vector3.Cross(b - a, c - a).normalized;
                foreach (var p in new[] { a, b, c })
                {
                    vertices.Add(p);
                    uv.Add(Mathf.Abs(normal.y) > .55f ? new Vector2(p.x, p.z) * .45f : new Vector2(p.x + p.z, p.y) * .45f);
                }
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Triangle(a, b, c); Triangle(a, c, d); }
            public Mesh Build(bool doubleSided = false, bool smooth = false)
            {
                if (doubleSided)
                {
                    int count = triangles.Count, offset = vertices.Count;
                    vertices.AddRange(vertices.ToArray()); uv.AddRange(uv.ToArray());
                    for (int i = 0; i < count; i += 3)
                    { triangles.Add(triangles[i] + offset); triangles.Add(triangles[i + 2] + offset); triangles.Add(triangles[i + 1] + offset); }
                }
                var mesh = new Mesh { indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                if (smooth)
                {
                    // Weld normals, not vertices: UV seams and the sharp rim remain intact.
                    // Opposite faces and the 90-degree thickness edge are never averaged.
                    var groups = new Dictionary<Vector3Int, List<int>>();
                    for (int i = 0; i < vertices.Count; i++)
                    {
                        var key = Vector3Int.RoundToInt(vertices[i] * 100000);
                        if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<int>();
                        list.Add(i);
                    }
                    var source = mesh.normals;
                    var normals = new Vector3[source.Length];
                    foreach (var group in groups.Values)
                        foreach (int i in group)
                        {
                            var sum = Vector3.zero;
                            foreach (int other in group)
                                if (Vector3.Dot(source[i], source[other]) > .5f) sum += source[other];
                            normals[i] = sum.normalized;
                        }
                    mesh.normals = normals;
                }
                mesh.RecalculateTangents(); mesh.RecalculateBounds();
                return mesh;
            }
        }

        static void Validate(GameObject root, Renderer[] originals)
        {
            if (root.GetComponentsInChildren<Collider>().Length != 0) throw new InvalidDataException("Architectural decoration added a collision boundary.");
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (!mesh || mesh.vertexCount == 0 || mesh.vertices.Any(v => float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z)))
                    throw new InvalidDataException("Invalid architectural mesh: " + filter.name);
                if (filter.name.Contains("shell") || filter.name.Contains("ribs") || filter.name.Contains("cantilevers"))
                    if (mesh.bounds.min.y < 3.45f) throw new InvalidDataException("Architectural overhead clearance below 3.45 m.");
                if (filter.name.Contains("field") && mesh.bounds.max.y > .001f)
                    throw new InvalidDataException("A floor finish is higher than the preserved walkable surface.");
            }
            var samples = originals.Where(r => r.GetComponentInParent<Exhibit>()).ToArray();
            foreach (var roof in root.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("shell") || r.name.Contains("cantilevers")))
                if (samples.Any(s => roof.bounds.Intersects(s.bounds)))
                    throw new InvalidDataException("A new canopy or support overlaps an existing exhibit: " + roof.name);
        }
        static void WriteAudit(GameObject root, OriginalState original, RestoreState restore)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>();
            var text = new StringBuilder();
            text.AppendLine(Revision + " PASS");
            text.AppendLine("ResidentialCourse SHA256: " + original.layout);
            text.AppendLine("Existing transforms preserved: " + original.transforms.Count);
            text.AppendLine("Existing collider serialized states preserved: " + original.colliders.Count);
            text.AppendLine("Reversible renderer replacements: " + restore.renderers.Count);
            text.AppendLine("New colliders: 0; architectural mesh count: " + filters.Length);
            text.AppendLine("Triangles: " + filters.Sum(f => f.sharedMesh.triangles.Length / 3));
            text.AppendLine("No exhibit, sign, interaction, room boundary or mounting surface moved.");
            foreach (var f in filters) text.AppendLine(f.name + " bounds " + f.sharedMesh.bounds);
            Directory.CreateDirectory("Verification/V3/ArchitectureRefinement");
            File.WriteAllText("Verification/V3/ArchitectureRefinement/architecture-audit.txt", text.ToString(), new UTF8Encoding(false));
        }
    }
}
