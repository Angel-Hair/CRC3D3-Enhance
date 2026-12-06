using System;
using UnityEngine;

namespace Crc3d3.ModMenu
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

        internal static string DisplayKey(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.None: return "未绑定";
                case KeyCode.Mouse0: return "鼠标左键";
                case KeyCode.Mouse1: return "鼠标右键";
                case KeyCode.Mouse2: return "鼠标中键";
                case KeyCode.Space: return "空格";
                case KeyCode.Return: return "回车";
                case KeyCode.Escape: return "Esc";
                case KeyCode.LeftControl: return "左Ctrl";
                case KeyCode.RightControl: return "右Ctrl";
                case KeyCode.LeftShift: return "左Shift";
                case KeyCode.RightShift: return "右Shift";
                case KeyCode.LeftAlt: return "左Alt";
                case KeyCode.RightAlt: return "右Alt";
                case KeyCode.Backspace: return "退格";
                case KeyCode.Tab: return "Tab";
                case KeyCode.UpArrow: return "方向键上";
                case KeyCode.DownArrow: return "方向键下";
                case KeyCode.LeftArrow: return "方向键左";
                case KeyCode.RightArrow: return "方向键右";
                default:
                    string n = key.ToString();
                    if (n.StartsWith("Alpha")) return n.Substring(5);
                    if (n.StartsWith("Keypad")) return "小键盘" + n.Substring(6);
                    return n;
            }
        }
    }
}
