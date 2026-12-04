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
            ["weekday.mon"] = new[] { "월", "月" },
            ["weekday.tue"] = new[] { "화", "火" },
            ["weekday.wed"] = new[] { "수", "水" },
            ["weekday.thu"] = new[] { "목", "木" },
            ["weekday.fri"] = new[] { "금", "金" },
            ["weekday.sat"] = new[] { "토", "土" },
            ["weekday.sun"] = new[] { "일", "日" },
            ["hud.mustSleep"] = new[] { "이제 자야 한다", "そろそろ寝よう" },

            ["action.rest"] = new[] { "쉬기", "休む" },
            ["action.bed"] = new[] { "침대", "ベッド" },
            ["action.sleep"] = new[] { "자기", "眠る" },
            ["action.sleepBlocked"] = new[] { "대기 중인 장면을 먼저 확인하세요.", "先に待機中のシーンを確認してください。" },
            ["action.confirmTalk"] = new[] { "안부 묻기", "近況を聞く" },
            ["action.cancelTalk"] = new[] { "취소", "キャンセル" },
            ["action.talk"] = new[] { "대화", "会話" },
            ["action.gift"] = new[] { "선물", "贈り物" },
            ["action.promise"] = new[] { "약속", "約束" },
            ["action.cutscene"] = new[] { "컷신 보기", "シーンを見る" },
            ["action.witness"] = new[] { "목격 보기", "目撃シーンを見る" },
            ["action.greeting"] = new[] { "{0}와 가볍게 인사를 나눴다.", "{0}と軽く挨拶した。" },
            ["action.slot.morning"] = new[] { "아침", "朝" },
            ["action.slot.noon"] = new[] { "점심", "昼" },
            ["action.slot.evening"] = new[] { "저녁", "夜" },
            ["action.slot.dawn"] = new[] { "새벽", "明け方" },
            ["heroine.childhood.name"] = new[] { "소꿉친구", "幼なじみ" },
            ["heroine.neighbor.name"] = new[] { "선배", "先輩" },
            ["heroine.junior.name"] = new[] { "후배", "後輩" },
            ["heroine.fourth.name"] = new[] { "갸루", "ギャル" },
            ["ending.title"] = new[] { "엔딩", "エンディング" },
            ["ending.choose"] = new[] { "엔딩 선택", "エンディング選択" },
            ["ending.continue"] = new[] { "계속", "続ける" },
            ["ending.heroine"] = new[] { "{0} 엔딩", "{0}エンド" },
            ["ending.ntr"] = new[] { "NTR 엔딩 · {0}", "NTRエンド・{0}" },
            ["ending.harem"] = new[] { "하렘 엔딩", "ハーレムエンド" },
            ["ending.normal"] = new[] { "노멀 엔딩", "ノーマルエンド" },
            ["ending.superbad"] = new[] { "슈퍼 배드 엔딩", "スーパーバッドエンド" },
            ["ending.bad"] = new[] { "배드 엔딩", "バッドエンド" },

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
