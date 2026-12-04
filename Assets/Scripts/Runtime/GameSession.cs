using System;
using System.Collections.Generic;
using NovaLux.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NovaLux
{
    public static class GameSession
    {
        public static Game Current { get; private set; }
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Current = null;
            Changed = null;
            SceneManager.sceneLoaded -= EnsureHallwaySession;
            SceneManager.sceneLoaded += EnsureHallwaySession;
        }

        static void EnsureHallwaySession(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != SceneNames.Hallway) return;
            if (Current == null) StartNew();
            DayHud.Create();
        }

        public static void StartNew()
        {
            var balance = new Balance();
            Current = new Game(Game.NewGame(balance), balance);
            Changed?.Invoke();
        }

        public static void Clear()
        {
            Current = null;
            Changed?.Invoke();
        }

        internal static IReadOnlyList<DomainEvent> Execute(Func<Game, IReadOnlyList<DomainEvent>> command)
        {
            var events = command(Current);
            Changed?.Invoke();
            return events;
        }
    }
}
