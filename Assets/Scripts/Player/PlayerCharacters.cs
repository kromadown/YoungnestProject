using System;
using System.Collections.Generic;
using UnityEngine;

namespace Player
{
    // The characters the player can pick on the character select screen, in order.
    // The main menu shows them; the room's player (PlayerAppearance) uses the picked one's sprites,
    // and the friend (FriendAppearance) uses one the player didn't pick.
    [CreateAssetMenu(fileName = "PlayerCharacters", menuName = "Player/Player Characters")]
    public class PlayerCharacters : ScriptableObject
    {
        [Serializable]
        public class Character
        {
            [Tooltip("Facing the camera. Also shown on the character select screen.")]
            public Sprite front;
            [Tooltip("Walking away from the camera. Leave empty to use the front sprite.")]
            public Sprite back;

            public Sprite Back => back != null ? back : front;
        }

        [SerializeField] private List<Character> characters = new();

        public IReadOnlyList<Character> All => characters;

        // The character the player picked, or the first one if the saved choice no longer exists.
        public Character Picked
        {
            get
            {
                if (characters.Count == 0) return null;
                return characters[PickedIndex];
            }
        }

        // A character the player didn't pick (the next one in the list after theirs), e.g. for the friend.
        // Null when there's only one character.
        public Character Friend =>
            characters.Count > 1 ? characters[(PickedIndex + 1) % characters.Count] : null;

        private int PickedIndex
        {
            get
            {
                var index = PlayerProfile.CharacterIndex;
                return index >= 0 && index < characters.Count ? index : 0;
            }
        }
    }
}
