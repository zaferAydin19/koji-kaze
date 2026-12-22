using KojiKaze.Gameplay;
using KojiKaze.Player;
using UnityEngine;

namespace KojiKaze.Obstacles
{
    /// <summary>Bölüm bitiş noktası (graybox). Koji'nin ölüm alanı girince bölüm tamamlanır.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class FinishLine : MonoBehaviour
    {
        [SerializeField] LevelFlow levelFlow;

        public void Bind(LevelFlow flow) => levelFlow = flow;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<KojiHurtbox>() == null) return;
            if (levelFlow == null) levelFlow = FindAnyObjectByType<LevelFlow>();
            if (levelFlow != null) levelFlow.CompleteLevel();
        }
    }
}
