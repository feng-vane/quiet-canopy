using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Atelier.Authoring
{
    /// <summary>
    /// Persistent URP material finishing. No scene, prefab or layout transforms are changed.
    /// Detail maps are authored here from periodic functions; the natural wood albedo
    /// is an AI-generated project asset with its prompt and source recorded alongside it.
    /// </summary>
    public static class MaterialRefinement
    {
        const string Root = "Assets/LivingAtelier/";
        const string Maps = Root + "Art/Textures/SurfaceDetail/";
        const string Version = "atelier-surface-detail-v1";
        const string DetailRevision = "Organic2";
        const string NaturalOakPath = Maps + "OakNatural_v2.png";
        const string NaturalOakVersion = "natural-oak-v2";
        const string OakVersionTag = "AtelierNaturalOakVersion";
        const string OakOriginalTag = "AtelierNaturalOakOriginalColor";
        const string NaturalLinenPath = Maps + "LinenNatural_v2.png";
        const string NaturalLinenVersion = "natural-linen-v2";
        const string LinenVersionTag = "AtelierNaturalLinenVersion";
        const string LinenOriginalTag = "AtelierNaturalLinenOriginalColor";
        // Measured mean of decoded sRGB texture samples, not a visual brightness guess.
        static readonly Color OakMeanLinear = new Color(.474623f, .288347f, .141972f, 1);
        static readonly Color NaturalMeanLinear = new Color(.709856f, .438465f, .207047f, 1);
        static readonly Color WeaveMeanLinear = new Color(.581247f, .549280f, .404995f, 1);
        static readonly Color LinenMeanLinear = new Color(.513016f, .478012f, .375210f, 1);
        static readonly string[] LinenMaterials = { "Linen", "CottonRust", "Felt" };
        const int Size = 512;
        const float Tau = Mathf.PI * 2;

        enum Grain { Wood, Weave, Clay, Stone, Brushed, Enamel, Leaf, Soil }
        sealed class Finish
        {
            public readonly string name;
            public readonly Grain grain;
            public readonly float smoothness, relief, metallic;
            public Finish(string name, Grain grain, float smoothness, float relief, float metallic = 0)
            { this.name = name; this.grain = grain; this.smoothness = smoothness; this.relief = relief; this.metallic = metallic; }
        }

        // Values are maximum smoothness; the mask reduces it locally by 8–30%.
        // Paint/enamel is dielectric even when the body beneath it is metal.
        static readonly Finish[] Finishes =
        {
            new Finish("Oak", Grain.Wood, .44f, .13f),
            new Finish("Walnut", Grain.Wood, .49f, .11f),
            new Finish("Bark", Grain.Wood, .19f, .43f),
            new Finish("BotWood", Grain.Wood, .21f, .32f),
            new Finish("Linen", Grain.Weave, .21f, .18f),
            new Finish("CottonRust", Grain.Weave, .20f, .16f),
            new Finish("Felt", Grain.Weave, .14f, .12f),
            new Finish("Shade", Grain.Weave, .24f, .20f),
            new Finish("Clay", Grain.Clay, .29f, .24f),
            new Finish("Stone", Grain.Stone, .39f, .24f),
            new Finish("StoneWall", Grain.Stone, .33f, .21f),
            new Finish("Gravel", Grain.Stone, .16f, .38f),
            new Finish("Soil", Grain.Soil, .12f, .45f),
            new Finish("Metal", Grain.Enamel, .43f, .12f),
            new Finish("TVBezel", Grain.Enamel, .48f, .10f),
            new Finish("MistEnamel", Grain.Enamel, .69f, .09f),
            new Finish("Brass", Grain.Brushed, .70f, .13f, 1),
            new Finish("SpunSteel", Grain.Brushed, .76f, .16f, 1),
            new Finish("LeafA", Grain.Leaf, .43f, .13f),
            new Finish("LeafB", Grain.Leaf, .39f, .13f),
            new Finish("LeafC", Grain.Leaf, .34f, .12f),
            new Finish("BotDeep", Grain.Leaf, .43f, .14f),
            new Finish("BotLeaf", Grain.Leaf, .40f, .14f),
            new Finish("BotLime", Grain.Leaf, .35f, .12f),
            new Finish("BotSilver", Grain.Leaf, .31f, .10f),
            new Finish("BotGold", Grain.Leaf, .32f, .11f)
        };

        [MenuItem("Atelier/V3/Refine material finishes")]
        public static void Apply()
        {
            Directory.CreateDirectory(Maps);
            AssetDatabase.Refresh();
            foreach (Grain grain in Enum.GetValues(typeof(Grain))) EnsureMaps(grain);
            foreach (var finish in Finishes)
            {
                string path = Root + "Art/Materials/" + finish.name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material) throw new InvalidDataException("Missing finish: " + path);
                if (material.shader.name != "Universal Render Pipeline/Lit")
                    throw new InvalidDataException("Unexpected finish shader: " + path);
                Backup(path);
                Bind(material, finish);
            }
            ApplyNaturalOak();
            ApplyNaturalLinen();
            ApplyMeshSpecificFinishes();
            // Fusion growth is procedural and has no UVs or tangents. Do not attach
            // tangent-space maps there: that would create invalid lighting on every leaf.
            Scalar("Fusion/Olive petiole", .24f);
            Scalar("Fusion/Mature blade", .37f);
            Scalar("Fusion/Canopy blade", .33f);
            Scalar("Fusion/Young fold", .29f);
            Scalar("Fusion/Ginkgo wood", .20f);
            foreach (string name in new[] { "Flower ivory", "Petal rose", "Petal lavender", "Pollen" }) Scalar("Fusion/" + name, .22f);
            foreach (string name in new[] { "BotLilac", "BotWhite", "BotEmber", "Petal", "Violet" }) Scalar("Art/Materials/" + name, .23f);
            foreach (string path in Directory.GetFiles(Root + "Art/Textures", "*.png")) Configure(path.Replace('\\', '/'), false, true);
            AssetDatabase.SaveAssets();
            Audit();
            Debug.Log("ATELIER_MATERIAL_REFINEMENT: material finishes saved; scene layout untouched.");
        }

        static void Bind(Material material, Finish finish)
        {
            material.SetTexture("_BumpMap", Load(finish.grain, "Normal"));
            material.SetTexture("_MetallicGlossMap", Load(finish.grain, "Mask"));
            material.SetTexture("_OcclusionMap", Load(finish.grain, "Mask"));
            material.SetFloat("_WorkflowMode", 1);
            material.SetFloat("_SmoothnessTextureChannel", 0);
            material.SetFloat("_Metallic", finish.metallic);
            material.SetFloat("_Smoothness", finish.smoothness);
            material.SetFloat("_BumpScale", finish.relief);
            material.SetFloat("_OcclusionStrength", finish.grain == Grain.Weave || finish.grain == Grain.Soil ? .35f : .18f);
            material.SetFloat("_SpecularHighlights", 1);
            material.SetFloat("_EnvironmentReflections", 1);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            material.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            material.DisableKeyword("_SPECULAR_SETUP");
            material.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        static void ApplyMeshSpecificFinishes()
        {
            const string sandPath = Root + "Art/Materials/BotSand.mat";
            var sand = AssetDatabase.LoadAssetAtPath<Material>(sandPath);
            if (!sand || sand.shader.name != "Universal Render Pipeline/Lit")
                throw new InvalidDataException("Missing URP sand finish");
            BackupRevision(sandPath, "mesh-specific-finishes-v3");
            // HourglassMotion replaces the imported piles with dynamic meshes and
            // grain particles that have no UVs/tangents. Explicitly remove previously
            // bound maps as well as the keywords; omitting the profile alone is not enough.
            foreach (string property in new[] { "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" }) sand.SetTexture(property, null);
            foreach (string keyword in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A", "_SPECULAR_SETUP" })
                sand.DisableKeyword(keyword);
            sand.SetFloat("_WorkflowMode", 1);
            sand.SetFloat("_SmoothnessTextureChannel", 0);
            sand.SetFloat("_Smoothness", .17f);
            sand.SetFloat("_Metallic", 0);
            sand.SetFloat("_BumpScale", 0);
            sand.SetFloat("_OcclusionStrength", 0);
            sand.enableInstancing = true;
            EditorUtility.SetDirty(sand);

            const string stonePath = Root + "Fusion/Honed limestone.mat";
            var stone = AssetDatabase.LoadAssetAtPath<Material>(stonePath);
            if (!stone || stone.shader.name != "Universal Render Pipeline/Lit")
                throw new InvalidDataException("Missing URP honed limestone finish");
            BackupRevision(stonePath, "mesh-specific-finishes-v3");
            // The slab belongs to the static UV-mapped FBX, not the procedural foliage.
            // Its existing solid base colour/albedo stays unchanged. A maximum .33 with
            // the Stone mask averages close to the previous uniform .28 smoothness.
            Bind(stone, new Finish("Honed limestone", Grain.Stone, .33f, .14f));
        }

        static Color CompensateOak(Color original)
            => CompensateMean(original, OakMeanLinear, NaturalMeanLinear);

        static Color CompensateMean(Color original, Color oldMean, Color newMean)
        {
            var linear = original.linear;
            var compensated = new Color(linear.r * oldMean.r / newMean.r,
                linear.g * oldMean.g / newMean.g,
                linear.b * oldMean.b / newMean.b, original.a).gamma;
            compensated.a = original.a;
            return compensated;
        }

        static string SerializeColor(Color color) => string.Join(",", new[] { color.r, color.g, color.b, color.a }
            .Select(c => c.ToString("R", CultureInfo.InvariantCulture)));

        static Color ParseColor(string value)
        {
            var parts = value.Split(',');
            if (parts.Length != 4) throw new InvalidDataException("Invalid saved original material tint");
            return new Color(float.Parse(parts[0], CultureInfo.InvariantCulture), float.Parse(parts[1], CultureInfo.InvariantCulture),
                float.Parse(parts[2], CultureInfo.InvariantCulture), float.Parse(parts[3], CultureInfo.InvariantCulture));
        }

        static Texture2D ConfigureNaturalAlbedo(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Missing accepted natural albedo", path);
            Configure(path, false, true);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            // The built-in generator delivered a 1254-square source. The original file
            // remains untouched; Unity makes a power-of-two 1024 mip chain for the player.
            if (importer.maxTextureSize != 1024 || importer.npotScale != TextureImporterNPOTScale.ToNearest ||
                importer.alphaSource != TextureImporterAlphaSource.None || importer.alphaIsTransparency)
            {
                importer.maxTextureSize = 1024;
                importer.npotScale = TextureImporterNPOTScale.ToNearest;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.alphaIsTransparency = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void ApplyNaturalOak()
        {
            var texture = ConfigureNaturalAlbedo(NaturalOakPath);
            foreach (string name in new[] { "Oak", "Walnut" })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Materials/" + name + ".mat");
                BackupRevision(AssetDatabase.GetAssetPath(material), NaturalOakVersion);
                string original = material.GetTag(OakOriginalTag, false, "");
                if (string.IsNullOrEmpty(original))
                {
                    original = SerializeColor(material.GetColor("_BaseColor"));
                    material.SetOverrideTag(OakOriginalTag, original);
                }
                if (material.GetTag(OakVersionTag, false, "") != NaturalOakVersion)
                {
                    material.SetColor("_BaseColor", CompensateOak(ParseColor(original)));
                    material.SetOverrideTag(OakVersionTag, NaturalOakVersion);
                }
                material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
                if (material.HasProperty("_Color")) material.SetColor("_Color", material.GetColor("_BaseColor"));
                EditorUtility.SetDirty(material);
            }
        }

        static void ApplyNaturalLinen()
        {
            var texture = ConfigureNaturalAlbedo(NaturalLinenPath);
            var previous = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/Textures/Basketweave.png");
            if (!previous) throw new InvalidDataException("Missing original Basketweave texture");
            foreach (string name in LinenMaterials)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Materials/" + name + ".mat");
                if (!material) throw new InvalidDataException("Missing textile material " + name);
                var current = material.GetTexture("_BaseMap");
                // Scoped migration only. A later artist-assigned third texture wins.
                if (current != previous && current != texture) continue;
                BackupRevision(AssetDatabase.GetAssetPath(material), NaturalLinenVersion);
                Vector2 scale = material.GetTextureScale("_BaseMap"), offset = material.GetTextureOffset("_BaseMap");
                string original = material.GetTag(LinenOriginalTag, false, "");
                if (string.IsNullOrEmpty(original))
                {
                    original = SerializeColor(material.GetColor("_BaseColor"));
                    material.SetOverrideTag(LinenOriginalTag, original);
                }
                if (material.GetTag(LinenVersionTag, false, "") != NaturalLinenVersion)
                {
                    material.SetColor("_BaseColor", CompensateMean(ParseColor(original), WeaveMeanLinear, LinenMeanLinear));
                    material.SetOverrideTag(LinenVersionTag, NaturalLinenVersion);
                }
                material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
                if (material.HasProperty("_Color")) material.SetColor("_Color", material.GetColor("_BaseColor"));
                if (material.GetTextureScale("_BaseMap") != scale || material.GetTextureOffset("_BaseMap") != offset)
                    throw new InvalidDataException("Unexpected textile UV change " + name);
                EditorUtility.SetDirty(material);
            }
        }

        static void Scalar(string relative, float smoothness)
        {
            string path = Root + relative + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material || material.shader.name != "Universal Render Pipeline/Lit") return;
            Backup(path);
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_Smoothness", smoothness);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        static string MapPath(Grain grain, string kind) => Maps + grain + "_" + DetailRevision + "_" + kind + ".png";
        static Texture2D Load(Grain grain, string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath(grain, kind));

        static void Backup(string path)
            => BackupRevision(path, Version);

        static void BackupRevision(string path, string version)
        {
            string backup = ".local/material-backups/" + version + "/" + path;
            if (File.Exists(backup)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(backup));
            File.Copy(path, backup);
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0x00ffffffu) / 8388607.5f - 1;
            }
        }

        static int Wrap(int value, int period) => (value % period + period) % period;
        static float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);

        // Wrapped hash values and quintic interpolation give seamless normals without
        // the diagonal sine lattice seen in the dusk stone and ceramic closeups.
        static float TileNoise(float u, float v, int columns, int rows, int seed)
        {
            float px = u * columns, py = v * rows;
            int x = Mathf.FloorToInt(px), y = Mathf.FloorToInt(py);
            float fx = Fade(px - x), fy = Fade(py - y);
            int x0 = Wrap(x, columns), x1 = Wrap(x + 1, columns);
            int y0 = Wrap(y, rows), y1 = Wrap(y + 1, rows);
            return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), fx),
                Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), fx), fy);
        }

        // Fixed seeds and two independent feature scales; v1 maps remain for comparison.
        static float Height(Grain grain, float u, float v)
        {
            float wave = TileNoise(u, v, 7, 5, 71);
            float fine = .68f * TileNoise(u, v, 127, 131, 423) + .32f * TileNoise(u, v, 211, 197, 1987);
            switch (grain)
            {
                case Grain.Wood:
                    float phase = Tau * (34 * u + .36f * Mathf.Sin(Tau * 2 * v) + .10f * wave);
                    return .5f + .18f * Mathf.Sin(phase) + .07f * Mathf.Sin(phase * 3) + .025f * fine;
                case Grain.Weave:
                    float warp = Mathf.Cos(Tau * 64 * u), weft = Mathf.Cos(Tau * 64 * v);
                    float over = Mathf.Sin(Tau * 32 * u) * Mathf.Sin(Tau * 32 * v);
                    return .5f + .16f * Mathf.Lerp(warp, weft, .5f + .5f * over) + .08f * warp * weft + .018f * fine;
                case Grain.Clay:
                    return .5f + .08f * fine + .025f * wave;
                case Grain.Stone:
                    float pit = Mathf.Pow(Mathf.Max(0, fine), 4);
                    return .54f + .035f * wave - .27f * pit + .018f * Mathf.Sin(Tau * (4 * u + v));
                case Grain.Brushed:
                    return .5f + .10f * Mathf.Sin(Tau * (94 * v + .05f * Mathf.Sin(Tau * 2 * u))) + .035f * fine;
                case Grain.Enamel:
                    return .5f + .045f * fine + .018f * wave;
                case Grain.Leaf:
                    return .5f + .055f * Mathf.Cos(Tau * (12 * u + 6 * v)) + .018f * fine;
                default:
                    return .5f + .23f * fine + .13f * wave;
            }
        }

        static Color Normal(Grain grain, float u, float v)
        {
            const float step = 1f / Size;
            float dx = Height(grain, u + step, v) - Height(grain, u - step, v);
            float dy = Height(grain, u, v + step) - Height(grain, u, v - step);
            var n = new Vector3(-dx * 2.5f, -dy * 2.5f, 1).normalized;
            return new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
        }

        static Color Mask(Grain grain, float u, float v)
        {
            float h = Height(grain, u, v);
            // URP Lit uses R for metallic, G for occlusion, A for smoothness.
            return new Color(grain == Grain.Brushed ? 1 : 0, Mathf.Lerp(.79f, 1, h), 0, Mathf.Lerp(.70f, 1, h));
        }

        static void EnsureMaps(Grain grain)
        {
            foreach (string kind in new[] { "Normal", "Mask" })
            {
                string path = MapPath(grain, kind);
                if (!File.Exists(path))
                {
                    var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true);
                    var pixels = new Color32[Size * Size];
                    for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
                        pixels[y * Size + x] = kind == "Normal" ? Normal(grain, (float)x / Size, (float)y / Size) : Mask(grain, (float)x / Size, (float)y / Size);
                    texture.SetPixels32(pixels); texture.Apply();
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(texture);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }
                Configure(path, kind == "Normal", false);
            }
        }

        static void Configure(string path, bool normal, bool color)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidDataException("Missing texture importer: " + path);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType == type && importer.sRGBTexture == color && importer.mipmapEnabled &&
                importer.wrapMode == TextureWrapMode.Repeat && importer.filterMode == FilterMode.Trilinear &&
                importer.anisoLevel == 8 && !importer.isReadable && importer.textureCompression == TextureImporterCompression.CompressedHQ) return;
            Backup(path + ".meta");
            importer.textureType = type;
            importer.sRGBTexture = color;
            importer.convertToNormalmap = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.SaveAndReimport();
        }

        [MenuItem("Atelier/V3/Audit material finishes")]
        public static void Audit()
        {
            var errors = new List<string>();
            var report = new StringBuilder("Material finishing / " + Version + "\n");
            report.AppendLine("Material\tDetail\tMaximum smoothness\tRelief\tMetallic");
            foreach (var finish in Finishes)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Materials/" + finish.name + ".mat");
                if (!material) { errors.Add("Missing material " + finish.name); continue; }
                if (material.GetTexture("_BumpMap") != Load(finish.grain, "Normal") || !material.IsKeywordEnabled("_NORMALMAP")) errors.Add("Missing normal binding " + finish.name);
                if (material.GetTexture("_MetallicGlossMap") != Load(finish.grain, "Mask") || !material.IsKeywordEnabled("_METALLICSPECGLOSSMAP")) errors.Add("Missing mask binding " + finish.name);
                if (Mathf.Abs(material.GetFloat("_Smoothness") - finish.smoothness) > .0001f) errors.Add("Wrong smoothness " + finish.name);
                if (Mathf.Abs(material.GetFloat("_Metallic") - finish.metallic) > .0001f) errors.Add("Wrong metallic " + finish.name);
                if (Mathf.Abs(material.GetFloat("_BumpScale") - finish.relief) > .0001f) errors.Add("Wrong normal intensity " + finish.name);
                report.AppendLine(string.Join("\t", finish.name, finish.grain, finish.smoothness.ToString("F2", CultureInfo.InvariantCulture), finish.relief.ToString("F2", CultureInfo.InvariantCulture), finish.metallic));
            }
            var sand = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Materials/BotSand.mat");
            if (!sand) errors.Add("Missing dynamic sand finish");
            else
            {
                foreach (string property in new[] { "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" })
                    if (sand.GetTexture(property)) errors.Add("UV-less sand still has map " + property);
                foreach (string keyword in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A" })
                    if (sand.IsKeywordEnabled(keyword)) errors.Add("UV-less sand still has keyword " + keyword);
                if (Mathf.Abs(sand.GetFloat("_Smoothness") - .17f) > .0001f || sand.GetFloat("_Metallic") != 0 || sand.GetFloat("_BumpScale") != 0)
                    errors.Add("Incorrect dynamic sand scalar finish");
            }
            var stone = AssetDatabase.LoadAssetAtPath<Material>(Root + "Fusion/Honed limestone.mat");
            if (!stone || !Load(Grain.Stone, "Normal") || !Load(Grain.Stone, "Mask")) errors.Add("Missing limestone finish/maps");
            else if (stone.GetTexture("_BumpMap") != Load(Grain.Stone, "Normal") || stone.GetTexture("_MetallicGlossMap") != Load(Grain.Stone, "Mask") ||
                stone.GetTexture("_OcclusionMap") != Load(Grain.Stone, "Mask") || !stone.IsKeywordEnabled("_NORMALMAP") ||
                !stone.IsKeywordEnabled("_METALLICSPECGLOSSMAP") || !stone.IsKeywordEnabled("_OCCLUSIONMAP") ||
                Mathf.Abs(stone.GetFloat("_BumpScale") - .14f) > .0001f || Mathf.Abs(stone.GetFloat("_Smoothness") - .33f) > .0001f ||
                Mathf.Abs(stone.GetFloat("_OcclusionStrength") - .18f) > .0001f)
                errors.Add("Incorrect static limestone detail binding");
            report.AppendLine("BotSand: UV-less dynamic meshes use scalar smoothness .17, no normal/metallic/occlusion maps. Honed limestone: UV-mapped static slab uses Stone detail at .14 relief / .18 occlusion, .33 maximum smoothness.");
            foreach (Grain grain in Enum.GetValues(typeof(Grain)))
            {
                for (int i = 0; i < 32; i++)
                {
                    float t = i / 32f;
                    if (Mathf.Abs(Height(grain, 0, t) - Height(grain, 1, t)) > .0002f || Mathf.Abs(Height(grain, t, 0) - Height(grain, t, 1)) > .0002f)
                        errors.Add("Non-periodic detail " + grain);
                    Color mask = Mask(grain, t, t * .47f);
                    if (mask.r != (grain == Grain.Brushed ? 1 : 0) || mask.a < 0 || mask.a > 1) errors.Add("Invalid packed channels " + grain);
                    Color n = Normal(grain, t, t * .47f);
                    var direction = new Vector3(n.r * 2 - 1, n.g * 2 - 1, n.b * 2 - 1);
                    if (float.IsNaN(direction.sqrMagnitude) || Mathf.Abs(direction.sqrMagnitude - 1) > .001f || direction.z <= 0)
                        errors.Add("Invalid normal " + grain);
                    Color first = Normal(grain, 0, t), last = Normal(grain, 1, t);
                    Color bottom = Normal(grain, t, 0), top = Normal(grain, t, 1);
                    if (Mathf.Abs(first.r - last.r) + Mathf.Abs(first.g - last.g) > .001f || Mathf.Abs(bottom.r - top.r) + Mathf.Abs(bottom.g - top.g) > .001f)
                        errors.Add("Non-periodic normal " + grain);
                }
                foreach (string kind in new[] { "Normal", "Mask" })
                {
                    string path = MapPath(grain, kind);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (!texture || !importer || texture.mipmapCount <= 1 || importer.sRGBTexture || importer.anisoLevel < 8 ||
                        (kind == "Normal" && importer.textureType != TextureImporterType.NormalMap)) errors.Add("Incorrect data import " + path);
                }
            }
            var oakImporter = AssetImporter.GetAtPath(NaturalOakPath) as TextureImporter;
            var oakTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(NaturalOakPath);
            if (!oakTexture || !oakImporter || !oakImporter.sRGBTexture || oakImporter.textureType != TextureImporterType.Default ||
                !oakImporter.mipmapEnabled || oakImporter.wrapMode != TextureWrapMode.Repeat || oakImporter.filterMode != FilterMode.Trilinear ||
                oakImporter.anisoLevel < 8 || oakTexture.width != 1024 || oakTexture.height != 1024 || oakTexture.mipmapCount <= 1 ||
                oakImporter.alphaSource != TextureImporterAlphaSource.None || oakImporter.alphaIsTransparency)
                errors.Add("Incorrect natural oak color/mipmap import");
            foreach (string name in new[] { "Oak", "Walnut" })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Materials/" + name + ".mat");
                if (!material || material.GetTexture("_BaseMap") != oakTexture || material.GetTag(OakVersionTag, false, "") != NaturalOakVersion)
                    errors.Add("Missing natural oak binding/version " + name);
                else
                {
                    var original = ParseColor(material.GetTag(OakOriginalTag, false, ""));
                    var compensated = CompensateOak(original);
                    var before = original.linear * OakMeanLinear;
                    var after = compensated.linear * NaturalMeanLinear;
                    if (Mathf.Abs(before.r - after.r) + Mathf.Abs(before.g - after.g) + Mathf.Abs(before.b - after.b) > .0002f)
                        errors.Add("Natural oak mean color compensation failed " + name);
                    report.AppendLine(name + " natural oak: original tint=" + SerializeColor(original) + "; current=" + SerializeColor(material.GetColor("_BaseColor")));
                }
            }
            var linenImporter = AssetImporter.GetAtPath(NaturalLinenPath) as TextureImporter;
            var linenTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(NaturalLinenPath);
            var previousWeave = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/Textures/Basketweave.png");
            if (!linenTexture || !linenImporter || !linenImporter.sRGBTexture || linenImporter.textureType != TextureImporterType.Default ||
                !linenImporter.mipmapEnabled || linenImporter.wrapMode != TextureWrapMode.Repeat || linenImporter.filterMode != FilterMode.Trilinear ||
                linenImporter.anisoLevel < 8 || linenTexture.width != 1024 || linenTexture.height != 1024 || linenTexture.mipmapCount <= 1 ||
                linenImporter.alphaSource != TextureImporterAlphaSource.None || linenImporter.alphaIsTransparency)
                errors.Add("Incorrect natural linen color/alpha/mipmap import");
            foreach (string name in LinenMaterials)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Materials/" + name + ".mat");
                if (!material) { errors.Add("Missing textile " + name); continue; }
                var texture = material.GetTexture("_BaseMap");
                if (texture == previousWeave) { errors.Add("Unmigrated matching textile " + name); continue; }
                if (texture != linenTexture)
                {
                    report.AppendLine(name + " textile migration skipped: artist-assigned texture preserved.");
                    continue;
                }
                if (material.GetTag(LinenVersionTag, false, "") != NaturalLinenVersion) errors.Add("Missing natural linen version " + name);
                var original = ParseColor(material.GetTag(LinenOriginalTag, false, ""));
                var compensated = CompensateMean(original, WeaveMeanLinear, LinenMeanLinear);
                var before = original.linear * WeaveMeanLinear;
                var after = compensated.linear * LinenMeanLinear;
                if (Mathf.Abs(before.r - after.r) + Mathf.Abs(before.g - after.g) + Mathf.Abs(before.b - after.b) > .0002f ||
                    Mathf.Abs(compensated.a - original.a) > .0001f)
                    errors.Add("Natural linen mean color/alpha compensation failed " + name);
                report.AppendLine(name + " natural linen: original=" + SerializeColor(original) + "; current=" + SerializeColor(material.GetColor("_BaseColor")) +
                    "; tiling=" + material.GetTextureScale("_BaseMap") + "; offset=" + material.GetTextureOffset("_BaseMap"));
            }
            report.AppendLine("Checks: periodic detail, linear normal/mask imports, mipmaps, material bindings, dielectric enamel / metallic bare metal.");
            report.AppendLine("Detail revision Organic2: seeded periodic hash noise with quintic interpolation replaces cross-sine grain; v1 detail files remain. No geometry/UV/base-colour changes.");
            report.AppendLine("Natural oak: sRGB, 1024-square mip chain, repeat/trilinear/aniso8; one-time linear-mean tint compensation with saved original tint and version tag.");
            report.AppendLine("Natural linen: scoped Basketweave migration; sRGB opaque 1024 mip chain, repeat/trilinear/aniso8, UV scale/offset preserved, one-time mean tint correction.");
            report.AppendLine("Layout: no scene or prefab transforms modified. Runtime fusion foliage keeps scalar finishes because its mesh has no UVs.");
            report.AppendLine(errors.Count == 0 ? "PASS" : string.Join("\n", errors));
            Directory.CreateDirectory("Verification/V3/MaterialRefinement");
            File.WriteAllText("Verification/V3/MaterialRefinement/material-audit.txt", report.ToString());
            if (errors.Count != 0) throw new InvalidDataException(string.Join("\n", errors));
        }
    }

    // Re-apply after the older authors have recreated fusion materials, immediately
    // before the current edition is bundled. Existing UVs, albedos and colours stay intact.
    sealed class MaterialRefinementBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 30;
        public void OnPreprocessBuild(BuildReport report)
        {
            string path = report.summary.outputPath.Replace('\\', '/');
            if (path.Contains("/Windows_Residence/") || path.Contains("/Windows_V3/")) MaterialRefinement.Apply();
        }
    }
}
