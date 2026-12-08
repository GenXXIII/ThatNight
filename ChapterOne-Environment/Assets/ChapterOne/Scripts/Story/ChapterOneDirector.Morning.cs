namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Preserves scene-interactable callback hooks for NokiaHandPhone and bedroom HingedOpening.
    /// The full Wake-Up Shock -> Brother's Call -> Bridal Mirror sequence now runs as a unified
    /// cinema opening inside WakeUpAndDawnSection (zero chore gameplay interruption).
    /// </summary>
    public sealed partial class ChapterOneDirector
    {
        public void OnPhoneCallComplete()
        {
            if (currentScene == GameScene.Scene02_WakingUpAndPhone)
                JumpToWeddingCinematicPreview();
        }

        public void OnBedroomDoorOpened()
        {
            if (currentScene == GameScene.Scene03_MotherCallsDoor)
                JumpToWeddingCinematicPreview();
        }
    }
}
