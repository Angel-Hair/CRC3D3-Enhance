using System;
using UnityEngine;

namespace Crc3d3.Enhance
{
    internal struct Hotkey : IEquatable<Hotkey>
    {
        public KeyCode Key;
        public bool Ctrl;
        public bool Alt;
        public bool Shift;

        public Hotkey(KeyCode key, bool ctrl = false, bool alt = false, bool shift = false)
        {
            Key = key;
            Ctrl = ctrl;
            Alt = alt;
            Shift = shift;
        }

        public bool IsNone => Key == KeyCode.None;

        public bool IsDown()
        {
            if (IsNone || !ModifiersHeld()) return false;
            if (Key >= KeyCode.Mouse0 && Key <= KeyCode.Mouse6)
                return Input.GetMouseButtonDown((int)(Key - KeyCode.Mouse0));
            return Input.GetKeyDown(Key);
        }

        public bool IsHeld()
        {
            if (IsNone || !ModifiersHeld()) return false;
            if (Key >= KeyCode.Mouse0 && Key <= KeyCode.Mouse6)
                return Input.GetMouseButton((int)(Key - KeyCode.Mouse0));
            return Input.GetKey(Key);
        }

        public bool ModifiersHeld()
        {
            if (Ctrl && !(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) return false;
            if (Alt && !(Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))) return false;
            if (Shift && !(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))) return false;
            return true;
        }

        public string ToConfigString()
        {
            string prefix = string.Empty;
            if (Ctrl) prefix += "Ctrl+";
            if (Alt) prefix += "Alt+";
            if (Shift) prefix += "Shift+";
            return prefix + KeyName(Key);
        }

        public override string ToString() => DisplayName();

        public string DisplayName()
        {
            string prefix = string.Empty;
            if (Ctrl) prefix += "Ctrl+";
            if (Alt) prefix += "Alt+";
            if (Shift) prefix += "Shift+";
            return prefix + DisplayKey(Key);
        }

        public bool Equals(Hotkey other) => Key == other.Key && Ctrl == other.Ctrl && Alt == other.Alt && Shift == other.Shift;
        public override bool Equals(object obj) => obj is Hotkey other && Equals(other);
        public override int GetHashCode() => ((int)Key * 397) ^ (Ctrl ? 1 : 0) ^ (Alt ? 2 : 0) ^ (Shift ? 4 : 0);

        public static Hotkey Parse(string text, Hotkey fallback)
        {
            if (string.IsNullOrWhiteSpace(text)) return fallback;
            bool ctrl = false, alt = false, shift = false;
            string keyPart = null;
            foreach (string raw in text.Split('+'))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ||
                    part.Equals("Control", StringComparison.OrdinalIgnoreCase)) { ctrl = true; continue; }
                if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase)) { alt = true; continue; }
                if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase)) { shift = true; continue; }
                keyPart = part;
            }
            if (keyPart == null) return fallback;
            KeyCode key = ParseKey(keyPart);
            if (key == KeyCode.None && !keyPart.Equals("None", StringComparison.OrdinalIgnoreCase))
                return fallback;
            return new Hotkey(key, ctrl, alt, shift);
        }

        private static KeyCode ParseKey(string text)
        {
            if (Same(text, "mouse0") || Same(text, "leftmouse") || Same(text, "lmb")) return KeyCode.Mouse0;
            if (Same(text, "mouse1") || Same(text, "rightmouse") || Same(text, "rmb")) return KeyCode.Mouse1;
            if (Same(text, "mouse2") || Same(text, "middlemouse") || Same(text, "mmb")) return KeyCode.Mouse2;
            if (Same(text, "ctrl") || Same(text, "control")) return KeyCode.LeftControl;
            if (Same(text, "shift")) return KeyCode.LeftShift;
            if (Same(text, "alt")) return KeyCode.LeftAlt;
            if (Enum.TryParse(text, true, out KeyCode key)) return key;
            if (text.Length == 1 && char.IsLetter(text[0]))
                return (KeyCode)Enum.Parse(typeof(KeyCode), char.ToUpperInvariant(text[0]).ToString());
            if (text.Length == 1 && char.IsDigit(text[0]))
                return (KeyCode)Enum.Parse(typeof(KeyCode), "Alpha" + text);
            return KeyCode.None;
        }

        private static bool Same(string text, string token) =>
            string.Equals(text, token, StringComparison.OrdinalIgnoreCase);

        private static string KeyName(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Mouse0: return "Mouse0";
                case KeyCode.Mouse1: return "Mouse1";
                case KeyCode.Mouse2: return "Mouse2";
                default: return key.ToString();
            }
        }

        /// <summary>
        /// 键位的界面显示名。只影响显示：配置里存的仍是 <see cref="KeyName"/> 那套稳定值，
        /// 否则切换语言会把用户的改键写坏。
        /// </summary>
        internal static string DisplayKey(KeyCode key)
        {
            string textKey = DisplayKeyKey(key);
            if (textKey != null) return S.T(textKey);

            string name = key.ToString();
            if (name.StartsWith("Alpha")) return name.Substring(5);
            if (name.StartsWith("Keypad")) return S.T("key.keypad", name.Substring(6));
            return name;
        }

        private static string DisplayKeyKey(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.None: return "key.none";
                case KeyCode.Mouse0: return "key.mouse0";
                case KeyCode.Mouse1: return "key.mouse1";
                case KeyCode.Mouse2: return "key.mouse2";
                case KeyCode.Space: return "key.space";
                case KeyCode.Return: return "key.return";
                case KeyCode.Escape: return "key.escape";
                case KeyCode.LeftControl: return "key.leftControl";
                case KeyCode.RightControl: return "key.rightControl";
                case KeyCode.LeftShift: return "key.leftShift";
                case KeyCode.RightShift: return "key.rightShift";
                case KeyCode.LeftAlt: return "key.leftAlt";
                case KeyCode.RightAlt: return "key.rightAlt";
                case KeyCode.Backspace: return "key.backspace";
                case KeyCode.Tab: return "key.tab";
                case KeyCode.UpArrow: return "key.up";
                case KeyCode.DownArrow: return "key.down";
                case KeyCode.LeftArrow: return "key.left";
                case KeyCode.RightArrow: return "key.right";
                default: return null;
            }
        }
    }
}
