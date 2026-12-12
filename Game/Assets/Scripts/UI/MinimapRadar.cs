using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using IEEE.Noosphere.Core;
using IEEE.Noosphere.World;

namespace IEEE.Noosphere.UI
{
    /// <summary>
    /// Live circular radar minimap in the bottom-left HUD showing the player heading,
    /// Knowledge Core beacon, and the 6 color-coded community portal markers.
    /// </summary>
    public class MinimapRadar : MonoBehaviour
    {
        [Serializable]
        public class RadarBlip
        {
            public string id;
            public RectTransform blipRect;
            public Image blipImage;
            public Vector3 worldPosition;
            public Color baseColor;
        }

        public Transform playerTransform;
        public Transform cameraTransform;
        public RectTransform playerArrowRect;
        public RectTransform radarContentRect;
        public float radarRangeMeters = 62f;
        public float radarRadiusPixels = 74f;
        public List<RadarBlip> blips = new List<RadarBlip>();

        private ProgressionManager _progression;

        public void Bind(Transform player, Transform cam, ProgressionManager progression)
        {
            playerTransform = player;
            cameraTransform = cam;
            _progression = progression;
        }

        private void Update()
        {
            if (playerTransform == null) return;

            float camYaw = cameraTransform != null ? cameraTransform.eulerAngles.y : playerTransform.eulerAngles.y;
            if (playerArrowRect != null)
            {
                float relRot = Mathf.DeltaAngle(camYaw, playerTransform.eulerAngles.y);
                playerArrowRect.localRotation = Quaternion.Euler(0f, 0f, -relRot);
            }

            Vector3 pPos = playerTransform.position;
            Quaternion invCam = Quaternion.Euler(0f, -camYaw, 0f);

            foreach (var blip in blips)
            {
                if (blip.blipRect == null) continue;
                Vector3 delta = blip.worldPosition - pPos;
                delta.y = 0f;
                Vector3 local = invCam * delta;

                Vector2 norm = new Vector2(local.x, local.z) / Mathf.Max(1f, radarRangeMeters);
                if (norm.magnitude > 0.92f) norm = norm.normalized * 0.92f;
                blip.blipRect.anchoredPosition = norm * radarRadiusPixels;

                if (blip.blipImage != null && _progression != null)
                {
                    bool done = _progression.IsCommunityCompleted(blip.id);
                    blip.blipImage.color = done ? Color.Lerp(blip.baseColor, Color.white, 0.35f) : blip.baseColor;
                    float scale = done ? 1.25f : 1.0f;
                    blip.blipRect.localScale = Vector3.one * scale;
                }
            }
        }
    }
}
