using System;
using System.Collections.Generic;
using UnityEngine;

namespace NovaLux
{
    // 설정 파일에는 정수로 저장되므로 순서를 바꾸지 않는다.
    public enum Language { Ko = 0, Ja = 1 }

    // 자체 문자열 표. 키마다 {한국어, 일본어} 순서. 새 화면의 문자열은 여기에 키를 더한다.
    // 현재 언어는 Settings가 보관하고, Set으로 바꾸면 저장하고 Changed를 알린다.
    public static class Loc
    {
        static readonly Dictionary<string, string[]> Table = new()
        {
            ["title.newGame"] = new[] { "새로 시작", "はじめから" },
            ["title.continue"] = new[] { "이어하기", "つづきから" },
            ["title.gallery"] = new[] { "갤러리", "ギャラリー" },
            ["title.settings"] = new[] { "환경설정", "設定" },
            ["title.quit"] = new[] { "종료", "終了" },

            ["gallery.title"] = new[] { "갤러리", "ギャラリー" },
            ["gallery.close"] = new[] { "닫기", "閉じる" },

            ["settings.bgm"] = new[] { "BGM", "BGM" },
            ["settings.sfx"] = new[] { "효과음", "効果音" },
            ["settings.voice"] = new[] { "보이스", "ボイス" },
            ["settings.textSpeed"] = new[] { "텍스트 속도", "テキスト速度" },
            ["settings.autoSpeed"] = new[] { "자동 진행", "オート速度" },
            ["settings.displayMode"] = new[] { "화면 모드", "画面モード" },
            ["settings.fullscreen"] = new[] { "전체화면", "フルスクリーン" },
            ["settings.windowed"] = new[] { "창모드", "ウィンドウ" },
            ["settings.resolution"] = new[] { "해상도", "解像度" },
            ["settings.language"] = new[] { "언어", "言語" },
            ["settings.close"] = new[] { "닫기", "閉じる" },

            ["pause.resume"] = new[] { "계속하기", "続ける" },
            ["pause.save"] = new[] { "저장", "セーブ" },
            ["pause.load"] = new[] { "불러오기", "ロード" },
            ["pause.settings"] = new[] { "환경설정", "設定" },
            ["pause.title"] = new[] { "타이틀로", "タイトルへ" },

            ["hud.date"] = new[] { "{0}일차 ({1})", "{0}日目（{1}）" },
            ["hud.weekday.0"] = new[] { "월", "月" },
            ["hud.weekday.1"] = new[] { "화", "火" },
            ["hud.weekday.2"] = new[] { "수", "水" },
            ["hud.weekday.3"] = new[] { "목", "木" },
            ["hud.weekday.4"] = new[] { "금", "金" },
            ["hud.weekday.5"] = new[] { "토", "土" },
            ["hud.weekday.6"] = new[] { "일", "日" },
            ["hud.mustSleep"] = new[] { "이제 자야 한다", "そろそろ寝よう" },

            ["hallway.enter"] = new[] { "입장", "入る" },
            ["room.mine"] = new[] { "내 방", "自分の部屋" },
            ["room.neighbor"] = new[] { "옆집", "隣の部屋" },
            ["room.interact"] = new[] { "상호작용 (준비 중)", "インタラクト（準備中）" },
            ["room.exit"] = new[] { "나가기", "出る" },
        };

        // 언어 선택 칩은 어느 언어 모드에서도 자기 언어 이름으로 보인다.
        public static readonly string[] LanguageNames = { "한국어", "日本語" };

        public static IEnumerable<string> Keys => Table.Keys;

        public static event Action Changed;

        public static Language Current => Settings.Current.language;

        public static string Get(string key)
        {
            if (!Table.TryGetValue(key, out var values))
            {
                Debug.LogWarning($"문자열 표에 없는 키: {key}");
                return key;
            }
            return values[(int)Current];
        }

        public static void Set(Language language)
        {
            if (language == Current) return;
            Settings.Set(d => d.language = language);
            Changed?.Invoke();
        }
    }
}
