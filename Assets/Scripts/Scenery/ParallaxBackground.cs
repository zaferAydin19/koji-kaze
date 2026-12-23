using System.Collections.Generic;
using UnityEngine;

namespace KojiKaze.Scenery
{
    /// <summary>Parallax hesapları (saf C#, test edilebilir).</summary>
    public static class ParallaxMath
    {
        /// <summary>Katmanın dünya konumu: kamera hareketinin "follow" oranı kadarını takip eder.</summary>
        public static float LayerPosition(float basePosition, float cameraPosition, float cameraReference, float follow) =>
            basePosition + (cameraPosition - cameraReference) * follow;

        /// <summary>Görünür alanın solundaki ilk döşemenin sırası.</summary>
        public static int FirstTileIndex(float viewLeft, float layerX, float tileWidth) =>
            Mathf.FloorToInt((viewLeft - layerX) / tileWidth);

        /// <summary>Verilen genişliği kesintisiz kaplamak için gereken döşeme sayısı.</summary>
        public static int TilesNeeded(float viewWidth, float tileWidth) =>
            Mathf.CeilToInt(viewWidth / tileWidth) + 1;
    }

    /// <summary>
    /// Parallax arka plan kökü. Kameradan sonra çalışır (titreme olmaz). Gökyüzü kameranın arka plan rengidir.
    /// cameraReference: katmanların tasarlandığı kamera konumu (bölüm başı).
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class ParallaxBackground : MonoBehaviour
    {
        [SerializeField] Camera targetCamera;
        [SerializeField] Vector2 cameraReference = new Vector2(6f, 2.75f);
        [SerializeField] ParallaxLayer[] layers;

        public ParallaxLayer[] Layers => layers;
        public Camera TargetCamera => targetCamera;

        public void Bind(Camera cam, Vector2 reference, ParallaxLayer[] parallaxLayers)
        {
            targetCamera = cam;
            cameraReference = reference;
            layers = parallaxLayers;
        }

        void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null || layers == null) return;
            foreach (var layer in layers)
                if (layer != null) layer.UpdateLayer(targetCamera, cameraReference);
        }
    }
}
