using System;
using UnityEngine;
namespace ArcaneRush
{
    public enum GameAction { MoveForward, MoveBackward, MoveLeft, MoveRight, Sprint, Jump, Dodge, PrimarySpell, SecondarySpell, SpellWheel, Blink }
    public static class GameKeyBindings
    {
        public static readonly GameAction[] Actions = { GameAction.MoveForward, GameAction.MoveBackward, GameAction.MoveLeft, GameAction.MoveRight, GameAction.Sprint, GameAction.Jump, GameAction.Dodge, GameAction.PrimarySpell, GameAction.SecondarySpell, GameAction.SpellWheel, GameAction.Blink };
        public static KeyCode Get(GameAction action) => (KeyCode)PlayerPrefs.GetInt("Key_" + action, (int)GetDefault(action));
        public static void Set(GameAction action, KeyCode key) { PlayerPrefs.SetInt("Key_" + action, (int)key); PlayerPrefs.Save(); }
        public static void Reset(GameAction action) => Set(action, GetDefault(action));
        public static string Label(GameAction action)
        {
            switch (action)
            {
                case GameAction.MoveForward: return "MOVE FORWARD";
                case GameAction.MoveBackward: return "MOVE BACKWARD";
                case GameAction.MoveLeft: return "MOVE LEFT";
                case GameAction.MoveRight: return "MOVE RIGHT";
                case GameAction.Sprint: return "SPRINT";
                case GameAction.Jump: return "JUMP";
                case GameAction.Dodge: return "DODGE / ROLL";
                case GameAction.PrimarySpell: return "PRIMARY SPELL";
                case GameAction.SecondarySpell: return "SECONDARY SPELL";
                case GameAction.SpellWheel: return "GAUNTLET WHEEL";
                case GameAction.Blink: return "BLINK";
                default: return action.ToString().ToUpperInvariant();
            }
        }
        public static float Horizontal() => (Input.GetKey(Get(GameAction.MoveRight)) ? 1f : 0f) - (Input.GetKey(Get(GameAction.MoveLeft)) ? 1f : 0f);
        public static float Vertical() => (Input.GetKey(Get(GameAction.MoveForward)) ? 1f : 0f) - (Input.GetKey(Get(GameAction.MoveBackward)) ? 1f : 0f);
        private static KeyCode GetDefault(GameAction action)
        {
            switch (action)
            {
                case GameAction.MoveForward: return KeyCode.W;
                case GameAction.MoveBackward: return KeyCode.S;
                case GameAction.MoveLeft: return KeyCode.A;
                case GameAction.MoveRight: return KeyCode.D;
                case GameAction.Sprint: return KeyCode.LeftShift;
                case GameAction.Jump: return KeyCode.Space;
                case GameAction.Dodge: return KeyCode.LeftControl;
                case GameAction.PrimarySpell: return KeyCode.Mouse0;
                case GameAction.SecondarySpell: return KeyCode.Mouse1;
                case GameAction.SpellWheel: return KeyCode.Q;
                case GameAction.Blink: return KeyCode.B;
                default: return KeyCode.None;
            }
        }
    }
}