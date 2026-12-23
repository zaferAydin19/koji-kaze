using System.Collections.Generic;
using UnityEngine;

namespace KojiKaze.Scenery
{
    /// <summary>
    /// Bir parallax katmanı: yatayda kesintisiz tekrar eden döşemelerden oluşur. Döşeme şablonu (Tile) çocuk
    /// nesnedir; içeriği yerel x = [0, tileWidth) aralığında kalmalıdır (ART_PIPELINE.md §6).
    /// followX/followY: 1 = ekranda sabit (çok uzak), 0 = dünya ile birlikte hareket.
    /// </summary>
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float followX = 0.7f;
        [SerializeField, Range(0f, 1f)] float followY = 0.7f;
        [SerializeField, Min(1f)] float tileWidth = 16f;
        [SerializeField] Transform tileTemplate;
        [Tooltip("Katman içeriğinin yerel alt sınırı (kapsama kontrolü için).")]
        [SerializeField] float contentBottom = -12f;
        [SerializeField] Vector2 basePosition;

        readonly List<Transform> tiles = new List<Transform>();

        public float FollowX => followX;
        public float FollowY => followY;
        public float TileWidth => tileWidth;
        public int ActiveTileCount { get; private set; }
        public float CoveredLeft { get; private set; }
        public float CoveredRight { get; private set; }
        public float CoveredBottom { get; private set; }

        public void Configure(float follow, float verticalFollow, float width, Transform template, float bottom)
        {
            followX = follow;
            followY = verticalFollow;
            tileWidth = width;
            tileTemplate = template;
            contentBottom = bottom;
            basePosition = transform.position;
        }

        void Awake()
        {
            tiles.Clear();
            if (tileTemplate != null) tiles.Add(tileTemplate);
        }

        public void UpdateLayer(Camera cam, Vector2 cameraReference)
        {
            if (tileTemplate == null || cam == null) return;
            if (tiles.Count == 0) tiles.Add(tileTemplate);

            Vector3 camPos = cam.transform.position;
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            float x = ParallaxMath.LayerPosition(basePosition.x, camPos.x, cameraReference.x, followX);
            float y = ParallaxMath.LayerPosition(basePosition.y, camPos.y, cameraReference.y, followY);
            transform.position = new Vector3(x, y, transform.position.z);

            float viewLeft = camPos.x - halfWidth;
            int needed = ParallaxMath.TilesNeeded(halfWidth * 2f, tileWidth);
            while (tiles.Count < needed)
            {
                var clone = Instantiate(tileTemplate, transform);
                clone.name = tileTemplate.name + " (" + tiles.Count + ")";
                tiles.Add(clone);
            }

            int first = ParallaxMath.FirstTileIndex(viewLeft, x, tileWidth);
            for (int i = 0; i < tiles.Count; i++)
            {
                bool active = i < needed;
                if (tiles[i].gameObject.activeSelf != active) tiles[i].gameObject.SetActive(active);
                if (active) tiles[i].localPosition = new Vector3((first + i) * tileWidth, 0f, 0f);
            }

            ActiveTileCount = needed;
            CoveredLeft = x + first * tileWidth;
            CoveredRight = x + (first + needed) * tileWidth;
            CoveredBottom = y + contentBottom;
        }
    }
}
