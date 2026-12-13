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
            ApplyWalkableSurfaces();
            ApplySolidProps();
            ApplyIslandZonesAndTint();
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

            // Logo above the globe center, title below it, both in front of the lattice
            foreach (Transform child in coreT)
            {
                if (child.name == "CoreOfficialLogo")
                    child.localPosition = new Vector3(0f, CoreSphereLocalY + 1.8f, -5.55f);
                else if (child.GetComponent<TMPro.TMP_Text>() != null)
                    child.localPosition = new Vector3(0f, CoreSphereLocalY - 0.7f, -5.55f);
            }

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
                    if (!r.gameObject.name.Contains("PlatformRim")) continue;
                    if (r.sharedMaterial == null || r.sharedMaterial.name.StartsWith("IslandRim_")) continue;
                    var m = new Material(r.sharedMaterial) { name = "IslandRim_" + id };
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", accent);
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", accent * 2.6f);
                    r.sharedMaterial = m;
                }

                var glowT = go.transform.Find("IslandGlow");
                if (glowT == null)
                {
                    var lgo = new GameObject("IslandGlow");
                    lgo.transform.SetParent(go.transform, false);
                    lgo.transform.localPosition = new Vector3(0f, 7f, 0f);
                    var l = lgo.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = accent;
                    l.intensity = 7f;
                    l.range = 26f;
                    l.shadows = LightShadows.None;
                }
            }
        }

        public static Color AccentFor(string id)
        {
            switch (id)
            {
                case "CIS": return new Color(0.58f, 0.24f, 1.0f);
                case "CS": return new Color(0.0f, 0.90f, 0.46f);
                case "RAS": return new Color(1.0f, 0.48f, 0.0f);
                case "IAS": return new Color(1.0f, 0.74f, 0.08f);
                case "WIE": return new Color(1.0f, 0.18f, 0.50f);
                case "SIGHT": return new Color(0.0f, 0.88f, 1.0f);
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
