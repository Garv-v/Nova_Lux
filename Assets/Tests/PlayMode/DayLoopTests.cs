using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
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
            Assert.IsNull(GameObject.Find("TalkChildhood"));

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
