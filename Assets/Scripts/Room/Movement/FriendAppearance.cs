using Player;
using UnityEngine;

namespace Room.Movement
{
    // Dresses the friend in the room as a character the player didn't pick on the character select
    // screen, so the friend never looks the same as the player. Chapter1Flow shows and hides the friend.
    [RequireComponent(typeof(SpriteRenderer))]
    public class FriendAppearance : MonoBehaviour
    {
        [SerializeField] private PlayerCharacters characters;

        private void Awake()
        {
            var friend = characters != null ? characters.Friend : null;
            if (friend == null || friend.front == null) return;

            // With a PlayerMover the friend can walk, so it also needs the back view.
            var mover = GetComponent<PlayerMover>();
            if (mover != null) mover.SetSprites(friend.front, friend.Back);
            else GetComponent<SpriteRenderer>().sprite = friend.front;
        }
    }
}
