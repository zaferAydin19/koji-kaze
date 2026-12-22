namespace KojiKaze.Player.Input
{
    public enum IntentType
    {
        Tap,
        SwipeDown
    }

    /// <summary>
    /// Girdi katmanının çıktısı: ham dokunuşlardan çıkarılmış oyuncu niyeti.
    /// Hareket sistemi dokunuşların nasıl algılandığını bilmez, yalnızca niyetleri görür.
    /// </summary>
    public readonly struct InputIntent
    {
        public readonly IntentType Type;

        /// <summary>Niyetin algılandığı an (Time.unscaledTime).</summary>
        public readonly float Time;

        /// <summary>
        /// OD-26 Seçenek A: bu aşağı kaydırma, aynı parmağın az önceki dokunuşuyla başlayan zıplamayı
        /// yerde taklaya dönüştürmeli.
        /// </summary>
        public readonly bool ConvertsPreviousTap;

        public InputIntent(IntentType type, float time, bool convertsPreviousTap = false)
        {
            Type = type;
            Time = time;
            ConvertsPreviousTap = convertsPreviousTap;
        }

        public override string ToString() =>
            ConvertsPreviousTap ? $"{Type} (dönüştürme) @ {Time:F3}" : $"{Type} @ {Time:F3}";
    }
}
