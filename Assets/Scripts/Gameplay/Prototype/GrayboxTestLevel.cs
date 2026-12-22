using KojiKaze.Obstacles;
using UnityEngine;

namespace KojiKaze.Gameplay.Prototype
{
    /// <summary>
    /// GEÇİCİ (Faz 03): hareket testi için düz parkur. Gerçek bölüm değildir.
    /// Zemin üst yüzeyi y = 0. Varsayılan değerlerle: koşu 8 birim/sn, Koji 0,8 x 1,6, yerde takla 0,8 yüksek.
    ///
    /// Sıra (x):
    ///   0     başlangıç, ısınma koşusu
    ///   18    diken            → zıpla
    ///   30    alçak engel      → yerde takla
    ///   42    diken, 50 alçak engel (ritim)
    ///   60–63,5  çukur         → zıpla
    ///   74–84 yükseltilmiş platform (1,4) → üstüne zıpla; yan yüzüne çarpmak ölüm
    ///   96–106 alçak tünel (10 birim, bir yerde takladan uzun) → zincirleme yerde takla / otomatik uzama
    ///   116, 124 dikenler      → zıplama + takla (flip) denemesi
    ///   134 diken + 143 alçak engel → zıpla, inince yerde takla
    ///   152 bitiş
    /// </summary>
    public static class GrayboxTestLevel
    {
        public const float LowObstacleBottom = 1.1f;
        public const float LowObstacleTop = 6f;
        public const float SpikeSize = 0.9f;

        public static readonly Vector2 SpawnPoint = new Vector2(0f, 0.05f);
        public const float KillY = -6f;

        public static void Build(Transform root, Sprite square, LevelFlow flow)
        {
            // Zemin
            Solid(root, square, "Ground_A", -20f, 60f);
            Solid(root, square, "Ground_B", 63.5f, 175f);

            // Yükseltilmiş platform
            var (pc, ps) = GrayboxFactory.FromEdges(74f, 0f, 84f, 1.4f);
            GrayboxFactory.CreateSolid("Platform_1", root, pc, ps, GrayboxFactory.PlatformColor, square);

            Spike(root, square, "Spike_1", 18f);
            Low(root, square, "Low_1", 30f, 1.2f);
            Spike(root, square, "Spike_2", 42f);
            Low(root, square, "Low_2", 50f, 1.2f);
            Low(root, square, "Tunnel_1", 101f, 10f);
            Spike(root, square, "Spike_3", 116f);
            Spike(root, square, "Spike_4", 124f);
            Spike(root, square, "Spike_5", 134f);
            Low(root, square, "Low_3", 143f, 1.2f);

            var (fc, fs) = GrayboxFactory.FromEdges(152f, 0f, 153f, 8f);
            GrayboxFactory.CreateFinish(root, fc, fs, square, flow);
        }

        static void Solid(Transform root, Sprite square, string name, float left, float right)
        {
            var (c, s) = GrayboxFactory.FromEdges(left, -3f, right, 0f);
            GrayboxFactory.CreateSolid(name, root, c, s, GrayboxFactory.GroundColor, square);
        }

        static void Spike(Transform root, Sprite square, string name, float x)
        {
            var (c, s) = GrayboxFactory.FromEdges(x - SpikeSize * 0.5f, 0f, x + SpikeSize * 0.5f, SpikeSize);
            GrayboxFactory.CreateHazard(name, root, c, s, HazardKind.Ground, square);
        }

        static void Low(Transform root, Sprite square, string name, float x, float width)
        {
            var (c, s) = GrayboxFactory.FromEdges(x - width * 0.5f, LowObstacleBottom, x + width * 0.5f, LowObstacleTop);
            GrayboxFactory.CreateHazard(name, root, c, s, HazardKind.Low, square);
        }
    }
}
