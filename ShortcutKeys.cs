using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SecretSpot
{
    // The recess shortcut is one key plus any of Ctrl, Alt and Shift, kept as a Keys value.
    // It is registered system-wide, so a plain typing key must come with Ctrl or Alt; only keys
    // that type nothing (F1–F24 except F12, Pause, Scroll Lock) may stand alone or with Shift.
    internal static class ShortcutKeys
    {
        private const uint ModifierAlt = 0x0001;
        private const uint ModifierControl = 0x0002;
        private const uint ModifierShift = 0x0004;
        private const uint VirtualKeyToCharacter = 2;

        public static bool IsAllowed(Keys keys)
        {
            return Problem(keys) == null;
        }

        // A short reason the combination cannot be used, or null when it can.
        public static string Problem(Keys keys)
        {
            Keys key = keys & Keys.KeyCode;
            bool control = (keys & Keys.Control) != 0;
            bool alt = (keys & Keys.Alt) != 0;
            if (key == Keys.None || IsModifier(key)) return "Falta a tecla";
            // The debugger owns F12 system-wide; Windows refuses to register it.
            if (key == Keys.F12) return "F12 é do Windows";
            if (key == Keys.Escape || !IsSupported(key)) return "Tecla não suportada";
            if (alt && !control && (key == Keys.Tab || key == Keys.F4 || key == Keys.Space)) return "Atalho do Windows";
            if (alt && control && key == Keys.Delete) return "Atalho do Windows";
            if (!control && !alt && !Standalone(key)) return "Combine com Ctrl ou Alt";
            return null;
        }

        public static bool IsModifier(Keys key)
        {
            switch (key & Keys.KeyCode)
            {
                case Keys.ShiftKey:
                case Keys.LShiftKey:
                case Keys.RShiftKey:
                case Keys.ControlKey:
                case Keys.LControlKey:
                case Keys.RControlKey:
                case Keys.Menu:
                case Keys.LMenu:
                case Keys.RMenu:
                case Keys.LWin:
                case Keys.RWin:
                    return true;
            }
            return false;
        }

        // "Ctrl + Shift + H"; modifiers alone give the part already held while choosing.
        public static string Describe(Keys keys)
        {
            var parts = new List<string>();
            if ((keys & Keys.Control) != 0) parts.Add("Ctrl");
            if ((keys & Keys.Alt) != 0) parts.Add("Alt");
            if ((keys & Keys.Shift) != 0) parts.Add("Shift");
            Keys key = keys & Keys.KeyCode;
            if (key != Keys.None && !IsModifier(key)) parts.Add(KeyName(key));
            return string.Join(" + ", parts);
        }

        public static uint Modifiers(Keys keys)
        {
            uint modifiers = 0;
            if ((keys & Keys.Alt) != 0) modifiers |= ModifierAlt;
            if ((keys & Keys.Control) != 0) modifiers |= ModifierControl;
            if ((keys & Keys.Shift) != 0) modifiers |= ModifierShift;
            return modifiers;
        }

        public static uint VirtualKey(Keys keys)
        {
            return (uint)(keys & Keys.KeyCode);
        }

        private static bool Standalone(Keys key)
        {
            return key >= Keys.F1 && key <= Keys.F24 || key == Keys.Pause || key == Keys.Scroll;
        }

        private static bool IsSupported(Keys key)
        {
            if (key >= Keys.A && key <= Keys.Z || key >= Keys.D0 && key <= Keys.D9 || key >= Keys.NumPad0 && key <= Keys.NumPad9
                || key >= Keys.F1 && key <= Keys.F24 || key >= Keys.Multiply && key <= Keys.Divide)
                return true;
            switch (key)
            {
                case Keys.Space:
                case Keys.Enter:
                case Keys.Back:
                case Keys.Tab:
                case Keys.Insert:
                case Keys.Delete:
                case Keys.Home:
                case Keys.End:
                case Keys.PageUp:
                case Keys.PageDown:
                case Keys.Left:
                case Keys.Up:
                case Keys.Right:
                case Keys.Down:
                case Keys.Pause:
                case Keys.Scroll:
                    return true;
            }
            return IsTypingKey(key) && LayoutCharacter(key) != '\0';
        }

        // Punctuation keys (OEM) differ per keyboard layout: Ç, ´, ~ and others on ABNT2.
        private static bool IsTypingKey(Keys key)
        {
            int code = (int)key;
            return code >= 0xBA && code <= 0xC2 || code >= 0xDB && code <= 0xDF || code == 0xE2;
        }

        private static string KeyName(Keys key)
        {
            if (key >= Keys.A && key <= Keys.Z) return key.ToString();
            if (key >= Keys.D0 && key <= Keys.D9) return (key - Keys.D0).ToString();
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9) return "Num " + (key - Keys.NumPad0);
            if (key >= Keys.F1 && key <= Keys.F24) return "F" + (key - Keys.F1 + 1);
            switch (key)
            {
                case Keys.Space: return "Espaço";
                case Keys.Enter: return "Enter";
                case Keys.Back: return "Backspace";
                case Keys.Tab: return "Tab";
                case Keys.Insert: return "Insert";
                case Keys.Delete: return "Delete";
                case Keys.Home: return "Home";
                case Keys.End: return "End";
                case Keys.PageUp: return "Page Up";
                case Keys.PageDown: return "Page Down";
                case Keys.Left: return "Seta ←";
                case Keys.Up: return "Seta ↑";
                case Keys.Right: return "Seta →";
                case Keys.Down: return "Seta ↓";
                case Keys.Pause: return "Pause";
                case Keys.Scroll: return "Scroll Lock";
                case Keys.Multiply: return "Num *";
                case Keys.Add: return "Num +";
                case Keys.Subtract: return "Num -";
                case Keys.Divide: return "Num /";
                case Keys.Decimal: return "Num ,";
                case Keys.Separator: return "Num .";
            }
            char typed = IsTypingKey(key) ? LayoutCharacter(key) : '\0';
            return typed == '\0' ? "Tecla " + (int)key : char.ToUpperInvariant(typed).ToString();
        }

        // The character a punctuation key types in the player's layout, or null for any other key.
        public static string TypedCharacter(int code)
        {
            if (!IsTypingKey((Keys)code)) return null;
            try
            {
                char typed = LayoutCharacter((Keys)code);
                return typed == '\0' || char.IsControl(typed) ? null : char.ToUpperInvariant(typed).ToString();
            }
            catch (DllNotFoundException) { return null; }
            catch (EntryPointNotFoundException) { return null; }
        }

        private static char LayoutCharacter(Keys key)
        {
            // Dead keys (´ ~ ^ on ABNT2) carry the top bit; the character is in the low word.
            uint mapped = MapVirtualKey((uint)key, VirtualKeyToCharacter);
            return (char)(mapped & 0xFFFF);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint MapVirtualKey(uint code, uint mapType);
    }
}
