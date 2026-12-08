using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace SecretSpot
{
    // One key of the full keyboard, in key units: a letter key is 1 × 1.
    internal sealed class KeySpot
    {
        // Tiny legend for the cat's keyboard.
        public string Label;
        // Legend for the board and the key picker, which have room for words.
        public string Name;
        // Windows virtual key. Left and right Shift, Ctrl and Alt have their own codes; 0 is scenery.
        public int Code;
        public RectangleF Bounds;
    }

    // The full keyboard every overlay draws from: function row, main block (with the ABNT2 Ç and ~ keys),
    // navigation, arrows and number pad. The cat draws all of it; the board and the picker show the keys
    // the player chose, in the same places.
    internal static class KeyLayout
    {
        public const float Width = 22.5f;
        public const float Height = 6.5f;
        public static readonly KeySpot[] All = Build();
        private static readonly Dictionary<int, KeySpot> ByCode = Index();

        public static KeySpot Find(int code)
        {
            KeySpot spot;
            return ByCode.TryGetValue(code, out spot) ? spot : null;
        }

        public static bool Contains(int code)
        {
            return ByCode.ContainsKey(code);
        }

        // Known keys only, once each, in reading order: row by row, left to right.
        public static int[] Normalize(IEnumerable<int> codes)
        {
            if (codes == null) return new int[0];
            return codes.Where(Contains).Distinct()
                .OrderBy(code => ByCode[code].Bounds.Y).ThenBy(code => ByCode[code].Bounds.X).ToArray();
        }

        // The word on the key. Punctuation keys show the character of the player's own layout.
        public static string Legend(KeySpot spot)
        {
            string typed = ShortcutKeys.TypedCharacter(spot.Code);
            return typed ?? spot.Name;
        }

        private static KeySpot[] Build()
        {
            var keys = new List<KeySpot>();
            Row(keys, 0, "Esc", 1f, 0x1B, null, 1f, 0, "F1", 1f, 0x70, "F2", 1f, 0x71, "F3", 1f, 0x72, "F4", 1f, 0x73,
                null, 0.5f, 0, "F5", 1f, 0x74, "F6", 1f, 0x75, "F7", 1f, 0x76, "F8", 1f, 0x77, null, 0.5f, 0, "F9", 1f, 0x78,
                "F10", 1f, 0x79, "F11", 1f, 0x7A, "F12", 1f, 0x7B, null, 0.25f, 0, "Prt", 1f, 0x2C, "Scr", 1f, 0x91, "Pau", 1f, 0x13);
            Row(keys, 1.5f, "`", 1f, 0xC0, "1", 1f, 0x31, "2", 1f, 0x32, "3", 1f, 0x33, "4", 1f, 0x34, "5", 1f, 0x35,
                "6", 1f, 0x36, "7", 1f, 0x37, "8", 1f, 0x38, "9", 1f, 0x39, "0", 1f, 0x30, "-", 1f, 0xBD, "=", 1f, 0xBB,
                "←", 2f, 0x08, null, 0.25f, 0, "Ins", 1f, 0x2D, "Hm", 1f, 0x24, "PU", 1f, 0x21, null, 0.25f, 0,
                "Nm", 1f, 0x90, "/", 1f, 0x6F, "*", 1f, 0x6A, "-", 1f, 0x6D);
            Row(keys, 2.5f, "Tab", 1.5f, 0x09, "Q", 1f, 0x51, "W", 1f, 0x57, "E", 1f, 0x45, "R", 1f, 0x52,
                "T", 1f, 0x54, "Y", 1f, 0x59, "U", 1f, 0x55, "I", 1f, 0x49, "O", 1f, 0x4F, "P", 1f, 0x50, "[", 1f, 0xDB,
                "]", 1f, 0xDD, "\\", 1.5f, 0xDC, null, 0.25f, 0, "Del", 1f, 0x2E, "End", 1f, 0x23, "PD", 1f, 0x22,
                null, 0.25f, 0, "7", 1f, 0x67, "8", 1f, 0x68, "9", 1f, 0x69);
            Row(keys, 3.5f, "Caps", 1.75f, 0x14, "A", 1f, 0x41, "S", 1f, 0x53, "D", 1f, 0x44, "F", 1f, 0x46,
                "G", 1f, 0x47, "H", 1f, 0x48, "J", 1f, 0x4A, "K", 1f, 0x4B, "L", 1f, 0x4C, "Ç", 1f, 0xBA, "~", 1f, 0xDE,
                "Ent", 2.25f, 0x0D, null, 3.5f, 0, "4", 1f, 0x64, "5", 1f, 0x65, "6", 1f, 0x66);
            Row(keys, 4.5f, "Shift", 2.25f, 0xA0, "Z", 1f, 0x5A, "X", 1f, 0x58, "C", 1f, 0x43, "V", 1f, 0x56,
                "B", 1f, 0x42, "N", 1f, 0x4E, "M", 1f, 0x4D, ",", 1f, 0xBC, ".", 1f, 0xBE, ";", 1f, 0xBF, "Shift", 2.75f, 0xA1,
                null, 1.25f, 0, "↑", 1f, 0x26, null, 1.25f, 0, "1", 1f, 0x61, "2", 1f, 0x62, "3", 1f, 0x63);
            Row(keys, 5.5f, "Ctrl", 1.25f, 0xA2, "Win", 1.25f, 0x5B, "Alt", 1.25f, 0xA4, "", 6.25f, 0x20,
                "AltGr", 1.25f, 0xA5, "Win", 1.25f, 0x5C, "Fn", 1.25f, 0, "Ctrl", 1.25f, 0xA3, null, 0.25f, 0,
                "←", 1f, 0x25, "↓", 1f, 0x28, "→", 1f, 0x27, null, 0.25f, 0, "0", 2f, 0x60, ",", 1f, 0x6E);
            // The two tall keys of the number pad. Its Enter sends the same key as the main one.
            keys.Add(new KeySpot { Label = "+", Name = "+", Code = 0x6B, Bounds = new RectangleF(21.5f, 2.5f, 1, 2) });
            keys.Add(new KeySpot { Label = "Ent", Name = "Enter", Bounds = new RectangleF(21.5f, 4.5f, 1, 2) });
            return keys.ToArray();
        }

        private static void Row(List<KeySpot> keys, float top, params object[] row)
        {
            float x = 0;
            for (int index = 0; index < row.Length; index += 3)
            {
                float units = (float)row[index + 1];
                string label = (string)row[index];
                int code = (int)row[index + 2];
                if (label != null)
                    keys.Add(new KeySpot { Label = label, Name = NameOf(label, code), Code = code,
                        Bounds = new RectangleF(x, top, units, 1) });
                x += units;
            }
        }

        private static string NameOf(string label, int code)
        {
            switch (code)
            {
                case 0x08: return "Apagar";
                case 0x0D: return "Enter";
                case 0x13: return "Pause";
                case 0x20: return "Espaço";
                case 0x21: return "PgUp";
                case 0x22: return "PgDn";
                case 0x24: return "Home";
                case 0x2C: return "PrtSc";
                case 0x90: return "Num";
                case 0x91: return "ScrLk";
            }
            return label;
        }

        private static Dictionary<int, KeySpot> Index()
        {
            var index = new Dictionary<int, KeySpot>();
            foreach (KeySpot spot in All) if (spot.Code != 0) index[spot.Code] = spot;
            return index;
        }
    }
}
