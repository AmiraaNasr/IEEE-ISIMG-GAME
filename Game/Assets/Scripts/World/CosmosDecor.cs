using System.Collections.Generic;
using UnityEngine;

namespace IEEE.Noosphere.World
{
    /// <summary>
    /// Fills the void around the plaza and islands: ringed gas giants, rocky worlds, spiral galaxies, nebulae,
    /// star flares, golden constellation webs, a rainbow cosmic ribbon, drifting asteroids, and a small planet
    /// with moons hovering over each plaza planter. Everything is generated at runtime (no extra art files),
    /// play mode only: textures are not assets and must never be baked into the saved scene.
    /// </summary>
    public static class CosmosDecor
    {
        private const string RootName = "CosmosDecor";
        private const int IgnoreRaycastLayer = 2;

        private static Shader _spriteShader;
        private static Material _planetTemplate;
        private static System.Random _rng;

        public static void Build()
        {
            if (!Application.isPlaying) return;
            if (GameObject.Find(RootName) != null) return;

            _spriteShader = Shader.Find("Sprites/Default");
            var sky = GameObject.Find("SkyPlanet_Right");
            if (sky != null && sky.TryGetComponent<Renderer>(out var skyR)) _planetTemplate = skyR.sharedMaterial;
            if (_planetTemplate == null)
            {
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit != null) _planetTemplate = new Material(lit);
            }
            if (_spriteShader == null || _planetTemplate == null) return;

            _rng = new System.Random(14); // TSYP 14: same sky every run
            var root = new GameObject(RootName).transform;

            BuildHeroPlanets(root);
            BuildGalaxies(root);
            BuildNebulae(root);
            BuildFlares(root);
            BuildConstellations(root);
            BuildAsteroids(root);
            BuildPlanterWorlds(root);
        }

        // ------------------------------------------------------------------ helpers
        private static float R(float a, float b) { return a + (float)_rng.NextDouble() * (b - a); }

        private static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        private static float Hash01(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        private static float Fbm(float x, float y, int octaves)
        {
            float amp = 0.5f, freq = 1f, sum = 0f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * Mathf.PerlinNoise(x * freq, y * freq);
                norm += amp;
                freq *= 2f; amp *= 0.5f;
            }
            return sum / norm;
        }

        private static Texture2D MakeTex(int w, int h, Color32[] px, bool mips, TextureWrapMode wrap)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mips) { wrapMode = wrap, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            t.SetPixels32(px);
            t.Apply(mips, true);
            return t;
        }

        // ------------------------------------------------------------------ textures
        private static Texture2D GasTexture(int seed, Color[] pal)
        {
            const int w = 256, h = 128;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float th = (x + 0.5f) / w * Mathf.PI * 2f;
                    float cx = Mathf.Cos(th), sy = Mathf.Sin(th);
                    float warp = Fbm(cx * 1.6f + seed * 7.1f + 50f, sy * 1.6f + v * 5f + 50f, 3) - 0.4f;
                    float band = v * pal.Length * 1.6f + warp * 2.2f;
                    float fl = Mathf.Floor(band);
                    int i = ((int)fl % pal.Length + pal.Length) % pal.Length;
                    int j = (i + 1) % pal.Length;
                    Color c = Color.Lerp(pal[i], pal[j], Mathf.SmoothStep(0f, 1f, band - fl));
                    float shade = 0.88f + 0.24f * Fbm(cx * 4f + seed * 3.3f + 80f, sy * 4f + v * 18f + 80f, 3);
                    c *= shade; c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            return MakeTex(w, h, px, true, TextureWrapMode.Repeat);
        }

        private static Texture2D RockyTexture(int seed, Color deep, Color shallow, Color land, Color high, Color ice, float sea, bool poles, float craters)
        {
            const int w = 256, h = 128;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float th = (x + 0.5f) / w * Mathf.PI * 2f;
                    float cx = Mathf.Cos(th), sy = Mathf.Sin(th);
                    float hgt = Fbm(cx * 1.8f + seed * 5.7f + 30f, sy * 1.8f + v * 3.2f + 30f, 5);
                    Color c = hgt < sea
                        ? Color.Lerp(deep, shallow, sea > 0f ? hgt / sea : 1f)
                        : Color.Lerp(land, high, Mathf.Clamp01((hgt - sea) / Mathf.Max(0.01f, 1f - sea) * 1.8f));
                    if (craters > 0f)
                    {
                        float cr = Fbm(cx * 7f + seed + 10f, sy * 7f + v * 14f + 10f, 3);
                        c *= 1f - craters * Mathf.SmoothStep(0.55f, 0.75f, cr);
                    }
                    if (poles)
                    {
                        float pole = Mathf.Abs(v - 0.5f) * 2f;
                        c = Color.Lerp(c, ice, Mathf.SmoothStep(0.86f, 0.95f, pole));
                    }
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            return MakeTex(w, h, px, true, TextureWrapMode.Repeat);
        }

        private static Texture2D RingTexture(int seed, Color a, Color b)
        {
            const int w = 256, h = 2;
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float n = Mathf.PerlinNoise(u * 38f + seed, 3.3f);
                float bands = 0.5f + 0.5f * Mathf.Sin(u * 70f + n * 5f);
                float alpha = Mathf.Lerp(0.25f, 0.95f, bands * 0.6f + n * 0.4f);
                alpha *= 1f - 0.92f * Mathf.Exp(-Mathf.Pow((u - 0.58f) / 0.025f, 2f)); // Cassini-style gap
                alpha *= Mathf.SmoothStep(0f, 0.06f, u) * Mathf.SmoothStep(1f, 0.9f, u);
                Color c = Color.Lerp(a, b, n); c.a = alpha;
                for (int y = 0; y < h; y++) px[y * w + x] = c;
            }
            return MakeTex(w, h, px, false, TextureWrapMode.Clamp);
        }

        private static Texture2D GalaxyTexture(int seed, Color inner, Color outer, Color arm2, int arms, float twist, float sharp)
        {
            const int size = 384;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f, ny = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r >= 1f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    float th = Mathf.Atan2(ny, nx);
                    float spiral = Mathf.Cos(arms * (th - twist * Mathf.Log(r + 0.08f)));
                    float dens = Mathf.Pow(Mathf.Clamp01(0.5f + 0.5f * spiral), sharp);
                    float n = Fbm(nx * 4f + seed * 9f + 40f, ny * 4f + 40f, 4);
                    float falloff = Mathf.Exp(-r * 2.4f);
                    float core = Mathf.Exp(-r * r * 26f);
                    float a = Mathf.Clamp01(dens * falloff * (0.5f + n) * 1.6f + core * 1.3f);
                    Color col = Color.Lerp(Color.Lerp(outer, arm2, n), inner, Mathf.Clamp01(1f - r * 1.2f));
                    col = Color.Lerp(col, Color.white, Mathf.Clamp01(core * 1.2f));
                    a *= Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.8f, 1f, r));
                    if (Hash01(x, y, seed) < 0.0035f * (1f - r * 0.5f)) { col = Color.white; a = 1f; }
                    col.a = a;
                    px[y * size + x] = col;
                }
            return MakeTex(size, size, px, true, TextureWrapMode.Clamp);
        }

        private static Texture2D NebulaTexture(int seed, Color a, Color b)
        {
            const int size = 192;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f, ny = (y + 0.5f) / size * 2f - 1f;
                    float r2 = nx * nx + ny * ny;
                    float v = Fbm(nx * 2.6f + seed * 4f + 20f, ny * 2.6f + 20f, 5);
                    float al = Mathf.Clamp01((v - 0.34f) * 2.4f) * Mathf.Pow(Mathf.Clamp01(1f - r2), 2f) * 0.55f;
                    Color c = Color.Lerp(a, b, Fbm(nx * 2f + seed + 70f, ny * 2f + 70f, 3));
                    c.a = al;
                    px[y * size + x] = c;
                }
            return MakeTex(size, size, px, true, TextureWrapMode.Clamp);
        }

        private static Texture2D FlareTexture()
        {
            const int size = 128;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f, ny = (y + 0.5f) / size * 2f - 1f;
                    float core = Mathf.Exp(-(nx * nx + ny * ny) * 90f);
                    float sh = Mathf.Exp(-Mathf.Abs(ny) * 60f) * Mathf.Exp(-Mathf.Abs(nx) * 3.2f);
                    float sv = Mathf.Exp(-Mathf.Abs(nx) * 60f) * Mathf.Exp(-Mathf.Abs(ny) * 3.2f);
                    float a = Mathf.Clamp01(core * 1.4f + 0.85f * (sh + sv));
                    a *= Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.85f, 1f, Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny))));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            return MakeTex(size, size, px, true, TextureWrapMode.Clamp);
        }

        // ------------------------------------------------------------------ materials / meshes
        private static Material PlanetMaterial(Texture2D tex, float emission)
        {
            var m = new Material(_planetTemplate);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(emission, emission, emission));
            }
            return m;
        }

        private static Material SpriteMaterial(Texture2D tex, Color tint)
        {
            var m = new Material(_spriteShader) { mainTexture = tex };
            m.color = tint;
            return m;
        }

        private static Mesh _ringMesh;
        /// <summary>Flat annulus in XZ, planet radius = 0.5 units; u = radial fraction (inner 0 -> outer 1).</summary>
        private static Mesh RingMesh(float inner, float outer)
        {
            if (_ringMesh != null) return _ringMesh;
            const int seg = 72;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(d * inner); uv.Add(new Vector2(0f, 0f));
                v.Add(d * outer); uv.Add(new Vector2(1f, 1f));
            }
            for (int i = 0; i < seg; i++)
            {
                int k = i * 2;
                tri.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
            }
            _ringMesh = new Mesh { name = "CosmosRing" };
            _ringMesh.SetVertices(v); _ringMesh.SetUVs(0, uv); _ringMesh.SetTriangles(tri, 0);
            _ringMesh.RecalculateBounds();
            return _ringMesh;
        }

        /// <summary>A planet system: parent (position + axial tilt) with a spinning body and an optional tilted ring.</summary>
        private static Transform MakePlanet(Transform root, string name, Vector3 pos, float diameter, Material mat, float spin, Texture2D ringTex = null, float ringTilt = 22f)
        {
            var sys = new GameObject(name).transform;
            sys.SetParent(root, false);
            sys.position = pos;
            sys.rotation = Quaternion.Euler(0f, R(0f, 360f), R(-18f, 18f));

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(sys, false);
            body.transform.localScale = Vector3.one * diameter;
            var br = body.GetComponent<Renderer>();
            br.sharedMaterial = mat;
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            br.receiveShadows = false;
            body.AddComponent<CosmicMotion>().spinDegPerSec = spin;

            if (ringTex != null)
            {
                var ring = new GameObject("Ring", typeof(MeshFilter), typeof(MeshRenderer));
                ring.transform.SetParent(sys, false);
                ring.transform.localRotation = Quaternion.Euler(ringTilt, 0f, 0f);
                ring.transform.localScale = Vector3.one * diameter;
                ring.GetComponent<MeshFilter>().sharedMesh = RingMesh(0.78f, 1.38f);
                var rr = ring.GetComponent<MeshRenderer>();
                rr.sharedMaterial = SpriteMaterial(ringTex, Color.white);
                rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rr.receiveShadows = false;
            }
            SetLayer(sys.gameObject, IgnoreRaycastLayer);
            return sys;
        }

        private static GameObject MakeSprite(Transform root, string name, Texture2D tex, Vector3 pos, float size, Color tint, Quaternion rot, bool faceCamera)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = new Vector3(size, size, 1f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = SpriteMaterial(tex, tint);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (faceCamera) go.AddComponent<CosmicMotion>().faceCamera = true;
            go.layer = IgnoreRaycastLayer;
            return go;
        }

        // ------------------------------------------------------------------ scene pieces
        private static void BuildHeroPlanets(Transform root)
        {
            var cream = new[] { new Color(0.93f, 0.85f, 0.68f), new Color(0.80f, 0.62f, 0.42f), new Color(0.95f, 0.90f, 0.78f), new Color(0.70f, 0.50f, 0.35f) };
            var violet = new[] { new Color(0.55f, 0.40f, 0.80f), new Color(0.78f, 0.65f, 0.95f), new Color(0.38f, 0.30f, 0.65f), new Color(0.85f, 0.80f, 1f) };
            var orange = new[] { new Color(0.95f, 0.55f, 0.20f), new Color(0.99f, 0.78f, 0.45f), new Color(0.75f, 0.35f, 0.15f) };
            var azure = new[] { new Color(0.30f, 0.50f, 0.85f), new Color(0.55f, 0.75f, 0.95f), new Color(0.20f, 0.35f, 0.70f), new Color(0.80f, 0.90f, 1f) };

            var ringCream = RingTexture(1, new Color(0.95f, 0.88f, 0.72f), new Color(0.78f, 0.62f, 0.45f));
            var ringIce = RingTexture(2, new Color(0.85f, 0.93f, 1f), new Color(0.6f, 0.75f, 0.95f));
            var ringGold = RingTexture(3, new Color(1f, 0.85f, 0.55f), new Color(0.9f, 0.6f, 0.3f));

            // north (what you see from the spawn, past the stairs and the Core)
            MakePlanet(root, "GasGiant_Ringed", new Vector3(-85f, 58f, 215f), 44f, PlanetMaterial(GasTexture(1, cream), 0.30f), 1.2f, ringCream, 24f);
            MakePlanet(root, "Planet_Orange_Ringed", new Vector3(120f, 40f, 175f), 14f, PlanetMaterial(GasTexture(2, orange), 0.35f), 4f, ringGold, 30f);
            MakePlanet(root, "Planet_Ocean", new Vector3(60f, 80f, 245f), 26f,
                PlanetMaterial(RockyTexture(3, new Color(0.05f, 0.15f, 0.45f), new Color(0.15f, 0.50f, 0.75f), new Color(0.20f, 0.60f, 0.30f), new Color(0.75f, 0.70f, 0.55f), Color.white, 0.50f, true, 0f), 0.30f), 2.5f);
            MakePlanet(root, "Moon_Crater_N", new Vector3(-150f, 25f, 130f), 16f,
                PlanetMaterial(RockyTexture(4, Color.gray, Color.gray, new Color(0.42f, 0.42f, 0.46f), new Color(0.78f, 0.78f, 0.82f), Color.white, 0f, false, 0.6f), 0.25f), 1.5f);
            MakePlanet(root, "Planet_Azure", new Vector3(-10f, 120f, 300f), 38f, PlanetMaterial(GasTexture(5, azure), 0.30f), 1.8f, ringIce, 18f);

            // east / west / south, so turning around is never an empty sky either
            MakePlanet(root, "Planet_Lava", new Vector3(150f, 70f, 60f), 18f,
                PlanetMaterial(RockyTexture(6, new Color(0.60f, 0.12f, 0.03f), new Color(0.95f, 0.38f, 0.05f), new Color(0.12f, 0.08f, 0.07f), new Color(0.32f, 0.22f, 0.20f), new Color(0.6f, 0.3f, 0.2f), 0.40f, false, 0f), 0.55f), 3f);
            MakePlanet(root, "Planet_Ice", new Vector3(-160f, 60f, -20f), 20f,
                PlanetMaterial(RockyTexture(7, new Color(0.5f, 0.7f, 0.9f), new Color(0.8f, 0.92f, 1f), new Color(0.88f, 0.94f, 1f), Color.white, Color.white, 0.35f, true, 0f), 0.35f), 2f);
            MakePlanet(root, "Planet_Violet_Ringed", new Vector3(30f, 55f, -190f), 34f, PlanetMaterial(GasTexture(8, violet), 0.30f), 1.4f, ringIce, 26f);
            MakePlanet(root, "Moon_Crater_S", new Vector3(-70f, 35f, -170f), 12f,
                PlanetMaterial(RockyTexture(9, Color.gray, Color.gray, new Color(0.50f, 0.46f, 0.42f), new Color(0.85f, 0.80f, 0.74f), Color.white, 0f, false, 0.55f), 0.25f), 1.2f);
        }

        private static void BuildGalaxies(Transform root)
        {
            Vector3 center = new Vector3(0f, 10f, 0f);
            // purple/teal tilted spiral, blue face-on swirl, gold-and-blue web, plus two small ones
            var defs = new[]
            {
                new { pos = new Vector3(-40f, 110f, 280f), size = 150f, tilt = 62f, seed = 1, inner = new Color(0.85f, 0.80f, 1f), outer = new Color(0.40f, 0.70f, 0.90f), arm = new Color(0.60f, 0.40f, 0.90f), arms = 2, twist = 2.2f, sharp = 2.2f },
                new { pos = new Vector3(170f, 90f, 150f), size = 130f, tilt = 8f, seed = 2, inner = new Color(0.85f, 0.92f, 1f), outer = new Color(0.12f, 0.30f, 0.80f), arm = new Color(0.30f, 0.55f, 1f), arms = 2, twist = 1.6f, sharp = 1.6f },
                new { pos = new Vector3(-190f, 85f, 70f), size = 150f, tilt = 25f, seed = 3, inner = new Color(1f, 0.88f, 0.60f), outer = new Color(0.20f, 0.40f, 0.70f), arm = new Color(0.55f, 0.65f, 0.80f), arms = 3, twist = 1.9f, sharp = 2.6f },
                new { pos = new Vector3(60f, 30f, -250f), size = 100f, tilt = 55f, seed = 4, inner = new Color(0.9f, 0.95f, 1f), outer = new Color(0.30f, 0.65f, 0.85f), arm = new Color(0.45f, 0.40f, 0.85f), arms = 2, twist = 2.4f, sharp = 2f },
                new { pos = new Vector3(0f, 45f, 310f), size = 120f, tilt = 40f, seed = 5, inner = new Color(1f, 0.92f, 0.70f), outer = new Color(0.55f, 0.30f, 0.70f), arm = new Color(0.85f, 0.55f, 0.60f), arms = 2, twist = 2f, sharp = 2.4f },
            };
            foreach (var d in defs)
            {
                var tex = GalaxyTexture(d.seed, d.inner, d.outer, d.arm, d.arms, d.twist, d.sharp);
                // face the plaza, then lean the disc over like the cross-stitch galaxy
                Quaternion face = Quaternion.LookRotation(center - d.pos, Vector3.up) * Quaternion.Euler(0f, 0f, R(0f, 360f));
                Quaternion lean = face * Quaternion.Euler(d.tilt, 0f, 0f);
                var g = MakeSprite(root, "Galaxy_" + d.seed, tex, d.pos, d.size, Color.white, lean, false);
                g.AddComponent<CosmicMotion>().spinDegPerSec = 0f;
            }
        }

        private static void BuildNebulae(Transform root)
        {
            Color[,] tints =
            {
                { new Color(0.45f, 0.25f, 0.85f), new Color(0.20f, 0.45f, 0.95f) },
                { new Color(0.15f, 0.65f, 0.75f), new Color(0.30f, 0.30f, 0.85f) },
                { new Color(0.85f, 0.30f, 0.55f), new Color(0.45f, 0.25f, 0.85f) },
                { new Color(0.95f, 0.65f, 0.30f), new Color(0.75f, 0.30f, 0.45f) },
            };
            Vector3 center = new Vector3(0f, 10f, 0f);
            for (int i = 0; i < 9; i++)
            {
                var tex = NebulaTexture(i + 1, tints[i % 4, 0], tints[i % 4, 1]);
                float ang = R(0f, 360f) * Mathf.Deg2Rad, rad = R(190f, 300f);
                Vector3 pos = new Vector3(Mathf.Sin(ang) * rad, R(10f, 95f), Mathf.Cos(ang) * rad);
                Quaternion rot = Quaternion.LookRotation(center - pos, Vector3.up) * Quaternion.Euler(0f, 0f, R(0f, 360f));
                MakeSprite(root, "Nebula_" + i, tex, pos, R(100f, 190f), Color.white, rot, false);
            }
        }

        private static void BuildFlares(Transform root)
        {
            var tex = FlareTexture();
            Color[] cols = { new Color(0.7f, 0.85f, 1f), Color.white, new Color(1f, 0.92f, 0.7f), new Color(0.8f, 0.7f, 1f) };
            for (int i = 0; i < 16; i++)
            {
                float ang = R(0f, 360f) * Mathf.Deg2Rad, rad = R(150f, 300f);
                Vector3 pos = new Vector3(Mathf.Sin(ang) * rad, R(15f, 130f), Mathf.Cos(ang) * rad);
                MakeSprite(root, "StarFlare_" + i, tex, pos, R(8f, 24f), cols[i % cols.Length], Quaternion.identity, true);
            }
        }

        private static void BuildConstellations(Transform root)
        {
            var flare = FlareTexture();
            var lineMat = new Material(_spriteShader) { color = new Color(1f, 0.82f, 0.45f, 0.75f) };
            Vector3[] centers = { new Vector3(-120f, 70f, 170f), new Vector3(130f, 85f, 215f), new Vector3(-30f, 60f, -230f) };
            for (int c = 0; c < centers.Length; c++)
            {
                int n = 9;
                var pts = new Vector3[n];
                Vector3 p = centers[c];
                for (int i = 0; i < n; i++)
                {
                    pts[i] = p;
                    p += new Vector3(R(-14f, 14f), R(-9f, 9f), R(-14f, 14f));
                    MakeSprite(root, $"ConstellationStar_{c}_{i}", flare, pts[i], R(5f, 11f), new Color(1f, 0.88f, 0.55f), Quaternion.identity, true);
                }
                var go = new GameObject("ConstellationLines_" + c);
                go.transform.SetParent(root, false);
                go.layer = IgnoreRaycastLayer;
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = lineMat;
                lr.positionCount = n;
                lr.SetPositions(pts);
                lr.useWorldSpace = true;
                lr.widthMultiplier = 0.35f;
                lr.numCapVertices = 2;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
            }
        }

        private static void BuildAsteroids(Transform root)
        {
            var tex = RockyTexture(11, Color.gray, Color.gray, new Color(0.34f, 0.31f, 0.30f), new Color(0.65f, 0.60f, 0.56f), Color.white, 0f, false, 0.5f);
            var mat = PlanetMaterial(tex, 0.18f);
            for (int i = 0; i < 48; i++)
            {
                // Above or below the walkways (bridges and decks sit at y ~ 0), outside the plaza itself
                float ang = R(0f, 360f) * Mathf.Deg2Rad, rad = R(58f, 125f);
                float y = _rng.NextDouble() < 0.5 ? R(-26f, -10f) : R(15f, 42f);
                var a = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                a.name = "Asteroid_" + i;
                Object.Destroy(a.GetComponent<Collider>());
                a.transform.SetParent(root, false);
                a.transform.position = new Vector3(Mathf.Sin(ang) * rad, y, Mathf.Cos(ang) * rad - 2f);
                float s = R(0.6f, 3.6f);
                a.transform.localScale = new Vector3(s, s * R(0.6f, 0.9f), s * R(0.8f, 1.2f));
                a.transform.rotation = Random.rotation;
                var r = a.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var m = a.AddComponent<CosmicMotion>();
                m.tumbleDegPerSec = new Vector3(R(-8f, 8f), R(-8f, 8f), R(-8f, 8f));
                m.bobAmplitude = R(0.2f, 0.9f); m.bobSpeed = R(0.3f, 0.8f);
                a.layer = IgnoreRaycastLayer;
            }
        }

        private static void BuildPlanterWorlds(Transform root)
        {
            var palettes = new[]
            {
                new[] { new Color(0.55f, 0.40f, 0.80f), new Color(0.78f, 0.65f, 0.95f), new Color(0.38f, 0.30f, 0.65f) },
                new[] { new Color(0.30f, 0.50f, 0.85f), new Color(0.55f, 0.75f, 0.95f), new Color(0.20f, 0.35f, 0.70f) },
                new[] { new Color(0.95f, 0.55f, 0.20f), new Color(0.99f, 0.78f, 0.45f), new Color(0.75f, 0.35f, 0.15f) },
                new[] { new Color(0.20f, 0.70f, 0.60f), new Color(0.60f, 0.92f, 0.80f), new Color(0.10f, 0.45f, 0.45f) },
            };
            var moonMat = PlanetMaterial(RockyTexture(12, Color.gray, Color.gray, new Color(0.5f, 0.5f, 0.55f), new Color(0.85f, 0.85f, 0.9f), Color.white, 0f, false, 0.5f), 0.3f);
            var ringTex = RingTexture(4, new Color(0.9f, 0.95f, 1f), new Color(0.7f, 0.6f, 1f));

            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("PlazaPlanter_")) continue;
                Bounds? b = null;
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name.StartsWith("PlanterCurb")) { b = r.bounds; break; }
                if (b == null) continue;

                Vector3 pos = new Vector3(b.Value.center.x, b.Value.max.y + 2.5f, b.Value.center.z);
                var tex = GasTexture(20 + n, palettes[n % palettes.Length]);
                var sys = MakePlanet(root, "PlanterWorld_" + n, pos, 1.5f, PlanetMaterial(tex, 0.35f), 22f, n % 2 == 0 ? ringTex : null, 24f);
                var bob = sys.gameObject.AddComponent<CosmicMotion>();
                bob.bobAmplitude = 0.18f; bob.bobSpeed = 0.8f;

                for (int m = 0; m < 2; m++)
                {
                    var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    moon.name = $"PlanterMoon_{n}_{m}";
                    Object.Destroy(moon.GetComponent<Collider>());
                    moon.transform.SetParent(root, false);
                    moon.transform.localScale = Vector3.one * (0.26f - m * 0.07f);
                    var mr = moon.GetComponent<Renderer>();
                    mr.sharedMaterial = moonMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var cm = moon.AddComponent<CosmicMotion>();
                    cm.orbitAround = sys;
                    cm.orbitRadius = 1.35f + m * 0.55f;
                    cm.orbitSpeedDeg = 38f - m * 14f;
                    cm.orbitPhaseDeg = m * 150f + n * 40f;
                    cm.orbitHeight = m == 0 ? 0.15f : -0.2f;
                    moon.layer = IgnoreRaycastLayer;
                }
                n++;
            }
        }
    }
}
