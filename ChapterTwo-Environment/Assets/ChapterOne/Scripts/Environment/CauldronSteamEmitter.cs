using ThatNight.ChapterOne.Cinematic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Attaches soft rising billboard steam wisps to the outdoor Cambodian banquet cauldron during Play Mode
    /// (recreating the warm smoking cauldron kitchen from House-Wedding-Reference.png).
    /// </summary>
    public sealed class CauldronSteamEmitter : MonoBehaviour
    {
        public int puffCount = 18;
        public float riseSpeed = 0.22f;
        public float riseHeight = 1.95f;
        public float puffSize = 0.56f;
        public float alpha = 0.22f;

        void Start()
        {
            if (GetComponent<CeremonialSmokeDrift>() != null) return;
            var drift = gameObject.AddComponent<CeremonialSmokeDrift>();
            drift.Init(puffCount, Vector3.up, riseSpeed, riseHeight, puffSize, alpha);
        }
    }
}
