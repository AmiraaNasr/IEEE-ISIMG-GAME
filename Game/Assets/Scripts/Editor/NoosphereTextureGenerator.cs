using System.IO;
using UnityEditor;
using UnityEngine;

namespace IEEE.Noosphere.Editor
{
    /// <summary>
    /// Generates crisp procedural textures and sprites for the Knowledge Core globe,
    /// reflective plaza deck, starry twilight sky, planets, UI glass elements,
    /// robot HUD portrait, and the 6 distinct community portal icons.
    /// </summary>
    public static class NoosphereTextureGenerator
    {
        private const string GenTexDir = "Assets/Textures/Generated";

        public static void GenerateAllTextures()
        {
            string fullDir = Path.Combine(Application.dataPath, "Textures", "Generated");
            Directory.CreateDirectory(fullDir);

            GenerateKnowledgeGlobeTexture(Path.Combine(fullDir, "knowledge_globe_tex.png"));
            GeneratePlazaFloorTextures(
                Path.Combine(fullDir, "plaza_floor_albedo.png"),
                Path.Combine(fullDir, "plaza_floor_emissive.png"));
            GeneratePlanetTextures(
                Path.Combine(fullDir, "planet_crater.png"),
                Path.Combine(fullDir, "planet_gas.png"));
            GenerateUiShapes(fullDir);
            GenerateRobotPortrait(Path.Combine(fullDir, "hud_robot_portrait.png"));
            GenerateCommunityIcons(fullDir);

            AssetDatabase.Refresh();

            ConfigureTexture($"{GenTexDir}/knowledge_globe_tex.png", false, true);
            ConfigureTexture($"{GenTexDir}/plaza_floor_albedo.png", false, false);
            ConfigureTexture($"{GenTexDir}/plaza_floor_emissive.png", false, false);
            ConfigureTexture($"{GenTexDir}/planet_crater.png", false, true);
            ConfigureTexture($"{GenTexDir}/planet_gas.png", false, true);

            string[] spriteNames =
            {
                "ui_circle.png", "ui_ring.png", "ui_pill.png", "hud_robot_portrait.png",
                "icon_cis.png", "icon_cs.png", "icon_ras.png", "icon_ias.png", "icon_wie.png", "icon_sight.png"
            };
            foreach (string s in spriteNames)
                ConfigureTexture($"{GenTexDir}/{s}", true, false);
        }

        private static void ConfigureTexture(string assetPath, bool asSprite, bool wrapRepeat)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.textureType = asSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                ti.alphaIsTransparency = asSprite;
                ti.wrapMode = wrapRepeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.maxTextureSize = 1024;
                ti.SaveAndReimport();
            }
        }

        private static void GenerateKnowledgeGlobeTexture(string path)
        {
            int w = 1024, h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h;
                float lat = (v - 0.5f) * Mathf.PI;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float lon = u * Mathf.PI * 2f;

                    // Multi-octave trigonometric continent pattern
                    float n = Mathf.Sin(lon * 2.1f + 0.4f) * Mathf.Cos(lat * 2.4f)
                            + 0.5f * Mathf.Sin(lon * 4.7f - lat * 3.1f)
                            + 0.25f * Mathf.Cos(lon * 9.2f + lat * 6.4f);

                    bool land = n > 0.28f;
                    bool gridLat = (y % 32) < 2;
                    bool gridLon = (x % 32) < 2;

                    Color ocean = new Color(0.06f, 0.24f, 0.68f, 1f);
                    Color continent = new Color(0.32f, 0.78f, 1.0f, 1f);
                    Color c = land ? continent : ocean;

                    if (gridLat || gridLon)
                        c = Color.Lerp(c, new Color(0.65f, 0.94f, 1f, 1f), 0.45f);

                    // Subtle glowing network nodes
                    if (land && (x % 64 < 3) && (y % 64 < 3))
                        c = Color.white;

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GeneratePlazaFloorTextures(string albedoPath, string emissivePath)
        {
            int s = 512;
            var alb = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var em = new Texture2D(s, s, TextureFormat.RGBA32, false);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - s * 0.5f) / (s * 0.5f);
                    float dy = (y - s * 0.5f) / (s * 0.5f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    // Sleek dark slate/navy polished tile base for vivid portal reflections
                    Color baseCol = new Color(0.045f, 0.075f, 0.16f, 1f);
                    Color emCol = Color.black;

                    // Radial rings + radial spoke seams matching reference plaza
                    bool ringLine = Mathf.Abs(r - 0.34f) < 0.0035f || Mathf.Abs(r - 0.60f) < 0.004f || Mathf.Abs(r - 0.88f) < 0.005f;
                    bool subtleTile = (x % 64 < 2) || (y % 64 < 2);
                    float sector = Mathf.Abs(Mathf.Sin(ang * 6f));
                    bool spoke = sector < 0.015f && r > 0.25f && r < 0.92f;

                    if (subtleTile)
                        baseCol = new Color(0.03f, 0.05f, 0.12f, 1f);

                    if (ringLine || spoke)
                    {
                        baseCol = new Color(0.08f, 0.45f, 0.72f, 1f);
                        emCol = new Color(0.0f, 0.24f, 0.48f, 1f);
                    }

                    alb.SetPixel(x, y, baseCol);
                    em.SetPixel(x, y, emCol);
                }
            }
            alb.Apply();
            em.Apply();
            File.WriteAllBytes(albedoPath, alb.EncodeToPNG());
            File.WriteAllBytes(emissivePath, em.EncodeToPNG());
            Object.DestroyImmediate(alb);
            Object.DestroyImmediate(em);
        }

        private static void GeneratePlanetTextures(string craterPath, string gasPath)
        {
            int w = 512, h = 256;
            var crater = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var gas = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float m = 0.5f + 0.5f * (Mathf.Sin(u * 14f + v * 6f) * Mathf.Cos(v * 11f - u * 5f));
                    float ridge = 0.5f + 0.5f * Mathf.Sin(u * 32f + Mathf.Cos(v * 20f) * 2f);
                    Color c1 = Color.Lerp(new Color(0.16f, 0.20f, 0.36f), new Color(0.72f, 0.78f, 0.94f), m * 0.75f + ridge * 0.25f);
                    crater.SetPixel(x, y, c1);

                    float band = 0.5f + 0.5f * Mathf.Sin(v * 26f + Mathf.Sin(u * 10f) * 1.6f);
                    Color c2 = Color.Lerp(new Color(0.12f, 0.24f, 0.58f), new Color(0.55f, 0.82f, 1.0f), band);
                    gas.SetPixel(x, y, c2);
                }
            }
            crater.Apply();
            gas.Apply();
            File.WriteAllBytes(craterPath, crater.EncodeToPNG());
            File.WriteAllBytes(gasPath, gas.EncodeToPNG());
            Object.DestroyImmediate(crater);
            Object.DestroyImmediate(gas);
        }

        private static void GenerateUiShapes(string dir)
        {
            int s = 256;
            // Solid anti-aliased circle
            var circle = new Texture2D(s, s, TextureFormat.RGBA32, false);
            // Glowing ring
            var ring = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - s * 0.5f) / (s * 0.5f);
                    float dy = (y - s * 0.5f) / (s * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ca = Mathf.Clamp01((0.96f - d) * 24f);
                    circle.SetPixel(x, y, new Color(1f, 1f, 1f, ca));

                    float ra = Mathf.Clamp01(1f - Mathf.Abs(d - 0.88f) * 14f);
                    ring.SetPixel(x, y, new Color(1f, 1f, 1f, ra));
                }
            }
            circle.Apply();
            ring.Apply();
            File.WriteAllBytes(Path.Combine(dir, "ui_circle.png"), circle.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(dir, "ui_ring.png"), ring.EncodeToPNG());
            Object.DestroyImmediate(circle);
            Object.DestroyImmediate(ring);

            // Rounded glass pill card
            int pw = 512, ph = 128;
            var pill = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
            float rad = 40f;
            for (int y = 0; y < ph; y++)
            {
                for (int x = 0; x < pw; x++)
                {
                    float qx = Mathf.Max(Mathf.Abs(x - pw * 0.5f) - (pw * 0.5f - rad - 4f), 0f);
                    float qy = Mathf.Max(Mathf.Abs(y - ph * 0.5f) - (ph * 0.5f - rad - 4f), 0f);
                    float dist = Mathf.Sqrt(qx * qx + qy * qy) - rad;
                    float alpha = Mathf.Clamp01(-dist * 0.6f);
                    bool border = dist > -3.5f && dist < 0.5f;
                    Color c = border ? new Color(0.25f, 0.85f, 1f, alpha * 0.95f) : new Color(0.05f, 0.11f, 0.24f, alpha * 0.88f);
                    pill.SetPixel(x, y, c);
                }
            }
            pill.Apply();
            File.WriteAllBytes(Path.Combine(dir, "ui_pill.png"), pill.EncodeToPNG());
            Object.DestroyImmediate(pill);
        }

        private static void GenerateRobotPortrait(string path)
        {
            int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float u = (x - s * 0.5f) / (s * 0.5f);
                    float v = (y - s * 0.5f) / (s * 0.5f);
                    float r = Mathf.Sqrt(u * u + v * v);
                    if (r > 0.96f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col = Color.Lerp(new Color(0.06f, 0.14f, 0.34f, 1f), new Color(0.14f, 0.36f, 0.68f, 1f), Mathf.Clamp01(0.6f - r * 0.5f));
                    // Shoulders
                    if (v < -0.35f && Mathf.Abs(u) < 0.65f && (u * u * 1.6f + (v + 0.8f) * (v + 0.8f)) < 0.42f)
                        col = new Color(0.88f, 0.93f, 0.98f, 1f);
                    // Head dome
                    float hr = Mathf.Sqrt(u * u * 1.2f + (v - 0.10f) * (v - 0.10f) * 0.95f);
                    if (hr < 0.48f)
                    {
                        col = Color.Lerp(new Color(0.95f, 0.98f, 1f, 1f), new Color(0.72f, 0.80f, 0.90f, 1f), hr);
                        // Dark visor
                        if (Mathf.Abs(u) < 0.34f && v > -0.04f && v < 0.22f)
                        {
                            col = new Color(0.05f, 0.10f, 0.20f, 1f);
                            // Cyan glowing eyes
                            float eyeL = Vector2.Distance(new Vector2(u, v), new Vector2(-0.14f, 0.09f));
                            float eyeR = Vector2.Distance(new Vector2(u, v), new Vector2(0.14f, 0.09f));
                            if (eyeL < 0.075f || eyeR < 0.075f)
                                col = new Color(0.15f, 0.95f, 1f, 1f);
                        }
                    }
                    // Outer cyan ring
                    if (r > 0.86f)
                        col = new Color(0.1f, 0.90f, 1f, 1f);

                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateCommunityIcons(string dir)
        {
            // Clean white-on-transparent geometric emblems tinted at runtime or in scene
            DrawIcon(Path.Combine(dir, "icon_cis.png"), (u, v) =>
            {
                // Neural network / brain node web
                Vector2[] nodes =
                {
                    new Vector2(0f, 0.42f), new Vector2(-0.42f, 0.15f), new Vector2(0.42f, 0.15f),
                    new Vector2(-0.32f, -0.35f), new Vector2(0.32f, -0.35f), new Vector2(0f, 0f)
                };
                float d = 10f;
                for (int i = 0; i < nodes.Length; i++)
                {
                    d = Mathf.Min(d, Vector2.Distance(new Vector2(u, v), nodes[i]) - 0.12f);
                    for (int j = i + 1; j < nodes.Length; j++)
                        d = Mathf.Min(d, DistToSeg(new Vector2(u, v), nodes[i], nodes[j]) - 0.035f);
                }
                return d;
            });

            DrawIcon(Path.Combine(dir, "icon_cs.png"), (u, v) =>
            {
                // Code brackets </>
                float left = Mathf.Min(DistToSeg(new Vector2(u, v), new Vector2(-0.22f, 0.28f), new Vector2(-0.56f, 0f)),
                                       DistToSeg(new Vector2(u, v), new Vector2(-0.56f, 0f), new Vector2(-0.22f, -0.28f)));
                float right = Mathf.Min(DistToSeg(new Vector2(u, v), new Vector2(0.22f, 0.28f), new Vector2(0.56f, 0f)),
                                        DistToSeg(new Vector2(u, v), new Vector2(0.56f, 0f), new Vector2(0.22f, -0.28f)));
                float slash = DistToSeg(new Vector2(u, v), new Vector2(0.12f, 0.36f), new Vector2(-0.12f, -0.36f));
                return Mathf.Min(Mathf.Min(left, right), slash) - 0.06f;
            });

            DrawIcon(Path.Combine(dir, "icon_ras.png"), (u, v) =>
            {
                // Robotic Arm silhouette
                float baseBar = DistToSeg(new Vector2(u, v), new Vector2(-0.45f, -0.55f), new Vector2(0.15f, -0.55f)) - 0.08f;
                float arm1 = DistToSeg(new Vector2(u, v), new Vector2(-0.15f, -0.52f), new Vector2(-0.32f, 0.08f)) - 0.07f;
                float arm2 = DistToSeg(new Vector2(u, v), new Vector2(-0.32f, 0.08f), new Vector2(0.28f, 0.42f)) - 0.06f;
                float grip1 = DistToSeg(new Vector2(u, v), new Vector2(0.28f, 0.42f), new Vector2(0.52f, 0.52f)) - 0.04f;
                float grip2 = DistToSeg(new Vector2(u, v), new Vector2(0.28f, 0.42f), new Vector2(0.52f, 0.26f)) - 0.04f;
                float joint = Vector2.Distance(new Vector2(u, v), new Vector2(-0.32f, 0.08f)) - 0.13f;
                return Mathf.Min(Mathf.Min(baseBar, arm1), Mathf.Min(Mathf.Min(arm2, joint), Mathf.Min(grip1, grip2)));
            });

            DrawIcon(Path.Combine(dir, "icon_ias.png"), (u, v) =>
            {
                // Smart Factory / Gear silhouette
                float b1 = SdBox(new Vector2(u, v) - new Vector2(-0.1f, -0.25f), new Vector2(0.45f, 0.25f));
                float b2 = SdBox(new Vector2(u, v) - new Vector2(-0.38f, 0.15f), new Vector2(0.09f, 0.35f));
                float b3 = SdBox(new Vector2(u, v) - new Vector2(-0.14f, 0.10f), new Vector2(0.09f, 0.30f));
                float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.32f, 0.18f));
                float gear = Mathf.Abs(r - 0.22f) - 0.06f;
                return Mathf.Min(Mathf.Min(b1, b2), Mathf.Min(b3, gear));
            });

            DrawIcon(Path.Combine(dir, "icon_wie.png"), (u, v) =>
            {
                // Stylized Empowered STEM Emblem / Silhouette + Star halo
                float head = Vector2.Distance(new Vector2(u, v), new Vector2(0f, 0.28f)) - 0.18f;
                float body = SdBox(new Vector2(u, v) - new Vector2(0f, -0.24f), new Vector2(0.24f, 0.28f)) - 0.06f;
                float ring = Mathf.Abs(Vector2.Distance(new Vector2(u, v), Vector2.zero) - 0.66f) - 0.045f;
                return Mathf.Min(Mathf.Min(head, body), ring);
            });

            DrawIcon(Path.Combine(dir, "icon_sight.png"), (u, v) =>
            {
                // Humanitarian Globe with lat/lon arcs
                float r = Vector2.Distance(new Vector2(u, v), Vector2.zero);
                float outer = Mathf.Abs(r - 0.56f) - 0.055f;
                float eq = r < 0.58f ? Mathf.Abs(v) - 0.04f : 1f;
                float mer = r < 0.58f ? Mathf.Abs(Mathf.Abs(u) - 0.26f * Mathf.Cos(v * 2.2f)) - 0.04f : 1f;
                float centerMer = r < 0.58f ? Mathf.Abs(u) - 0.04f : 1f;
                return Mathf.Min(Mathf.Min(outer, eq), Mathf.Min(mer, centerMer));
            });
        }

        private static void DrawIcon(string path, System.Func<float, float, float> sdf)
        {
            int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float u = (x - s * 0.5f) / (s * 0.46f);
                    float v = (y - s * 0.5f) / (s * 0.46f);
                    float d = sdf(u, v);
                    float a = Mathf.Clamp01(0.5f - d * 28f);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(Vector2.Distance(new Vector2(u, v), Vector2.zero) - 0.90f) * 20f);
                    float finalA = Mathf.Max(a, ring * 0.7f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, finalA));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static float DistToSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float SdBox(Vector2 p, Vector2 b)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b;
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
        }
    }
}
