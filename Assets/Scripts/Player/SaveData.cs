using MainMenu;
using Story;

namespace Player
{
    // The player's whole save: name, character, money, finished chapters and remembered story choices.
    public static class SaveData
    {
        // A save exists once the player has entered a name, picked a character or started a chapter.
        // (The name entry can be turned off, so a name alone isn't enough to tell.)
        public static bool HasSave =>
            PlayerProfile.HasName || PlayerProfile.HasCharacter || ChapterProgress.HasStarted;

        // Deletes the whole save, e.g. when the player starts a new game.
        public static void DeleteAll()
        {
            PlayerProfile.ClearName();
            PlayerProfile.ClearCharacter();
            PlayerProfile.ClearMoney();
            ChapterProgress.ClearAll();
            StoryChoices.ClearAll();
        }
    }
}
