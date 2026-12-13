using System;
using System.Collections.Generic;
using UnityEngine;

namespace IEEE.Noosphere.World
{
    /// <summary>
    /// Single source of truth for the hub layout (stairs, Knowledge Core terrace, globe height) and for
    /// walkable/solid colliders. Runs at game start AND at the end of the editor scene build, so fixes
    /// apply to an already-built scene without a rebuild. Every step sets absolute values: idempotent.
    /// </summary>
    public static class NoosphereWorldLayout
    {
        // Core name-plate (core-local): in front of the orbit rings (r 5.8) and below the globe
        // (bottom at local y ~2.15), so text never overlaps the bright sphere or the rings.
        private const float PlateZ = -7.0f;
        private const float PlateCenterY = 2.6f;
        private static readonly Vector2 PlateSize = new Vector2(5.8f, 3.0f);
        private const float PlateLogoWidth = 4.6f;

        public const float TerraceZ = 31.0f;                  // terrace center (world z)
        public const float TerraceY = 1.60f;                  // terrace walking height
        public const float TerraceScale = 0.75f;              // IslandPlatform deck radius 14.5 -> ~10.9 m
        public const float CoreCenterZ = TerraceZ + 1.5f;     // Knowledge Core base (world z)
        public const float CoreSphereDrop = 4.0f;             // globe lowered so it is visible without looking up
        public const float CoreSphereLocalY = 10.8f - CoreSphereDrop;
        public const float StairRun = 12.0f;
        public const float StairRise = TerraceY;

        public static float TerraceFrontZ => TerraceZ - 14.5f * TerraceScale * 0.98f;
        public static float StairCenterZ => TerraceFrontZ + 0.2f - StairRun * 0.5f;
        public static Vector3 CoreSphereWorld => new Vector3(0f, TerraceY + CoreSphereLocalY, CoreCenterZ);

        // Rotation Unity puts on the root of every Blender FBX in this project (scene file: x = -0.7071, w = 0.7071)
        private static readonly Quaternion FbxAxisConversion = Quaternion.Euler(-90f, 0f, 0f);

        private static readonly string[] SolidSkipTokens = { "Ring", "Arch", "Orbit", "Halo", "Glow", "Beam", "Torus", "Curtain", "Header", "Particle", "Shrub" };

        public static void Apply(KnowledgeCoreController core, Transform attractLookTarget)
        {
            ApplyStairs();
            ApplyTerraceAndCore(core);
            if (attractLookTarget != null) attractLookTarget.position = new Vector3(0f, 6.2f, 19.0f);
            ApplyWelcomePavilion();
            ApplyWalkableSurfaces();
            ApplySolidProps();
            ApplyIslandLayout();
            ApplyIslandZonesAndTint();
            ApplyKioskFacing();
            ApplyKioskLogos();
            ApplyCommunityRecolor();
            ApplyPortalLogos();
            ApplyPortalDoorArches();
            ApplyPlazaPlanters();
            ApplyCosmicIslands();
            CosmosDecor.Build();
            ApplyHudBranchCard();
            ApplySignSorting();
        }

        // ---------------------------------------------------------------- plaza planters -> cosmic pedestals
        // PlanterBed.fbx: curb cylinder r 3.6, h 0.65 (scaled to ~0.5-0.55 m: above stepOffset 0.45, so the
        // player must jump onto it). The old CapsuleCollider lay on its side under the FBX axis conversion and
        // let the player clip into the curb.
        private static Texture2D _sparkleTex;
        private static Material _sparkleMat;
        private static readonly Color CosmicDeck = new Color(0.035f, 0.05f, 0.14f);

        private static void ApplyPlazaPlanters()
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name.StartsWith("PlanterShrub_")) { t.gameObject.SetActive(false); continue; }
                if (!t.name.StartsWith("PlazaPlanter_")) continue;

                foreach (var cap in t.GetComponents<CapsuleCollider>())
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(cap);
                    else UnityEngine.Object.DestroyImmediate(cap);
                }

                MeshRenderer curb = null;
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name.StartsWith("PlanterCurb")) { curb = r; break; }
                if (curb == null) continue;

                var mf = curb.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var mc = GetOrAdd<MeshCollider>(curb.gameObject);
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = true;
                }

                // Deep-space deck instead of the plain white top. Own copy only: the curb shares the global
                // white material with half the plaza (edit-mode sharedMaterials would repaint all of it).
                Material[] mats;
                if (Application.isPlaying) mats = curb.materials;
                else
                {
                    mats = curb.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != null && !mats[i].name.EndsWith("_CosmicDeck"))
                            mats[i] = new Material(mats[i]) { name = mats[i].name + "_CosmicDeck" };
                    curb.sharedMaterials = mats;
                }
                foreach (var m in mats)
                {
                    if (m == null) continue;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", CosmicDeck);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.85f);
                    if (m.HasProperty("_EmissionColor"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", new Color(0.05f, 0.09f, 0.28f));
                    }
                }

                Bounds b = curb.bounds;
                EnsureSparkles(t, "PlanterSparkles", new Vector3(b.center.x, b.max.y + 0.05f, b.center.z), Mathf.Min(b.extents.x, b.extents.z) * 0.9f);
            }
        }

        /// <summary>
        /// Universe look for the community islands: a star swirl over each deck, glowing WIE helix beads,
        /// and every square lit-quad particle (starfield, ambient motes) redrawn as a soft round star.
        /// </summary>
        private static void ApplyCosmicIslands()
        {
            foreach (var go in FindAllByNamePrefix("Destination_"))
            {
                Vector3 c = go.transform.position;
                EnsureSparkles(go.transform, "IslandSparkles", new Vector3(c.x, c.y + 0.12f, c.z), IslandDeckRadius * 0.85f);
            }

            // WIE helix beads: matte spheres -> glowing beads in the official purple
            var wie = GameObject.Find("Destination_WIE");
            if (wie != null)
            {
                Color accent = AccentFor("WIE");
                Material bead = null;
                foreach (var r in wie.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!r.name.StartsWith("WIE_Helix_")) continue;
                    if (bead == null)
                    {
                        bead = new Material(r.sharedMaterial) { name = "WIE_HelixBead" };
                        if (bead.HasProperty("_BaseColor")) bead.SetColor("_BaseColor", Color.Lerp(accent, Color.white, 0.25f));
                        if (bead.HasProperty("_EmissionColor"))
                        {
                            bead.EnableKeyword("_EMISSION");
                            bead.SetColor("_EmissionColor", accent * 3.2f);
                        }
                    }
                    r.sharedMaterial = bead;
                    r.transform.localScale = Vector3.one * 0.7f;
                }
            }

            var star = GetSparkleMaterial();
            if (star == null) return;
            foreach (var pr in UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var m = pr.sharedMaterial;
                if (m != null && m.name.StartsWith("Mat_CyanGlow")) pr.sharedMaterial = star;
            }
        }

        /// <summary>Twinkling star motes swirling slowly up from the pedestal: a small galaxy on each deck.</summary>
        private static void EnsureSparkles(Transform parent, string name, Vector3 worldPos, float radius)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(worldPos, Quaternion.identity);
            go.transform.localScale = new Vector3(
                1f / Mathf.Max(0.001f, parent.lossyScale.x), 1f / Mathf.Max(0.001f, parent.lossyScale.y), 1f / Mathf.Max(0.001f, parent.lossyScale.z));

            var ps = GetOrAdd<ParticleSystem>(go);
            bool wasPlaying = ps.isPlaying;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.duration = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f); // circle shape emits outward: keep drift on the deck
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.92f, 1f), new Color(0.78f, 0.55f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 160;
            main.playOnAwake = true;

            var em = ps.emission;
            em.rateOverTime = 30f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f); // emit upward from the deck plane

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0.35f);       // slow galaxy swirl
            vel.radial = new ParticleSystem.MinMaxCurve(-0.08f);
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(0.25f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);

            // Twinkle: fade in, flicker, fade out
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.35f, 0.4f),
                        new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0.5f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.3f), new Keyframe(0.2f, 1f), new Keyframe(0.5f, 0.55f), new Keyframe(0.7f, 1.1f), new Keyframe(1f, 0f)));

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = GetSparkleMaterial();
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;

            if (Application.isPlaying || wasPlaying) ps.Play();
        }

        /// <summary>Soft round star sprite on Sprites/Default (always included in builds per GraphicsSettings).</summary>
        private static Material GetSparkleMaterial()
        {
            if (_sparkleMat != null) return _sparkleMat;
            if (_sparkleTex == null)
            {
                const int N = 64;
                _sparkleTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "SparkleDot", wrapMode = TextureWrapMode.Clamp };
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float core = Mathf.Clamp01(1f - d);
                        core = core * core * core;                                   // soft glow falloff
                        float cross = Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(dx), Mathf.Abs(dy)) * 14f) * Mathf.Clamp01(1f - d); // 4-point star glint
                        px[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(core + cross * 0.6f));
                    }
                _sparkleTex.SetPixels(px);
                _sparkleTex.Apply();
            }
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;
            _sparkleMat = new Material(shader) { name = "SparkleParticle", mainTexture = _sparkleTex };
            return _sparkleMat;
        }

        // ---------------------------------------------------------------- HUD branch card
        // The official logo was drawn 200 x 54 px: its "IEEE Student Branch" line was ~7 px tall. Stack it:
        // large logo on top, founding date as one line below.
        private static void ApplyHudBranchCard()
        {
            RectTransform card = null;
            foreach (var rt in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (rt.name == "TopRightBranchCard") { card = rt; break; }
            if (card == null) return;

            card.sizeDelta = new Vector2(440f, 168f);
            card.anchoredPosition = new Vector2(720f, 432f);

            foreach (Transform child in card)
            {
                var crt = (RectTransform)child;
                if (child.name == "OfficialLogo")
                {
                    crt.anchoredPosition = new Vector2(0f, 26f);
                    crt.sizeDelta = new Vector2(408f, 106f);
                }
                else if (child.name == "Divider")
                {
                    crt.anchoredPosition = new Vector2(0f, -32f);
                    crt.sizeDelta = new Vector2(380f, 2f);
                }
                else if (child.GetComponent<TMPro.TMP_Text>() is TMPro.TMP_Text tmp)
                {
                    tmp.text = "Established: <color=#FFFFFF>Dec. 23, 2023</color>";
                    tmp.alignment = TMPro.TextAlignmentOptions.Center;
                    tmp.fontSize = 20f;
                    crt.anchoredPosition = new Vector2(0f, -56f);
                    crt.sizeDelta = new Vector2(400f, 34f);
                }
            }
        }

        // ---------------------------------------------------------------- portal arches
        // CommunityPortal.fbx (Blender script): full torus rings in the portal plane whose lower half
        // crossed the emblem. Replace each with its upper half so the gate reads as a door arch resting on
        // the pillars (pillar tops at y 4.7, x +-2.45).
        private struct ArchSpec { public string name; public float R, r; public bool legs; }
        private static readonly ArchSpec[] PortalArches =
        {
            new ArchSpec { name = "PortalArchFrame", R = 2.45f, r = 0.34f },
            // Glow continues straight down the pillars' inner faces (x +-2.14) to the dais: a full colored door frame
            new ArchSpec { name = "PortalArchGlow",  R = 2.14f, r = 0.14f, legs = true },
        };
        private const float PortalDaisTopY = 0.48f;
        private static readonly Dictionary<string, Mesh> ArchMeshCache = new Dictionary<string, Mesh>();

        private static void ApplyPortalDoorArches()
        {
            foreach (var id in new[] { "CIS", "CS", "RAS", "IAS", "WIE", "SIGHT" })
            {
                var portal = GameObject.Find("Portal_" + id);
                if (portal == null) continue;
                var pt = portal.transform;

                foreach (var spec in PortalArches)
                {
                    MeshRenderer src = null;
                    foreach (var r in portal.GetComponentsInChildren<MeshRenderer>(true))
                        if (r.name == spec.name) { src = r; break; }
                    if (src == null) continue;

                    string halfName = spec.name + "_Upper";
                    var half = pt.Find(halfName);
                    if (half == null)
                    {
                        half = new GameObject(halfName, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                        half.SetParent(pt, false);
                    }
                    // Full torus is symmetric: its bounds center is the ring center
                    if (src.enabled) half.localPosition = pt.InverseTransformPoint(src.bounds.center);
                    half.localRotation = Quaternion.identity;
                    half.localScale = Vector3.one;

                    var hr = half.GetComponent<MeshRenderer>();
                    hr.sharedMaterials = src.sharedMaterials;
                    hr.shadowCastingMode = src.shadowCastingMode;
                    hr.receiveShadows = src.receiveShadows;
                    half.GetComponent<MeshFilter>().sharedMesh = GetArchMesh(spec.R, spec.r);
                    src.enabled = false;

                    if (!spec.legs) continue;
                    float legLen = half.localPosition.y - PortalDaisTopY;
                    if (legLen <= 0.1f) continue;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        string legName = spec.name + (side < 0 ? "_LegL" : "_LegR");
                        var leg = half.Find(legName);
                        if (leg == null)
                        {
                            leg = new GameObject(legName, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                            leg.SetParent(half, false);
                        }
                        leg.localPosition = new Vector3(side * spec.R, 0f, 0f);
                        leg.localRotation = Quaternion.identity;
                        leg.localScale = Vector3.one;
                        var lr = leg.GetComponent<MeshRenderer>();
                        lr.sharedMaterials = src.sharedMaterials;
                        lr.shadowCastingMode = src.shadowCastingMode;
                        leg.GetComponent<MeshFilter>().sharedMesh = GetTubeMesh(spec.r, legLen);
                    }
                }

                ApplyPortalDoorGlass(portal);
            }
        }

        /// <summary>
        /// The tinted header glass was a 4.2 x 4.8 m rectangle ending mid-arch. Replace it with a door-shaped
        /// pane (rectangle + semicircle) filling the whole frame inside the colored glow (r 2.14).
        /// </summary>
        private static void ApplyPortalDoorGlass(GameObject portal)
        {
            var pt = portal.transform;
            MeshRenderer plate = null;
            foreach (var r in portal.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "PortalHeaderPlate") { plate = r; break; }
            var glow = pt.Find("PortalArchGlow_Upper");
            if (plate == null || glow == null) return;

            var door = pt.Find("PortalDoorGlass");
            if (door == null)
            {
                door = new GameObject("PortalDoorGlass", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                door.SetParent(pt, false);
            }
            door.localPosition = Vector3.zero;
            door.localRotation = Quaternion.identity;
            door.localScale = Vector3.one;

            var dr = door.GetComponent<MeshRenderer>();
            dr.sharedMaterials = plate.sharedMaterials;
            dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Pane edge sits on the glow tube's center line so the tube hides the seam
            door.GetComponent<MeshFilter>().sharedMesh = GetDoorMesh(2.14f, PortalDaisTopY, glow.localPosition.y);
            plate.enabled = false;
        }

        /// <summary>Flat double-sided door outline in the XY plane: width 2R from yBottom to yArc, semicircle above.</summary>
        private static Mesh GetDoorMesh(float R, float yBottom, float yArc)
        {
            string key = "door_" + R.ToString("F3") + "_" + yBottom.ToString("F3") + "_" + yArc.ToString("F3");
            if (ArchMeshCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int arcSegs = 32;
            var outline = new List<Vector3> { new Vector3(-R, yBottom, 0f), new Vector3(R, yBottom, 0f) };
            for (int i = 0; i <= arcSegs; i++)
            {
                float a = Mathf.PI * i / arcSegs;
                outline.Add(new Vector3(Mathf.Cos(a) * R, yArc + Mathf.Sin(a) * R, 0f));
            }
            // Convex outline: fan from an interior point; each face emitted for both sides
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
            var center = new Vector3(0f, (yBottom + yArc) * 0.5f, 0f);
            foreach (var side in new[] { Vector3.forward, Vector3.back })
            {
                int c = v.Count; v.Add(center); n.Add(side);
                foreach (var p in outline) { v.Add(p); n.Add(side); }
                for (int i = 0; i < outline.Count; i++)
                    AddTri(v, n, tri, c, c + 1 + i, c + 1 + (i + 1) % outline.Count);
            }
            var mesh = new Mesh { name = "PortalDoorGlass" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            ArchMeshCache[key] = mesh;
            return mesh;
        }

        /// <summary>Half torus in the local XY plane (upper half), slightly past horizontal to sink into the pillars, with end caps.</summary>
        private static Mesh GetArchMesh(float R, float r)
        {
            string key = R.ToString("F3") + "_" + r.ToString("F3");
            if (ArchMeshCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int segs = 40, sides = 14;
            float a0 = -6f * Mathf.Deg2Rad, a1 = Mathf.PI + 6f * Mathf.Deg2Rad;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();

            for (int i = 0; i <= segs; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)segs);
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int j = 0; j <= sides; j++)
                {
                    float b = j / (float)sides * Mathf.PI * 2f;
                    var nn = d * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v.Add(d * R + nn * r); n.Add(nn);
                }
            }
            int row = sides + 1;
            for (int i = 0; i < segs; i++)
                for (int j = 0; j < sides; j++)
                {
                    int p0 = i * row + j, p1 = p0 + 1, p2 = p0 + row, p3 = p2 + 1;
                    AddTri(v, n, tri, p0, p2, p1); AddTri(v, n, tri, p1, p2, p3);
                }

            foreach (bool start in new[] { true, false })
            {
                float a = start ? a0 : a1;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                var tangent = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * (start ? -1f : 1f);
                int c = v.Count; v.Add(d * R); n.Add(tangent);
                for (int j = 0; j <= sides; j++)
                {
                    float b = j / (float)sides * Mathf.PI * 2f;
                    v.Add(d * R + (d * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b)) * r); n.Add(tangent);
                }
                for (int j = 0; j < sides; j++) AddTri(v, n, tri, c, c + 1 + j, c + 2 + j);
            }

            var mesh = new Mesh { name = "PortalArchUpper" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            ArchMeshCache[key] = mesh;
            return mesh;
        }

        /// <summary>Vertical tube from local y 0 down to -length, capped at the bottom.</summary>
        private static Mesh GetTubeMesh(float r, float length)
        {
            string key = "tube_" + r.ToString("F3") + "_" + length.ToString("F3");
            if (ArchMeshCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int sides = 14;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
            for (int k = 0; k <= 1; k++)
                for (int j = 0; j <= sides; j++)
                {
                    float b = j / (float)sides * Mathf.PI * 2f;
                    var nn = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                    v.Add(nn * r + Vector3.down * (k * length)); n.Add(nn);
                }
            int row = sides + 1;
            for (int j = 0; j < sides; j++)
            {
                int p0 = j, p1 = j + 1, p2 = j + row, p3 = p2 + 1;
                AddTri(v, n, tri, p0, p2, p1); AddTri(v, n, tri, p1, p2, p3);
            }
            int c = v.Count; v.Add(Vector3.down * length); n.Add(Vector3.down);
            for (int j = 0; j <= sides; j++)
            {
                float b = j / (float)sides * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * r + Vector3.down * length); n.Add(Vector3.down);
            }
            for (int j = 0; j < sides; j++) AddTri(v, n, tri, c, c + 1 + j, c + 2 + j);

            var mesh = new Mesh { name = "PortalArchLeg" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            ArchMeshCache[key] = mesh;
            return mesh;
        }

        /// <summary>Adds a triangle wound so its face normal agrees with the vertex normals (Unity: clockwise = front).</summary>
        private static void AddTri(List<Vector3> v, List<Vector3> n, List<int> tri, int a, int b, int c)
        {
            var face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(face, n[a] + n[b] + n[c]) < 0f) { int t = b; b = c; c = t; }
            tri.Add(a); tri.Add(b); tri.Add(c);
        }

        // ---------------------------------------------------------------- official community branding
        // Colors the scene was originally built with, for communities whose official color has since changed.
        // Scene-embedded materials keep the old color until a rebuild; this swaps it at load.
        private static readonly Dictionary<string, Color> LegacyAccents = new Dictionary<string, Color>
        {
            { "CIS",   new Color(0.58f, 0.24f, 1.0f) },
            { "CS",    new Color(0.0f, 0.90f, 0.46f) },
            { "RAS",   new Color(1.0f, 0.48f, 0.0f) },
            { "IAS",   new Color(1.0f, 0.74f, 0.08f) },
            { "WIE",   new Color(1.0f, 0.18f, 0.50f) },
            { "SIGHT", new Color(0.0f, 0.88f, 1.0f) },
        };

        private static void ApplyCommunityRecolor()
        {
            // Play mode only: renderer.materials gives per-renderer copies. In the editor build, sharedMaterials
            // are global assets (e.g. Mat_CyanGlow matches the SIGHT legacy hue) and the builder already uses
            // the official colors.
            if (!Application.isPlaying) return;
            foreach (var kv in LegacyAccents)
            {
                string id = kv.Key;
                Color.RGBToHSV(kv.Value, out float oldH, out float oldS, out _);
                Color target = AccentFor(id);

                foreach (var rootName in new[] { "Portal_" + id, "Bridge_" + id, "Destination_" + id, "Blip_" + id })
                {
                    var root = GameObject.Find(rootName);
                    if (root == null) continue;

                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r is ParticleSystemRenderer) continue;
                        var mats = Application.isPlaying ? r.materials : r.sharedMaterials;
                        foreach (var m in mats)
                        {
                            if (m == null) continue;
                            RecolorProp(m, "_BaseColor", oldH, oldS, target);
                            RecolorProp(m, "_Color", oldH, oldS, target);
                            RecolorProp(m, "_EmissionColor", oldH, oldS, target);
                        }
                    }
                    foreach (var light in root.GetComponentsInChildren<Light>(true))
                        light.color = Rehue(light.color, oldH, oldS, target);
                    foreach (var g in root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                        g.color = Rehue(g.color, oldH, oldS, target);
                    foreach (var lr in root.GetComponentsInChildren<LineRenderer>(true))
                    {
                        lr.startColor = Rehue(lr.startColor, oldH, oldS, target);
                        lr.endColor = Rehue(lr.endColor, oldH, oldS, target);
                    }
                }

                // Point lights placed beside the portal (not under the roots above)
                var pl = GameObject.Find("PortalLight_" + id);
                if (pl != null && pl.TryGetComponent<Light>(out var pLight)) pLight.color = target;
            }
        }

        private static void RecolorProp(Material m, string prop, float oldH, float oldS, Color target)
        {
            if (!m.HasProperty(prop)) return;
            var c = m.GetColor(prop);
            var n = Rehue(c, oldH, oldS, target);
            if (n != c) m.SetColor(prop, n);
        }

        /// <summary>
        /// Colors near the legacy accent (hue within 0.04, saturation not much lower) become the official
        /// accent at the same brightness (HDR emission intensity and alpha kept). The legacy accents all
        /// had max channel 1, so target * max reproduces the original intensity ratio.
        /// Window keeps Mat_Foliage (h 0.386, s 0.76) green next to the old CS green (h 0.419, s 1).
        /// </summary>
        private static Color Rehue(Color c, float oldH, float oldS, Color target)
        {
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if (max <= 0.0001f) return c;
            Color.RGBToHSV(new Color(c.r / max, c.g / max, c.b / max), out float h, out float s, out _);
            float dh = Mathf.Abs(h - oldH); dh = Mathf.Min(dh, 1f - dh);
            if (dh > 0.04f || s < oldS - 0.12f) return c;
            var outC = target * max;
            outC.a = c.a;
            return outC;
        }

        /// <summary>Official logo replaces the generated glyph inside the portal ring.</summary>
        private static void ApplyPortalLogos()
        {
            foreach (var id in new[] { "CIS", "CS", "RAS", "IAS", "WIE", "SIGHT" })
            {
                var tex = Resources.Load<Texture2D>("CommunityLogos/" + id);
                if (tex == null) continue;
                var icon = GameObject.Find(id + "_PortalIcon");
                if (icon == null) continue;
                var img = icon.GetComponentInChildren<UnityEngine.UI.Image>(true);
                if (img == null) continue;
                if (img.sprite == null || img.sprite.texture != tex)
                    img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                img.color = Color.white;
                img.preserveAspect = true;
                // Glyph sign was 2.35 m; the round logo reads better slightly smaller inside the 2.9 m gate
                var rt = (RectTransform)icon.transform;
                if (rt.sizeDelta.x > 0f) rt.localScale = Vector3.one * (1.9f / rt.sizeDelta.x);
            }
        }

        /// <summary>
        /// Official community logo on the kiosk screen, if Resources/CommunityLogos/{id}.png exists.
        /// Screen geometry (QuizStation.fbx): StationScreenGlow, 1.12 x 0.66 m, tilted 22 deg back like a
        /// lectern. After ApplyKioskFacing its normal in wrapper space is (0, sin22, cos22).
        /// </summary>
        private static void ApplyKioskLogos()
        {
            const string suffix = "_QuizStation";
            const float logoSize = 0.6f, px = 100f;
            float tilt = 22f * Mathf.Deg2Rad;
            var localNormal = new Vector3(0f, Mathf.Sin(tilt), Mathf.Cos(tilt));
            var localUp = new Vector3(0f, Mathf.Cos(tilt), -Mathf.Sin(tilt));

            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!t.name.EndsWith(suffix)) continue;
                string id = t.name.Substring(0, t.name.Length - suffix.Length);
                var existing = t.Find("ScreenLogo");
                var tex = Resources.Load<Texture2D>("CommunityLogos/" + id);
                if (tex == null) { if (existing != null) existing.gameObject.SetActive(false); continue; }

                Renderer glow = null;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("StationScreenGlow")) { glow = r; break; }
                if (glow == null) continue;

                GameObject go;
                if (existing != null) go = existing.gameObject;
                else
                {
                    go = new GameObject("ScreenLogo");
                    go.transform.SetParent(t, false);
                    go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                    var imgGo = new GameObject("Logo");
                    imgGo.transform.SetParent(go.transform, false);
                    var irt = imgGo.AddComponent<RectTransform>();
                    irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
                    irt.offsetMin = irt.offsetMax = Vector2.zero;
                    imgGo.AddComponent<UnityEngine.UI.RawImage>().raycastTarget = false;
                }
                go.SetActive(true);
                go.GetComponentInChildren<UnityEngine.UI.RawImage>(true).texture = tex;

                Vector3 n = t.TransformDirection(localNormal);
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(logoSize, logoSize) * px;
                rt.localScale = Vector3.one / px;
                // Canvas content is seen from the side its forward points away from
                rt.SetPositionAndRotation(glow.bounds.center + n * 0.035f, Quaternion.LookRotation(-n, t.TransformDirection(localUp)));
            }
        }

        /// <summary>
        /// The QuizStation model's screen faces its local -Z, away from the side the player approaches
        /// (and away from each station's CameraFocusPoint at +Z). Turn the mesh 180 deg inside its wrapper;
        /// the wrapper (interaction, focus points) stays put.
        /// </summary>
        private static void ApplyKioskFacing()
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string n = t.name;
                if (!(n.EndsWith("_QuizStation") || n == "PavilionHistoryStation" || n == "CoreTerminalStation")) continue;
                var mesh = t.Find(n + "_Mesh");
                if (mesh != null) mesh.localRotation = Quaternion.Euler(0f, 180f, 0f) * FbxAxisConversion;
            }
        }

        // ---------------------------------------------------------------- sign readability
        private const int PlateSortingOrder = 15;
        private const int SignSortingOrder = 20;

        /// <summary>
        /// Transparent objects are sorted by distance to their bounds center, so from some angles the
        /// portal glass (curtain / header plate) drew over the text in front of it. Signs get a higher
        /// sorting order: always drawn after glass, still hidden by solid geometry (depth test unchanged).
        /// Dark backing plates sit between the two so text and logos always draw on top of them.
        /// </summary>
        private static void ApplySignSorting()
        {
            foreach (var tmp in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var r = tmp.GetComponent<Renderer>();
                if (r != null) r.sortingOrder = SignSortingOrder;
            }

            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.renderMode != RenderMode.WorldSpace) continue;
                canvas.overrideSorting = true;
                canvas.sortingOrder = canvas.name.EndsWith("Plate") ? PlateSortingOrder : SignSortingOrder;
            }
        }

        // ---------------------------------------------------------------- stairs
        private static void ApplyStairs()
        {
            float slopeDeg = Mathf.Atan2(StairRise, StairRun) * Mathf.Rad2Deg;
            float rampLen = Mathf.Sqrt(StairRun * StairRun + StairRise * StairRise);

            // Blender FBX roots import with a -90 deg X axis-conversion rotation (local Z = up, local Y = run).
            // That alone makes the stairs ascend toward -Z; add 180 deg Y so they ascend toward +Z like the ramp.
            var stairs = GameObject.Find("GrandStaircase");
            if (stairs != null)
                stairs.transform.SetPositionAndRotation(new Vector3(0f, 0f, StairCenterZ), Quaternion.Euler(0f, 180f, 0f) * FbxAxisConversion);

            // Smooth ramp; top raised half a step so feet stay within ~6 cm of the visible treads.
            var ramp = GameObject.Find("StairRampCollider");
            if (ramp != null)
            {
                ramp.transform.SetPositionAndRotation(
                    new Vector3(0f, StairRise * 0.5f - 0.15f + 0.06f, StairCenterZ),
                    Quaternion.Euler(-slopeDeg, 0f, 0f));
                var bc = GetOrAdd<BoxCollider>(ramp);
                bc.center = Vector3.zero;
                bc.size = new Vector3(9.0f, 0.30f, rampLen + 0.4f);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                var rail = GameObject.Find(side < 0 ? "StairRailCol_L" : "StairRailCol_R");
                if (rail == null) continue;
                rail.transform.SetPositionAndRotation(new Vector3(side * 4.7f, 1.3f, StairCenterZ), Quaternion.Euler(-slopeDeg, 0f, 0f));
                GetOrAdd<BoxCollider>(rail).size = new Vector3(0.45f, 1.4f, rampLen);
            }
        }

        // ------------------------------------------------------- terrace + core
        private static void ApplyTerraceAndCore(KnowledgeCoreController core)
        {
            var terrace = GameObject.Find("KnowledgeCoreTerrace");
            if (terrace != null)
            {
                terrace.transform.position = new Vector3(0f, TerraceY, TerraceZ);
                // FBX root local axes: X, Y horizontal, Z vertical (see FbxAxisConversion)
                terrace.transform.localScale = new Vector3(TerraceScale, TerraceScale, 0.8f);
            }

            // Inscribed square: no invisible ledge outside the round deck (the deck mesh collider covers the rest)
            var floor = GameObject.Find("TerraceFloorCollider");
            if (floor != null)
            {
                floor.transform.position = new Vector3(0f, TerraceY - 0.5f, TerraceZ);
                GetOrAdd<BoxCollider>(floor).size = new Vector3(15f, 1f, 15f);
            }

            // Main plaza: a full round deck (radius 14.5 * 2.55 ~ 37 m) under every walkable spot.
            // FBX root local axes are X, Y horizontal and Z vertical; the old (2.55, 1, 2.55) made an oval
            // only ~29 m deep, leaving the RAS/IAS portals and stairs over invisible floor.
            var hub = GameObject.Find("HubIslandPlatform");
            if (hub != null) hub.transform.localScale = new Vector3(2.55f, 2.55f, 1f);

            // Backup flat floor kept inside the round deck so nothing walkable lies outside the visible plaza
            var hubFloor = GameObject.Find("HubFloorCollider");
            if (hubFloor != null) GetOrAdd<BoxCollider>(hubFloor).size = new Vector3(52f, 1f, 52f);

            var terminal = GameObject.Find("CoreTerminalStation");
            if (terminal != null) terminal.transform.position = new Vector3(4.8f, TerraceY, TerraceZ - 7.4f);

            if (core == null) return;
            var coreT = core.transform;
            coreT.position = new Vector3(0f, TerraceY, CoreCenterZ);

            // Globe parts share one pivot (sphere center)
            Vector3 sphere = CoreSphereWorld;
            foreach (var part in new[] { core.innerSphere, core.outerLattice, core.ringAlpha, core.ringBeta, core.ringGamma })
                if (part != null) part.position = sphere;

            if (core.corePointLight != null) core.corePointLight.transform.localPosition = new Vector3(0f, CoreSphereLocalY - 0.2f, 0f);
            if (core.finaleBurstParticles != null) core.finaleBurstParticles.transform.localPosition = new Vector3(0f, CoreSphereLocalY - 0.2f, 0f);

            ApplyCoreTitlePlate(coreT);

            // Solid zone: pillar ring (r 5.2) + globe. Bottom hemisphere sits below the floor so the
            // collider is a straight wall at walking height.
            var cap = GetOrAdd<CapsuleCollider>(core.gameObject);
            cap.direction = 1;
            cap.radius = 5.6f;
            cap.height = 24f;
            cap.center = new Vector3(0f, 5f, 0f);

            // Conduits end at the globe center
            foreach (var c in core.conduits)
            {
                if (c.beamLine == null || c.beamLine.positionCount < 2) continue;
                c.beamLine.SetPosition(c.beamLine.positionCount - 1, sphere);
                if (c.nodeOrbRenderer != null)
                    c.nodeOrbRenderer.transform.position = Vector3.Lerp(sphere, c.beamLine.GetPosition(0), 0.25f);
            }
        }

        // ------------------------------------------- surfaces the player stands on
        private static void ApplyWalkableSurfaces()
        {
            // Raised discs that had render meshes only: portal daises (2 x ~0.24 m steps, climbable with
            // stepOffset 0.45), pavilion floor (0.30 m), Core pedestal rings (0.5 m steps: act as a curb).
            var names = new HashSet<string> { "PortalStep1", "PortalStep2", "PavilionFloor", "CorePedestal_Base", "CorePedestal_Mid", "CorePortalFloor" };
            foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.sharedMesh == null || !names.Contains(mf.gameObject.name)) continue;
                AddConvexMeshCollider(mf);
            }
        }

        // ---------------------------------------------- props the player bumps into
        private static void ApplySolidProps()
        {
            var roots = new List<Transform>();
            foreach (var st in UnityEngine.Object.FindObjectsByType<DestinationStation>(FindObjectsSortMode.None))
                roots.Add(st.transform);
            foreach (var go in FindAllByNameSuffix("_Landmark")) roots.Add(go.transform);
            var pav = GameObject.Find("WelcomePavilionMesh");
            if (pav != null) roots.Add(pav.transform);

            foreach (var root in roots)
            {
                float groundY = root.position.y;
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    if (mf.GetComponent<Collider>() != null) continue;
                    if (mf.GetComponentInParent<EnvironmentalAnimator>() != null) continue; // moving parts stay ghost
                    if (ContainsAny(mf.gameObject.name, SolidSkipTokens)) continue;

                    var r = mf.GetComponent<Renderer>();
                    if (r == null) continue;
                    Bounds b = r.bounds;
                    bool grounded = b.min.y < groundY + 1.0f;               // floating decor stays non-solid
                    bool bigEnough = b.size.x > 0.25f || b.size.z > 0.25f;
                    if (grounded && bigEnough) AddConvexMeshCollider(mf);
                }
            }
        }

        // ----------------------------------------- island discovery + colour identity
        private static void ApplyIslandZonesAndTint()
        {
            foreach (var go in FindAllByNamePrefix("Destination_"))
            {
                string id = go.name.Substring("Destination_".Length);
                var trigger = go.GetComponent<SphereCollider>();
                if (trigger != null && trigger.isTrigger)
                    GetOrAdd<IslandZone>(go).communityId = id;

                // Square backup floor inscribed in the round deck (r 14.5): no invisible corners over the void
                var islandFloor = go.transform.Find($"{id}_FloorCollider");
                if (islandFloor != null) GetOrAdd<BoxCollider>(islandFloor.gameObject).size = new Vector3(20f, 1f, 20f);

                Color accent = AccentFor(id);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.gameObject.name.Contains("PlatformRim") || r.sharedMaterial == null) continue;
                    var m = r.sharedMaterial.name.StartsWith("IslandRim_")
                        ? r.sharedMaterial
                        : new Material(r.sharedMaterial) { name = "IslandRim_" + id };
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", accent);
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", accent * 2.6f);
                    r.sharedMaterial = m;
                }

                var glowT = go.transform.Find("IslandGlow");
                if (glowT == null)
                {
                    glowT = new GameObject("IslandGlow").transform;
                    glowT.SetParent(go.transform, false);
                    glowT.localPosition = new Vector3(0f, 7f, 0f);
                }
                var l = GetOrAdd<Light>(glowT.gameObject);
                l.type = LightType.Point;
                l.color = accent;
                l.intensity = 7f;
                l.range = 26f;
                l.shadows = LightShadows.None;
            }
        }

        // ---------------------------------------------------------------- island ring layout
        // Islands sat 56 m out at 19-20 deg spacing: ~19 m apart with 29 m decks, so neighbours overlapped
        // (rims crossing, z-fighting decks). Shrink to 0.72 (deck r 10.4) and move out to 70 m:
        // chord at 19 deg = 2 * 70 * sin(9.5 deg) = 23.1 m > 20.9 m (two decks) -> 2.2 m gap minimum.
        private static readonly Vector3 IslandArcOrigin = new Vector3(0f, 0f, -2f);
        // 92 m: neighbour centres 30.4 m apart (19 deg) with 20.8 m decks -> ~9.6 m of open space between islands
        private const float IslandRingRadius = 92f;
        private const float IslandScale = 0.72f;
        private const float IslandDeckRadius = 14.5f * IslandScale;
        // Above hub/island decks (y 0) and their rim tubes (hub rim top 0.13 m), so overlaps never z-fight
        // and rims never poke through; 0.16 m is well under the 0.45 m step offset.
        private const float BridgeDeckTop = 0.16f;
        private const float BackdropMinRadius = 125f; // skyline buildings pushed outside the island ring (outer edge 102.4 m)

        private static void ApplyIslandLayout()
        {
            // Measured from the rendered deck, not assumed from FBX numbers (the assumption left a gap)
            var hub = GameObject.Find("HubIslandPlatform");
            if (hub == null || !TryDeckCircle(hub.transform, out Vector3 hubC, out float hubR, out float hubTop))
            { hubC = Vector3.zero; hubR = 37f; hubTop = 0f; }

            // Pass 1: every island to its final spot first, so bridge probes never see a neighbour mid-move
            foreach (var go in FindAllByNamePrefix("Destination_"))
            {
                Vector3 d0 = go.transform.position - IslandArcOrigin; d0.y = 0f;
                if (d0.sqrMagnitude < 1f) continue;
                go.transform.position = IslandArcOrigin + d0.normalized * IslandRingRadius;
                go.transform.localScale = Vector3.one * IslandScale;
            }
            Physics.SyncTransforms();

            foreach (var go in FindAllByNamePrefix("Destination_"))
            {
                string id = go.name.Substring("Destination_".Length);
                Vector3 dir = go.transform.position - IslandArcOrigin; dir.y = 0f;
                if (dir.sqrMagnitude < 1f) continue;
                dir.Normalize();

                // Titles always face the viewer (they were mirrored from the approach side)
                foreach (var tmp in go.GetComponentsInChildren<TMPro.TextMeshPro>(true))
                    if (tmp.transform.parent == go.transform) GetOrAdd<BillboardYaw>(tmp.gameObject);

                // Bridge: from just inside the hub rim to just inside the island rim, along the portal direction
                var bridge = GameObject.Find("Bridge_" + id);
                if (bridge == null) continue;
                bridge.SetActive(true);
                // Fallback from the rendered decks (16-gon: inradius, and the corner loss at the bridge width)
                const float halfW = 2.3f, cos16 = 0.98079f; // cos(180/16 deg)
                Physics.SyncTransforms();
                if (!TryDeckCircle(go.transform, out Vector3 islC, out float islR, out float islTop))
                { islC = go.transform.position; islR = IslandDeckRadius; islTop = 0f; }

                // Aim the bridge at where the deck REALLY is (its measured center), not where the island's pivot
                // is supposed to be: any offset between the two put bridges beside their islands.
                Vector3 toDeck = new Vector3(islC.x - IslandArcOrigin.x, 0f, islC.z - IslandArcOrigin.z);
                float offAxis = Vector3.Cross(dir, toDeck).y;
                Debug.Log($"[NoosphereWorldLayout] island {id}: pivot {go.transform.position:F1}, deck center {islC:F1}, deck r {islR:F1}, sideways offset from bridge axis {offAxis:F1} m");
                if (toDeck.sqrMagnitude > 1f) dir = toDeck.normalized;
                float islandIn = islR * cos16;
                float hubEdge = RayCircleExit(IslandArcOrigin, dir, hubC, hubR * cos16);
                float islandCenterT = Vector3.Dot(new Vector3(islC.x, 0f, islC.z) - IslandArcOrigin, dir);
                float islandEdge = islandCenterT - islandIn + (islandIn - Mathf.Sqrt(Mathf.Max(0f, islandIn * islandIn - halfW * halfW)));
                float deckTop = Mathf.Max(hubTop, islTop) + BridgeDeckTop;

                // Ground truth: what the player can really stand on. Probe the physics floors along the bridge
                // axis (the bridge itself excluded) and take the walkable limits of the plaza and the island.
                Physics.SyncTransforms();
                bool probed = false;
                if (ProbeWalkableLimits(IslandArcOrigin, dir, bridge.transform, hubEdge, islandCenterT,
                        out float hubWalkEdge, out float islandWalkEdge, out float groundY))
                {
                    probed = true;
                    hubEdge = hubWalkEdge;
                    islandEdge = islandWalkEdge;
                    deckTop = groundY + BridgeDeckTop;
                }
                Debug.Log($"[NoosphereWorldLayout] bridge {id}: plaza walkable to {hubEdge:F1} m, island walkable from {islandEdge:F1} m (probed={probed}, ground y={deckTop - BridgeDeckTop:F2})");

                // Deck reaches 4 m onto both floors so no corner of it ever hangs over the void
                float start = hubEdge - 4f;
                float end = islandEdge + 4f;
                float len = Mathf.Max(2f, end - start);
                float mid = (start + end) * 0.5f;

                bridge.transform.SetPositionAndRotation(IslandArcOrigin + dir * mid, Quaternion.LookRotation(dir, Vector3.up));

                // Rails cover the whole gap (plus 0.6 m over each floor): no opening where you can step off
                float railStart = hubEdge - 0.6f, railEnd = islandEdge + 0.6f;
                float railLen = Mathf.Max(1f, railEnd - railStart);
                float railMid = (railStart + railEnd) * 0.5f - mid;

                foreach (Transform part in bridge.transform)
                {
                    if (part.name == "BridgeDeck")
                    {
                        part.localPosition = new Vector3(0f, deckTop - 0.15f, 0f);
                        part.localScale = new Vector3(4.6f, 0.30f, len);
                    }
                    else if (part.name.StartsWith("Rail_"))
                    {
                        float side = part.name.EndsWith("L") ? -1f : 1f;
                        part.localPosition = new Vector3(side * 2.25f, deckTop + 0.35f, railMid);
                        part.localScale = new Vector3(0.14f, 0.65f, railLen);
                    }
                }
            }

            // Diagnostics: what is really rendered, per bridge (read back from the Renderers, not from my math)
            Physics.SyncTransforms();
            foreach (var go in FindAllByNamePrefix("Destination_"))
            {
                string id = go.name.Substring("Destination_".Length);
                var bridge = GameObject.Find("Bridge_" + id);
                if (bridge == null) continue;
                Bounds? deckB = null, islB = null;
                foreach (var r in bridge.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name == "BridgeDeck") deckB = r.bounds;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name.StartsWith("PlatformDeck")) islB = r.bounds;
                if (deckB == null || islB == null) continue;
                var d = deckB.Value; var i = islB.Value;
                // Vector from the deck's far-end tip to the island center, along and across the bridge
                Vector3 fwd = bridge.transform.forward; Vector3 right = bridge.transform.right;
                Vector3 tip = d.center + fwd * (bridge.transform.GetChild(0).lossyScale.z * 0.5f);
                Vector3 toIsl = i.center - tip;
                Debug.Log($"[NoosphereWorldLayout] CHECK {id}: bridge heading {Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg:F1} deg, deck center {d.center:F1} size {d.size:F1}, island deck center {i.center:F1} size {i.size:F1}; island center is {Vector3.Dot(toIsl, fwd):F1} m ahead of the bridge tip and {Vector3.Dot(toIsl, right):F1} m sideways");
            }

            // Skyline buildings stood inside the CIS / CS / WIE islands: push them out radially as backdrop
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!(t.name.StartsWith("ObservatoryBuilding") || t.name.StartsWith("SpireTower"))) continue;
                Vector3 d = t.position - IslandArcOrigin; float y = t.position.y; d.y = 0f;
                if (d.magnitude >= BackdropMinRadius || d.sqrMagnitude < 1f) continue;
                Vector3 p = IslandArcOrigin + d.normalized * BackdropMinRadius;
                t.position = new Vector3(p.x, y, p.z);
            }
        }

        /// <summary>True if a floor-like surface (up-facing, within 1 m of y 0) lies under (x, z), ignoring the bridge.</summary>
        private static bool GroundAt(Vector3 p, Transform ignore, out float y)
        {
            y = 0f;
            bool found = false;
            var hits = Physics.RaycastAll(new Vector3(p.x, 6f, p.z), Vector3.down, 9f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (ignore != null && h.collider.transform.IsChildOf(ignore)) continue;
                if (h.normal.y < 0.8f || h.point.y > 1.0f || h.point.y < -1.0f) continue;
                if (!found || h.point.y > y) y = h.point.y;
                found = true;
            }
            return found;
        }

        /// <summary>
        /// Walks the bridge axis in 0.25 m steps. Plaza limit: end of the unbroken ground run starting well inside
        /// the plaza. Island limit: start of the unbroken ground run reaching back from the island center.
        /// </summary>
        private static bool ProbeWalkableLimits(Vector3 origin, Vector3 dir, Transform bridge, float expectedHubEdge,
            float islandCenterT, out float hubLimit, out float islandLimit, out float groundY)
        {
            hubLimit = expectedHubEdge; islandLimit = islandCenterT - 10f; groundY = 0f;
            const float step = 0.25f;

            float t = 20f, y;
            if (!GroundAt(origin + dir * t, bridge, out y)) return false;
            float hubGround = y;
            while (t < islandCenterT - 5f && GroundAt(origin + dir * (t + step), bridge, out y)) { t += step; hubGround = y; }
            hubLimit = t;

            float s = islandCenterT;
            if (!GroundAt(origin + dir * s, bridge, out y)) return false;
            float islGround = y;
            while (s > hubLimit + 2f && GroundAt(origin + dir * (s - step), bridge, out y)) { s -= step; islGround = y; }
            islandLimit = s;

            // Height AT the two edges (hubGround / islGround are the last samples). The max along the run
            // picked up the 0.48 m portal daises and raised the whole bridge above the 0.45 m step limit.
            // Rim tubes only raise the edge sample slightly; the deck then sits 0.16 m above the higher edge.
            groundY = Mathf.Max(hubGround, islGround);
            return true;
        }

        /// <summary>World circle of an IslandPlatform deck (16-gon): bounds center, circumradius, top height.</summary>
        private static bool TryDeckCircle(Transform root, out Vector3 center, out float radius, out float top)
        {
            // From the mesh's local bounds through the CURRENT transform. Renderer.bounds is not refreshed in
            // the same frame after a scale change (it reported the pre-shrink island r 14.0 instead of 10.4).
            center = Vector3.zero; radius = 0f; top = 0f;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.name.StartsWith("PlatformDeck") || mf.sharedMesh == null) continue;
                var t = mf.transform;
                var mb = mf.sharedMesh.bounds;
                Vector3 c = t.TransformPoint(mb.center);
                float vertical = 0f;
                foreach (var axis in new[] { new Vector3(mb.extents.x, 0f, 0f), new Vector3(0f, mb.extents.y, 0f), new Vector3(0f, 0f, mb.extents.z) })
                {
                    Vector3 w = t.TransformVector(axis);
                    radius = Mathf.Max(radius, new Vector2(w.x, w.z).magnitude);
                    vertical += Mathf.Abs(w.y);
                }
                center = new Vector3(c.x, 0f, c.z);
                top = c.y + vertical;
                return radius > 0.5f;
            }
            return false;
        }

        /// <summary>Distance along the ray (origin + t*dir) where it leaves a horizontal circle.</summary>
        private static float RayCircleExit(Vector3 origin, Vector3 dir, Vector3 c, float r)
        {
            Vector2 o = new Vector2(origin.x - c.x, origin.z - c.z), d = new Vector2(dir.x, dir.z);
            float b = Vector2.Dot(o, d), cc = o.sqrMagnitude - r * r;
            float disc = b * b - cc;
            return disc < 0f ? 0f : -b + Mathf.Sqrt(disc);
        }

        public static Color AccentFor(string id)
        {
            switch (id)
            {
                case "CIS": return new Color(0.149f, 0.706f, 0.890f);   // #26B4E3 official logo blue
                case "CS": return new Color(0.976f, 0.639f, 0.110f);    // #F9A31C official logo orange
                case "RAS": return new Color(0.325f, 0.220f, 0.302f);   // #53384D official logo purple
                case "IAS": return new Color(0.0f, 0.604f, 0.267f);     // #009A44 official logo green
                case "WIE": return new Color(0.475f, 0.212f, 0.557f);   // #79368E official logo purple
                case "SIGHT": return Color.white;                         // multicolor logo: neutral white
                default: return new Color(0.0f, 0.88f, 1.0f);
            }
        }

        // ---------------------------------------------------------------- helpers
        private static void AddConvexMeshCollider(MeshFilter mf)
        {
            var mc = mf.GetComponent<MeshCollider>();
            if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = true;
        }

        // Title floats on the globe face: in front of lattice (r 4.65) and orbit rings (r 5.8 + 0.11 tube),
        // no backing plate (it hid the glow); a deep-blue outline keeps white text readable on the blue sphere.
        private const float GlobeTitleZ = -6.2f;
        private static readonly Color GlobeTitleOutline = new Color(0.02f, 0.16f, 0.58f, 1f);

        private static void ApplyCoreTitlePlate(Transform coreT)
        {
            Transform logo = null, title = null, plate = null;
            foreach (Transform child in coreT)
            {
                if (child.name == "CoreOfficialLogo") logo = child;
                else if (child.name == "CoreTitlePlate") plate = child;
                else if (title == null && child.GetComponent<TMPro.TMP_Text>() != null) title = child;
            }

            if (plate != null) plate.gameObject.SetActive(false);

            if (logo != null)
            {
                logo.localRotation = Quaternion.identity;
                logo.localPosition = new Vector3(0f, CoreSphereLocalY + 1.35f, GlobeTitleZ);
                var lrt = logo as RectTransform;
                if (lrt != null && lrt.sizeDelta.x > 0f) lrt.localScale = Vector3.one * (PlateLogoWidth / lrt.sizeDelta.x);
                AddImageOutline(logo, GlobeTitleOutline, 5f);
            }

            if (title != null)
            {
                title.localRotation = Quaternion.identity;
                title.localPosition = new Vector3(0f, CoreSphereLocalY - 0.55f, GlobeTitleZ);
                var tmp = title.GetComponent<TMPro.TMP_Text>();
                tmp.fontSize = 7f;
                tmp.color = Color.white;
                tmp.outlineColor = GlobeTitleOutline;
                tmp.outlineWidth = 0.28f;
                var trt = title as RectTransform;
                if (trt != null) trt.sizeDelta = new Vector2(7.5f, 1.8f);
            }
        }

        /// <summary>
        /// Outline for a UI Image sign: 8 tinted copies of the sprite offset around it, drawn first
        /// (images cannot use the TMP outline). Offset is in canvas units.
        /// </summary>
        private static void AddImageOutline(Transform sign, Color color, float offset)
        {
            UnityEngine.UI.Image main = null;
            foreach (var img in sign.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if (!img.name.StartsWith("Outline")) { main = img; break; }
            if (main == null) return;

            for (int i = 0; i < 8; i++)
            {
                string n = "Outline" + i;
                var t = main.transform.parent.Find(n);
                UnityEngine.UI.Image o;
                if (t == null)
                {
                    o = new GameObject(n).AddComponent<UnityEngine.UI.Image>();
                    o.transform.SetParent(main.transform.parent, false);
                }
                else o = t.GetComponent<UnityEngine.UI.Image>();

                o.sprite = main.sprite;
                o.preserveAspect = main.preserveAspect;
                o.raycastTarget = false;
                o.color = color;
                var ort = o.rectTransform; var mrt = main.rectTransform;
                ort.anchorMin = mrt.anchorMin; ort.anchorMax = mrt.anchorMax; ort.pivot = mrt.pivot;
                ort.sizeDelta = mrt.sizeDelta;
                float a = i * Mathf.PI / 4f;
                ort.anchoredPosition = mrt.anchoredPosition + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * offset;
                o.transform.SetSiblingIndex(0); // behind the main image
            }
        }

        /// <summary>
        /// The pavilion model was built facing away from the plaza (players saw mirrored text and the back
        /// of a slab). Turn it to face the hub, drop the slab, and put the info text on a dark plate behind
        /// the quiz kiosk with the logo above it.
        /// </summary>
        private static readonly Vector3 PavilionCenter = new Vector3(0f, 0f, -4f);

        private static void ApplyWelcomePavilion()
        {
            var pav = GameObject.Find("WelcomePavilion_Zone");
            if (pav == null) return;
            var pavT = pav.transform;

            // Centre of the open plaza: clear of the planters (nearest 10.3 m away, needs 8.9 m) and of the stairs.
            // Local -Z (readable side of the signs, kiosk screen, fast-travel point) faces south, toward the spawn.
            pavT.SetPositionAndRotation(PavilionCenter, Quaternion.identity);

            // First thing a visitor sees: they land on the pavilion floor just south of the kiosk, facing it
            var spawn = GameObject.Find("PlayerSpawnPoint");
            if (spawn != null) spawn.transform.SetPositionAndRotation(PavilionCenter + new Vector3(0f, 0.3f, -3.4f), Quaternion.identity);
            // Attract camera high enough to look over the pavilion roof (top 4.9 m) at the staircase and the Core
            var attractCam = GameObject.Find("AttractCamPoint");
            if (attractCam != null) attractCam.transform.position = new Vector3(0f, 9.0f, -22f);

            foreach (var t in pav.GetComponentsInChildren<Transform>(true))
                if (t.name == "FoundingMonument" || t.name == "FoundingMonumentTrim") t.gameObject.SetActive(false);

            Transform logo = null, text = null, plate = null, logoPlate = null;
            foreach (Transform child in pavT)
            {
                if (child.name == "PavilionOfficialLogo") logo = child;
                else if (child.name == "PavilionInfoPlate") plate = child;
                else if (child.name == "PavilionLogoPlate") logoPlate = child;
                else if (text == null && child.GetComponent<TMPro.TMP_Text>() != null) text = child;
            }

            // Board sits in the band between the kiosk arch top (~3.3 m) and the canopy underside (~4.44 m),
            // so the kiosk never hides it.
            const float boardZ = 2.35f, boardY = 3.86f;
            var boardSize = new Vector2(4.4f, 1.12f);
            EnsurePlate(pavT, plate, "PavilionInfoPlate", boardSize, new Vector3(0f, boardY, boardZ + 0.06f));

            // Logo hangs on the canopy's front edge (canopy r 5.2, y 4.44-4.86) like a header sign
            const float logoZ = -5.5f, logoY = 4.65f, logoW = 3.6f;
            EnsurePlate(pavT, logoPlate, "PavilionLogoPlate", new Vector2(logoW + 0.4f, 1.3f), new Vector3(0f, logoY, logoZ + 0.06f));

            if (text != null)
            {
                text.localRotation = Quaternion.identity;
                text.localPosition = new Vector3(0f, boardY, boardZ);
                var tmp = text.GetComponent<TMPro.TMP_Text>();
                tmp.text = "<b>IEEE ISIMG STUDENT BRANCH</b>\nFounded 23 December 2023\n4 Technical Chapters: CIS • CS • RAS • IAS\n2 Affinity Groups: WIE • SIGHT";
                tmp.color = Color.white;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 1.0f;
                tmp.fontSizeMax = 2.4f;
                tmp.lineSpacing = 0f;
                var trt = text as RectTransform;
                if (trt != null) trt.sizeDelta = boardSize - new Vector2(0.24f, 0.12f);
            }

            if (logo != null)
            {
                logo.localRotation = Quaternion.identity;
                logo.localPosition = new Vector3(0f, logoY, logoZ);
                var lrt = logo as RectTransform;
                if (lrt != null && lrt.sizeDelta.x > 0f) lrt.localScale = Vector3.one * (logoW / lrt.sizeDelta.x);
            }
        }

        /// <summary>World-space canvas with a near-opaque navy backing (no globe/sky bleed-through).</summary>
        private static void EnsurePlate(Transform parent, Transform plate, string name, Vector2 size, Vector3 localPos)
        {
            if (plate == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var img = new GameObject("Backing").AddComponent<UnityEngine.UI.Image>();
                img.transform.SetParent(go.transform, false);
                img.raycastTarget = false;
                var irt = img.rectTransform;
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
                irt.offsetMin = irt.offsetMax = Vector2.zero;
                plate = go.transform;
            }

            const float px = 100f; // canvas pixels per metre
            var prt = (RectTransform)plate;
            prt.sizeDelta = size * px;
            prt.localScale = Vector3.one / px;
            prt.localRotation = Quaternion.identity;
            prt.localPosition = localPos;
            var backing = plate.GetComponentInChildren<UnityEngine.UI.Image>();
            if (backing != null) backing.color = new Color(0.015f, 0.04f, 0.11f, 0.97f);
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static bool ContainsAny(string s, string[] tokens)
        {
            foreach (var t in tokens)
                if (s.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static IEnumerable<GameObject> FindAllByNameSuffix(string suffix)
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.EndsWith(suffix, StringComparison.Ordinal)) yield return t.gameObject;
        }

        private static IEnumerable<GameObject> FindAllByNamePrefix(string prefix)
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith(prefix, StringComparison.Ordinal)) yield return t.gameObject;
        }
    }
}
