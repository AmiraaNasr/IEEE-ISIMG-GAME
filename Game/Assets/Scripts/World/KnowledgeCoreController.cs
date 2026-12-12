using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IEEE.Noosphere.World
{
    /// <summary>
    /// Animates The Knowledge Core sphere, orbital rings, 6 energy conduits,
    /// traveling light pulses, and the full 6/6 activation finale cinematic.
    /// </summary>
    public class KnowledgeCoreController : MonoBehaviour
    {
        [Serializable]
        public class ConduitLink
        {
            public string communityId;
            public LineRenderer beamLine;
            public Renderer nodeOrbRenderer;
            public Transform pulsePacket;
            public Color activeColor = Color.cyan;
            public bool isActive;
        }

        [Header("Core Parts")]
        public Transform innerSphere;
        public Transform outerLattice;
        public Transform ringAlpha;
        public Transform ringBeta;
        public Transform ringGamma;
        public Light corePointLight;
        public ParticleSystem finaleBurstParticles;

        [Header("Conduits")]
        public List<ConduitLink> conduits = new List<ConduitLink>();

        private float _energyLevel = 0f; // 0..1 based on 0..6 communities
        private bool _finaleActive;
        private readonly Color _dormantColor = new Color(0.10f, 0.24f, 0.48f, 0.45f);

        public void InitializeConduits()
        {
            ResetVisuals();
        }

        public void ResetVisuals()
        {
            _finaleActive = false;
            _energyLevel = 0f;
            foreach (var c in conduits)
            {
                c.isActive = false;
                ApplyConduitVisual(c, false);
                if (c.pulsePacket != null) c.pulsePacket.gameObject.SetActive(false);
            }
            UpdateCoreIntensity();
        }

        public void ActivateConduit(string communityId)
        {
            int activeCount = 0;
            foreach (var c in conduits)
            {
                if (c.communityId == communityId)
                {
                    c.isActive = true;
                    ApplyConduitVisual(c, true);
                    if (c.pulsePacket != null) c.pulsePacket.gameObject.SetActive(true);
                }
                if (c.isActive) activeCount++;
            }
            _energyLevel = conduits.Count > 0 ? activeCount / (float)conduits.Count : 0f;
            UpdateCoreIntensity();
        }

        public void TriggerFinaleOverdrive()
        {
            _finaleActive = true;
            _energyLevel = 1f;
            foreach (var c in conduits)
            {
                c.isActive = true;
                ApplyConduitVisual(c, true);
            }
            if (finaleBurstParticles != null) finaleBurstParticles.Play();
            StartCoroutine(FinaleOverdriveRoutine());
        }

        private IEnumerator FinaleOverdriveRoutine()
        {
            float t = 0f;
            while (t < 4f)
            {
                t += Time.deltaTime;
                if (corePointLight != null)
                    corePointLight.intensity = Mathf.Lerp(10f, 22f, Mathf.PingPong(t * 0.8f, 1f));
                yield return null;
            }
            UpdateCoreIntensity();
        }

        private void ApplyConduitVisual(ConduitLink link, bool active)
        {
            Color col = active ? link.activeColor : _dormantColor;
            if (link.beamLine != null)
            {
                link.beamLine.startWidth = active ? 0.36f : 0.14f;
                link.beamLine.endWidth = active ? 0.28f : 0.12f;
                link.beamLine.startColor = col;
                link.beamLine.endColor = active ? Color.cyan : _dormantColor;
                if (link.beamLine.material != null)
                {
                    link.beamLine.material.SetColor("_BaseColor", col);
                    if (link.beamLine.material.HasProperty("_EmissionColor"))
                        link.beamLine.material.SetColor("_EmissionColor", col * (active ? 3.5f : 0.9f));
                }
            }
            if (link.nodeOrbRenderer != null && link.nodeOrbRenderer.material != null)
            {
                link.nodeOrbRenderer.material.SetColor("_BaseColor", col);
                if (link.nodeOrbRenderer.material.HasProperty("_EmissionColor"))
                    link.nodeOrbRenderer.material.SetColor("_EmissionColor", col * (active ? 4.0f : 0.6f));
            }
        }

        private void UpdateCoreIntensity()
        {
            float speedScale = 1f + _energyLevel * 2.0f;
            if (corePointLight != null)
            {
                corePointLight.intensity = 6f + _energyLevel * 10f;
                corePointLight.range = 42f + _energyLevel * 25f;
            }
            if (innerSphere != null)
            {
                var r = innerSphere.GetComponent<Renderer>();
                if (r != null && r.material != null && r.material.HasProperty("_EmissionColor"))
                {
                    Color baseCyan = new Color(0f, 0.90f, 1f);
                    Color violet = new Color(0.55f, 0.35f, 1f);
                    Color mixed = Color.Lerp(baseCyan, violet, _finaleActive ? 0.35f : 0.1f);
                    r.material.SetColor("_EmissionColor", mixed * (1.8f + _energyLevel * 3.0f));
                }
            }
            float s = 1f + _energyLevel * 0.15f;
            if (innerSphere != null) innerSphere.localScale = Vector3.one * s;
            _ = speedScale;
        }

        private void Update()
        {
            float mult = 1f + _energyLevel * 1.8f + (_finaleActive ? 1.0f : 0f);
            if (innerSphere != null) innerSphere.Rotate(Vector3.up, 12f * mult * Time.deltaTime, Space.World);
            if (outerLattice != null) outerLattice.Rotate(new Vector3(4f, -15f, 3f) * mult * Time.deltaTime, Space.World);
            if (ringAlpha != null) ringAlpha.Rotate(Vector3.up, 20f * mult * Time.deltaTime, Space.Self);
            if (ringBeta != null) ringBeta.Rotate(Vector3.forward, -26f * mult * Time.deltaTime, Space.Self);
            if (ringGamma != null) ringGamma.Rotate(Vector3.right, 16f * mult * Time.deltaTime, Space.Self);

            // Animate traveling energy pulse along active conduits
            foreach (var c in conduits)
            {
                if (!c.isActive || c.pulsePacket == null || c.beamLine == null || c.beamLine.positionCount < 2) continue;
                c.pulsePacket.gameObject.SetActive(true);
                float ping = Mathf.Repeat(Time.time * 0.55f, 1f);
                Vector3 start = c.beamLine.GetPosition(0);
                Vector3 end = c.beamLine.GetPosition(c.beamLine.positionCount - 1);
                c.pulsePacket.position = Vector3.Lerp(start, end, ping);
            }
        }

        public const float FragmentFlightSeconds = 1.8f;

        /// <summary>
        /// A glowing knowledge fragment arcs from a completed community into the globe,
        /// then lights that community's conduit and brightens the Core.
        /// </summary>
        public void LaunchFragment(string communityId, Vector3 from)
        {
            ConduitLink link = conduits.Find(c => c.communityId == communityId);
            Color col = link != null ? link.activeColor : Color.cyan;
            StartCoroutine(FragmentRoutine(communityId, from, col, link));
        }

        private IEnumerator FragmentRoutine(string communityId, Vector3 from, Color col, ConduitLink link)
        {
            Vector3 to = innerSphere != null ? innerSphere.position : transform.position + Vector3.up * 7f;

            var frag = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            frag.name = $"KnowledgeFragment_{communityId}";
            Destroy(frag.GetComponent<Collider>());
            frag.transform.position = from;
            frag.transform.localScale = Vector3.one * 0.7f;

            // Reuse an existing scene material so no shader can be stripped from the build
            Material baseMat = link != null && link.nodeOrbRenderer != null ? link.nodeOrbRenderer.sharedMaterial : null;
            Material mat = baseMat != null ? new Material(baseMat) : null;
            if (mat != null)
            {
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col * 5f);
                frag.GetComponent<Renderer>().sharedMaterial = mat;
            }

            var trail = frag.AddComponent<TrailRenderer>();
            trail.time = 0.55f;
            trail.startWidth = 0.45f;
            trail.endWidth = 0f;
            trail.startColor = col;
            trail.endColor = new Color(col.r, col.g, col.b, 0f);
            if (mat != null) trail.sharedMaterial = mat;

            var glow = frag.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = col;
            glow.intensity = 6f;
            glow.range = 8f;

            Vector3 peak = Vector3.Lerp(from, to, 0.5f) + Vector3.up * 9f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / FragmentFlightSeconds;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                Vector3 a = Vector3.Lerp(from, peak, e);
                Vector3 b = Vector3.Lerp(peak, to, e);
                frag.transform.position = Vector3.Lerp(a, b, e);
                frag.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.1f, Mathf.Sin(e * Mathf.PI));
                yield return null;
            }

            Destroy(frag);
            if (mat != null) Destroy(mat, 1f);
            ActivateConduit(communityId);
            if (!_finaleActive) StartCoroutine(ArrivalFlash(col));
        }

        private IEnumerator ArrivalFlash(Color col)
        {
            if (corePointLight == null) yield break;
            Color baseCol = corePointLight.color;
            float baseIntensity = corePointLight.intensity;
            float t = 0f;
            while (t < 0.9f)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - t / 0.9f;
                corePointLight.color = Color.Lerp(baseCol, col, k);
                corePointLight.intensity = baseIntensity + 14f * k;
                yield return null;
            }
            corePointLight.color = baseCol;
            UpdateCoreIntensity();
        }
    }
}
