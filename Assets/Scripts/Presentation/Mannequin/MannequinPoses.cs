using System;

namespace KojiKaze.Presentation.Mannequin
{
    /// <summary>
    /// Maket Koji'nin bir pozu: eklem açıları (derece, saat yönünün tersi +) ve kalça konumu.
    /// Bacak ve kollar aşağıyı gösterir; + açı uzvun ucunu ileri (sağa) taşır. Gövde için − açı öne eğilmedir.
    /// </summary>
    [Serializable]
    public struct MannequinPose
    {
        public float hipsX;
        public float hipsY;
        public float torso;
        public float head;
        public float legBack;
        public float legFront;
        public float armBack;
        public float armFront;

        public MannequinPose(float hipsX, float hipsY, float torso, float head, float legBack, float legFront,
            float armBack, float armFront)
        {
            this.hipsX = hipsX;
            this.hipsY = hipsY;
            this.torso = torso;
            this.head = head;
            this.legBack = legBack;
            this.legFront = legFront;
            this.armBack = armBack;
            this.armFront = armFront;
        }
    }

    /// <summary>
    /// Maket pozları. GEÇİCİ (Faz 04): gerçek Koji animasyonları değildir; animasyon hattını ve hissini test etmek
    /// için kaba pozlardır. Editor'daki klip üretici bu değerlerden AnimationClip oluşturur.
    /// </summary>
    public static class MannequinPoses
    {
        public const float StandHipsY = MannequinLayout.HipsY;

        // Koşu döngüsü (0, 0.25, 0.5, 0.75, 1): temas → geçiş → karşı temas → geçiş → temas.
        public static readonly MannequinPose RunContactA = new MannequinPose(0f, StandHipsY, -12f, 6f, -42f, 42f, 38f, -38f);
        public static readonly MannequinPose RunPassA = new MannequinPose(0f, StandHipsY + 0.045f, -14f, 4f, 0f, 0f, 0f, 0f);
        public static readonly MannequinPose RunContactB = new MannequinPose(0f, StandHipsY, -12f, 6f, 42f, -42f, -38f, 38f);
        public static readonly MannequinPose RunPassB = RunPassA;

        public static readonly MannequinPose Rise = new MannequinPose(0f, StandHipsY + 0.02f, -14f, 8f, -28f, 62f, -55f, 25f);
        public static readonly MannequinPose Apex = new MannequinPose(0f, StandHipsY, -6f, 2f, 8f, 38f, 40f, 70f);
        public static readonly MannequinPose Fall = new MannequinPose(0f, StandHipsY, -2f, 10f, -14f, 16f, 112f, 132f);

        // İniş: dizler kırık, gövde öne (squash ile birlikte), sonra koşu temas pozuna.
        public static readonly MannequinPose LandImpact = new MannequinPose(0f, StandHipsY - 0.12f, -26f, 12f, -24f, 30f, 45f, -30f);

        // Top pozu (yerde takla ve takla ortası). Yükseklik ~0,8 birim; dönüş merkezine yakın.
        // Gövde öne kıvrık, baş içeri, dizler göğse (tek parçalı bacaklar yukarı-ileri katlanır), kollar dizlere sarılı.
        public static readonly MannequinPose Tuck = new MannequinPose(-0.18f, 0.28f, -62f, -38f, 138f, 150f, 120f, 150f);

        public static readonly MannequinPose Dead = new MannequinPose(0f, StandHipsY - 0.14f, 22f, 18f, -10f, 30f, 120f, 150f);
    }

    /// <summary>Maket Koji ölçüleri ve parça yolları (ART_PIPELINE.md §3). Tümü birim, ayak pivotu (0,0).</summary>
    public static class MannequinLayout
    {
        public const float HipsY = 0.68f;
        public const float LegLength = 0.68f;
        public const float TorsoLength = 0.44f;
        public const float ShoulderY = 0.38f;
        public const float ArmLength = 0.46f;

        // Animator'ın Rig nesnesine göre yollar.
        public const string Hips = "Hips";
        public const string LegBack = "Hips/LegBack";
        public const string LegFront = "Hips/LegFront";
        public const string Torso = "Hips/Torso";
        public const string ArmBack = "Hips/Torso/ArmBack";
        public const string ArmFront = "Hips/Torso/ArmFront";
        public const string Head = "Hips/Torso/Neck/Head";
    }
}
