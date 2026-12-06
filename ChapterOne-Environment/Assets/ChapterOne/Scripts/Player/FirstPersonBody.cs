using UnityEngine;

namespace ThatNight.ChapterOne
{
    [DefaultExecutionOrder(50)]
    public sealed class FirstPersonBody : MonoBehaviour
    {
        public Transform lowerBody;
        public ForestExploration explorer;
        public Transform flashlightModel, holdSocket;
        void OnEnable()
        {
            if (lowerBody) lowerBody.gameObject.SetActive(false);
            if (Application.isPlaying && !holdSocket)
            {
                holdSocket = new GameObject("Held item grip").transform;
                holdSocket.SetParent(transform, false);
                holdSocket.localPosition = new Vector3(0.24f, -0.25f, 0.48f);
            }
        }

        void LateUpdate()
        {
            if (lowerBody && lowerBody.gameObject.activeSelf)
            {
                lowerBody.gameObject.SetActive(false);
            }
        }
    }
}
