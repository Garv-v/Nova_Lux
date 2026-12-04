using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NovaLux.Tests
{
    public class DayLoopTests : UiTestFixture
    {
        public override void Setup()
        {
            base.Setup();
            UseTempSettingsFile();
            GameSession.Clear();
            Time.captureDeltaTime = 1f / 30f;
        }

        public override void TearDown()
        {
            Time.captureDeltaTime = 0f;
            GameSession.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator SpendingFourSlotsAndSleepingRestoresSlotsAndKeepsLocalizedDay()
        {
            Loc.Set(Language.Ko);
            yield return LoadHallway();
            yield return EnterRoom("neighbor");
            for (var i = 0; i < 3; i++)
            {
                yield return Click(FindButton("TalkChildhood"));
                yield return Click(FindButton("ConfirmTalk"));
            }
            Assert.AreEqual(3, UsedSlots());
            Assert.IsFalse(FindButton("TalkUnavailable").interactable);

            yield return Tap(Keyboard.upArrowKey);
            yield return WaitUntil(() => Object.FindFirstObjectByType<RoomScreen>() == null && !ScreenFade.Busy, 120, "방 퇴장");
            yield return EnterRoom("mine");
            yield return Click(FindButton("Rest"));
            Assert.AreEqual(4, UsedSlots());
            Assert.IsNotNull(GameObject.Find("MustSleep"));

            yield return Click(FindButton("Bed"));
            yield return Click(FindButton("Sleep"));
            yield return WaitUntil(() => !ScreenFade.Busy, 120, "날짜 전환");
            Assert.AreEqual("2일차 (화)", DateLabel());
            Assert.AreEqual(0, UsedSlots());

            Loc.Set(Language.Ja);
            Assert.AreEqual("2日目（火）", DateLabel());
        }

        [UnityTest]
        public IEnumerator PauseAndFadeBlockRoomActionsAndSleep()
        {
            yield return LoadHallway();
            yield return EnterRoom("neighbor");
            yield return Click(FindButton("TalkChildhood"));
            var talk = FindButton("ConfirmTalk");
            yield return Tap(Keyboard.escapeKey);
            Assert.IsTrue(PauseMenu.IsOpen);
            DispatchPointerClick(talk);
            Assert.AreEqual(0, UsedSlots());
            yield return Tap(Keyboard.escapeKey);
            Assert.IsFalse(PauseMenu.IsOpen);

            ScreenFade.Run(null);
            DispatchPointerClick(talk);
            Assert.AreEqual(0, UsedSlots());
            yield return WaitUntil(() => !ScreenFade.Busy, 120, "행동 테스트 페이드");

            yield return Tap(Keyboard.upArrowKey);
            yield return WaitUntil(() => Object.FindAnyObjectByType<RoomScreen>() == null && !ScreenFade.Busy,
                120, "방 퇴장");
            yield return EnterRoom("mine");
            yield return Click(FindButton("Bed"));
            var sleep = FindButton("Sleep");
            yield return Tap(Keyboard.escapeKey);
            Assert.IsTrue(PauseMenu.IsOpen);
            DispatchPointerClick(sleep);
            Assert.IsFalse(ScreenFade.Busy);
            yield return Tap(Keyboard.escapeKey);

            var transitions = 0;
            ScreenFade.Run(() => transitions++);
            DispatchPointerClick(sleep);
            yield return Tap(Keyboard.escapeKey);
            Assert.IsFalse(PauseMenu.IsOpen);
            yield return WaitUntil(() => !ScreenFade.Busy, 120, "수면 테스트 페이드");
            Assert.AreEqual(1, transitions);
            Assert.AreEqual(0, UsedSlots());
            StringAssert.StartsWith("1", DateLabel());
        }

        static void DispatchPointerClick(Button button)
        {
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
        }

        IEnumerator EnterRoom(string id)
        {
            var walker = Object.FindFirstObjectByType<HallwayWalker>();
            var door = Object.FindObjectsByType<Door>().Single(d => d.Id == id);
            var position = walker.transform.position;
            position.x = door.X;
            walker.transform.position = position;
            yield return null;
            yield return Tap(Keyboard.upArrowKey);
            yield return WaitUntil(() => Object.FindFirstObjectByType<RoomScreen>() != null && !ScreenFade.Busy,
                120, "방 입장");
        }

        static int UsedSlots() => GameObject.Find("DayHud").GetComponentsInChildren<Image>()
            .Count(image => image.name.StartsWith("Slot") && image.color.a < 1f);

        static string DateLabel() => GameObject.Find("DayHud").transform.Find("Date").GetComponent<TMP_Text>().text;
    }
}
