namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Preserves scene-interactable callback hooks for MotherNPC, FaceWashStation, and WeddingPreparationStation.
    /// Bridal preparation now runs seamlessly inside WakeUpAndDawnSection (Act 0 of the remastered opening film).
    /// </summary>
    public sealed partial class ChapterOneDirector
    {
        public void OnMotherTalkedLivingRoom()
        {
            if (currentScene == GameScene.Scene04_LivingRoom)
                JumpToWeddingCinematicPreview();
        }

        public void OnFaceWashComplete() { }

        public void OnPreparationStarted()
        {
            if (currentScene == GameScene.Scene05_Preparation)
                JumpToWeddingCinematicPreview();
        }
    }
}
