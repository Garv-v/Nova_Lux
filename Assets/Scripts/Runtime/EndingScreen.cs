using System;
using System.Collections.Generic;
using System.Linq;
using NovaLux.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NovaLux
{
    internal class EndingScreen : MonoBehaviour
    {
        IReadOnlyList<Ending> _endings;
        int _index;
        bool _chosen;

        internal static void Show(IReadOnlyList<Ending> endings)
        {
            var canvas = UiKit.NewScreenCanvas("EndingScreen", null, 910);
            var screen = canvas.gameObject.AddComponent<EndingScreen>();
            screen._endings = endings;
            screen.Render();
        }

        void Render()
        {
            while (_index < _endings.Count && _chosen && IsChoice(_endings[_index])) _index++;
            if (_index == _endings.Count)
            {
                ResetView();
                AddLabel(Loc.Get("ending.title"));
                AddButton(Loc.Get("pause.title"), -110, () =>
                {
                    GameSession.Clear();
                    SceneManager.LoadScene(SceneNames.Title);
                });
                return;
            }

            if (IsChoice(_endings[_index]))
            {
                ResetView();
                AddLabel(Loc.Get("ending.choose"));
                var choices = _endings.Where(IsChoice).ToArray();
                for (int i = 0; i < choices.Length; i++)
                {
                    var choice = choices[i];
                    AddButton(Label(choice), -50 - i * 75, () =>
                    {
                        _chosen = true;
                        ShowEnding(choice);
                    });
                }
                return;
            }

            ShowEnding(_endings[_index]);
        }

        void ShowEnding(Ending ending)
        {
            ResetView();
            AddLabel(Label(ending));
            AddButton(Loc.Get("ending.continue"), -110, () => { _index++; Render(); });
        }

        void ResetView()
        {
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            UiKit.NewPanel(transform, "Background", Color.black);
        }

        static bool IsChoice(Ending ending) => ending.Kind == EndingKind.Heroine || ending.Kind == EndingKind.Harem;

        static string Label(Ending ending)
        {
            var label = Loc.Get("ending." + ending.Kind.ToString().ToLowerInvariant());
            if (ending.Kind is EndingKind.Heroine or EndingKind.Ntr)
            {
                var name = Loc.Get("heroine." + ending.Heroine.ToString().ToLowerInvariant() + ".name");
                return string.Format(label, name);
            }
            return label;
        }
        void AddLabel(string label)
        {
            var text = UiKit.NewLabel(transform, "EndingTitle", label, 54, TextAlignmentOptions.Center);
            text.color = Color.white;
            UiKit.Place(text.rectTransform, new Vector2(0, 125), new Vector2(800, 100));
        }

        void AddButton(string text, float y, Action action)
        {
            var button = UiKit.NewChipButton(transform, "EndingAction", text, new Vector2(0, y),
                new Vector2(340, 64), 30, false);
            button.onClick.AddListener(() => { if (!ScreenFade.Busy) action(); });
        }
    }
}
