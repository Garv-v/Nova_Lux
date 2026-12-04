using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NovaLux
{
    public class DayHud : MonoBehaviour
    {
        static readonly string[] Weekdays = { "mon", "tue", "wed", "thu", "fri", "sat", "sun" };
        LocText _date;
        GameObject _mustSleep;
        readonly Image[] _slots = new Image[4];

        internal static void Create()
        {
            var canvas = UiKit.NewScreenCanvas("DayHud", null, 150);
            var hud = canvas.gameObject.AddComponent<DayHud>();
            hud.Build();
            hud.Refresh();
        }

        internal static string DateText(int day)
        {
            return string.Format(Loc.Get("hud.date"), DateArgs(day));
        }

        static object[] DateArgs(int day) => new object[] { day, Loc.Get("weekday." + Weekdays[(day - 1) % Weekdays.Length]) };

        void Build()
        {
            var date = UiKit.NewLabel(transform, "Date", "", UiTheme.Current.fontSize, TextAlignmentOptions.Left);
            UiKit.Place(date.rectTransform, new Vector2(-690, 466), new Vector2(420, 60));
            date.color = Color.white;
            _date = date.GetComponent<LocText>();
            _date.Args = () => DateArgs(GameSession.Current?.State.day ?? 1);
            _date.Key = "hud.date";
            for (int i = 0; i < _slots.Length; i++)
            {
                var chip = UiKit.NewCard(transform, "Slot" + (i + 1),
                    new Vector2(-875 + 44 * i, 407), new Vector2(30, 30));
                chip.raycastTarget = false;
                _slots[i] = chip;
            }

            var message = UiKit.NewLabel(transform, "MustSleep", "", UiTheme.Current.fontSize, TextAlignmentOptions.Left);
            UiKit.Place(message.rectTransform, new Vector2(-690, 350), new Vector2(420, 60));
            message.color = Color.white;
            message.GetComponent<LocText>().Key = "hud.mustSleep";
            _mustSleep = message.gameObject;
        }

        void OnEnable()
        {
            GameSession.Changed += Refresh;
        }

        void OnDisable()
        {
            GameSession.Changed -= Refresh;
        }

        void Refresh()
        {
            var game = GameSession.Current;
            if (_date == null || game == null) return;

            _date.Refresh();
            for (int i = 0; i < _slots.Length; i++)
                _slots[i].color = new Color(1f, 1f, 1f, i < game.State.slotsUsed ? 0.25f : 1f);
            _mustSleep.SetActive(game.SlotsLeft == 0);
        }
    }
}
