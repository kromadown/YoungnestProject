using TMPro;
using UnityEngine;
using Player;

namespace Room.UI
{
    public class RoomHUD : MonoBehaviour
    {
        [SerializeField] TMP_Text dayText;
        [SerializeField, Min(1)] int day = 1;
        [SerializeField] string dayFormat = "Day {0}";
        [SerializeField] TMP_Text moneyText;
        [SerializeField] string moneyFormat = "{0:N0}kr";

        void OnEnable()
        {
            PlayerProfile.MoneyChanged += ShowMoney;
            ShowDay();
            ShowMoney(PlayerProfile.Money);
        }

        void OnDisable()
        {
            PlayerProfile.MoneyChanged -= ShowMoney;
        }

        public void SetDay(int value)
        {
            day = Mathf.Max(1, value);
            ShowDay();
        }

        void ShowDay()
        {
            if (dayText == null) return;
            dayText.text = string.Format(dayFormat, day);
        }

        void ShowMoney(int amount)
        {
            if (moneyText == null) return;
            moneyText.text = string.Format(System.Globalization.CultureInfo.InvariantCulture, moneyFormat, amount);
        }
    }
}
