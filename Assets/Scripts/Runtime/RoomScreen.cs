using System;
using System.Collections;
using System.Linq;
using NovaLux.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NovaLux
{
    // 방 임시 화면. 복도 씬 위에 덮이는 오버레이라 닫으면 복도가 그대로 남는다.
    // 상호작용 자리는 표시만 한다. 동작과 행동력 소모는 이번 범위가 아니다.
    // 실제 방 화면이 생기면 Open 안쪽만 바꾼다.
    public class RoomScreen : MonoBehaviour
    {
        Door _door;
        Action _onExit;
        Action _closeRoom;
        InputAction _exit;
        Transform _actions;
        TMP_Text _conversation;
        bool _bedOpen;
        HeroineId? _talkChoice;


        public Door Door => _door;

        public static RoomScreen Open(Door door, Action onExit, Action closeRoom = null)
        {
            var room = UiKit.NewScreenCanvas("RoomScreen", null, 100).gameObject.AddComponent<RoomScreen>();
            room._door = door;
            room._onExit = onExit;
            room._closeRoom = closeRoom;
            room.Build();
            return room;
        }

        void Build()
        {
            var theme = UiTheme.Current;

            UiKit.EnsureEventSystem(transform);

            var scrim = UiKit.NewPanel(transform, "Scrim", theme.scrimColor);
            scrim.raycastTarget = true;
            UiKit.NewCard(transform, "Card", new Vector2(0f, theme.cardOffsetY), theme.cardSize);

            var title = UiKit.NewLabel(transform, "Title", "", theme.fontSize, TextAlignmentOptions.Center);
            title.GetComponent<LocText>().Key = "room." + _door.Id;
            UiKit.Place(title.rectTransform, new Vector2(0f, theme.galleryTitleY), theme.galleryTitleSize);

            _actions = new GameObject("Actions", typeof(RectTransform)).transform;
            _actions.SetParent(transform, false);
            UiKit.Stretch((RectTransform)_actions);
            RefreshActions();
            var exit = UiKit.NewChipButton(transform, "Exit", "", new Vector2(0f, theme.galleryCloseY),
                theme.closeButtonSize, theme.fontSize, false);
            exit.GetComponentInChildren<LocText>().Key = "room.exit";
            exit.onClick.AddListener(RequestExit);
            // 자동 이동이 다른 대상으로 새지 않게 한다.
            exit.navigation = new Navigation { mode = Navigation.Mode.None };
            EventSystem.current.SetSelectedGameObject(exit.gameObject);

            _exit = new InputAction("Exit");
            _exit.AddBinding("<Keyboard>/upArrow");
            _exit.AddBinding("<Keyboard>/w");
            _exit.Enable();
        }

        void Update()
        {
            if (!PauseMenu.IsOpen && _exit.WasPressedThisFrame()) RequestExit();
        }

        void OnDestroy()
        {
            _exit?.Disable();
            _exit?.Dispose();
        }

        void RefreshActions()
        {
            foreach (Transform child in _actions)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            var game = GameSession.Current;
            if (game == null) return;
            if (_door.Id == "neighbor")
            {
                _conversation = UiKit.NewLabel(_actions, "Conversation", "", 25, TextAlignmentOptions.Center);
                UiKit.Place(_conversation.rectTransform, new Vector2(0, -145), new Vector2(690, 44));
                for (var id = HeroineId.Childhood; id <= HeroineId.Fourth; id++)
                    AddHeroine(game, id);

                if (!NeighborTimetable.IsPresent(game.CurrentSlot))
                    AddAction("TalkUnavailable", "action.talk", 0, 85, false, null);

                if (_talkChoice is HeroineId choice && game.CanTalk(choice))
                {
                    AddAction("ConfirmTalk", "action.confirmTalk", -90, -150, true, () =>
                    {
                        _talkChoice = null;
                        Execute(g => g.Talk(choice));
                    });
                    AddAction("CancelTalk", "action.cancelTalk", 90, -150, true, () =>
                    {
                        _talkChoice = null;
                        RefreshActions();
                    });
                }
            }
            else if (_door.Id == "mine")
            {
                AddAction("Rest", "action.rest", -180, 85, game.CanRest, () => Execute(g => g.Rest()));
                AddAction("Bed", "action.bed", 0, 85, true, () =>
                {
                    _bedOpen = !_bedOpen;
                    RefreshActions();
                });
                if (_bedOpen)
                {
                    for (var slot = Slot.Noon; slot <= Slot.Dawn; slot++)
                    {
                        if (!game.CanSkipTo(slot)) continue;
                        var target = slot;
                        AddAction("Skip" + target, "action.slot." + target.ToString().ToLowerInvariant(), ((int)target - 2) * 175, 15,
                            true, () => { _bedOpen = false; Execute(g => g.SkipTo(target)); });
                    }
                    AddAction("Sleep", "action.sleep", 0, -55, game.CanSleep, Sleep);
                    if (!game.CanSleep)
                    {
                        var reason = UiKit.NewLabel(_actions, "SleepBlocked", "", 24,
                            TextAlignmentOptions.Center);
                        reason.GetComponent<LocText>().Key = "action.sleepBlocked";
                        reason.GetComponent<LocText>().Key = "action.sleepBlocked";
                        UiKit.Place(reason.rectTransform, new Vector2(0, -110), new Vector2(600, 44));
                    }
                }
            }
        }

        void AddHeroine(Game game, HeroineId id)
        {
            var name = "heroine." + id.ToString().ToLowerInvariant() + ".name";
            var heroine = game.State.heroines[(int)id];
            var y = 135 - (int)id * 76;
            if (NeighborTimetable.IsPresent(game.CurrentSlot))
            {
                AddAction("Heroine" + id, name, -350, y, true, () =>
                {
                    var dialogue = _conversation.GetComponent<LocText>();
                    dialogue.Args = () => new object[] { Loc.Get(name) };
                    dialogue.Key = "action.greeting";
                });
                AddAction("Talk" + id, "action.talk", -175, y, game.CanTalk(id), () =>
                {
                    _talkChoice = id;
                    RefreshActions();
                });
                AddAction("Gift" + id, "action.gift", 0, y, game.CanGift(id), () => Execute(g => g.Gift(id)));
                if (heroine.lover)
                    AddAction("Promise" + id, "action.promise", 175, y, game.CanPromise(id), () => Execute(g => g.Promise(id)));
            }

            if (heroine.pendingAffectionBand != 0)
                AddAction("Cutscene" + id, "action.cutscene", 350, y, true,
                    () => Execute(g => g.StartCutscene(id, heroine.pendingAffectionBand)));
            else if (!game.State.heroines.Any(h => h.pendingAffectionBand != 0))
            {
                if (heroine.releasedCorruptionBand != 0)
                    AddAction("Corruption" + id, "action.cutscene", 350, y, true,
                        () => Execute(g => g.StartCorruptionCutscene(id, heroine.releasedCorruptionBand)));
                else if (heroine.tiltPending)
                    AddAction("Witness" + id, "action.witness", 350, y, true, () => Execute(g => g.StartWitness(id)));
            }
        }

        void AddAction(string id, string label, float x, float y, bool available, Action action)
        {
            var button = UiKit.NewChipButton(_actions, id, "", new Vector2(x, y), new Vector2(155, 52), 26, false);
            button.GetComponentInChildren<LocText>().Key = label;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.interactable = available;
            var trigger = button.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(data =>
            {
                if (data is PointerEventData { button: PointerEventData.InputButton.Left }
                    && button.IsInteractable() && !PauseMenu.IsOpen && !ScreenFade.Busy)
                    action();
            });
            trigger.triggers.Add(click);
        }

        void Execute(Func<Game, System.Collections.Generic.IReadOnlyList<DomainEvent>> command)
        {
            GameSession.Execute(command);
            RefreshActions();
        }

        void Sleep() => ScreenFade.Run(null, ChangeDay);

        IEnumerator ChangeDay()
        {
            var events = GameSession.Execute(game => game.Sleep());
            if (events.Any(e => e.Kind == DomainEventKind.EndingsReady))
            {
                EndingScreen.Show(GameSession.Current.JudgeEndings());
                yield break;
            }

            var canvas = UiKit.NewScreenCanvas("DateTransition", null, 910);
            var date = UiKit.NewLabel(canvas.transform, "Date", DayHud.DateText(GameSession.Current.State.day),
                64, TextAlignmentOptions.Center);
            date.color = Color.white;
            UiKit.Place(date.rectTransform, Vector2.zero, new Vector2(800, 110));
            const float duration = 0.9f;
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                var y = Mathf.Lerp(-75f, 75f, elapsed / duration);
                date.rectTransform.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
            Destroy(canvas.gameObject);
            _closeRoom?.Invoke();
        }

        void RequestExit() => _onExit?.Invoke();
    }
}
