using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed class WeddingPreparationStation : WorldInteractable
    {
        public override string Prompt => "[Left Click] Sit at Dressing Table";
        public override bool CanUse => ChapterOneDirector.Instance &&
            ChapterOneDirector.Instance.currentScene == GameScene.Scene05_Preparation &&
            (FaceWashStation.Instance == null || FaceWashStation.Instance.washCount >= FaceWashStation.RequiredWashes);

        public override void Use(PlayerInteraction player)
        {
            if (CanUse) ChapterOneDirector.Instance.OnPreparationStarted();
        }
    }
}
