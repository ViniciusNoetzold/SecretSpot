using System;
using System.IO;
using System.Security;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SecretSpot
{
    // "Iniciar com o Windows": a value under the user's Run key, the same place the Windows startup
    // apps list reads. It opens SecretSpot in the tray only, with the shortcut and the overlay ready.
    internal static class Startup
    {
        public const string TrayArgument = "--tray";
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "SecretSpot";

        public static string Command
        {
            get { return "\"" + Application.ExecutablePath + "\" " + TrayArgument; }
        }

        public static bool IsEnabled()
        {
            return Read() != null;
        }

        // False when Windows refused the change.
        public static bool SetEnabled(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (key == null) return false;
                    if (enabled) key.SetValue(ValueName, Command, RegistryValueKind.String);
                    else key.DeleteValue(ValueName, false);
                }
                return true;
            }
            catch (UnauthorizedAccessException) { return false; }
            catch (SecurityException) { return false; }
            catch (IOException) { return false; }
        }

        // Keeps the entry pointing at this copy when the player moved or renamed the program.
        public static void Refresh()
        {
            string current = Read();
            if (current != null && !string.Equals(current, Command, StringComparison.OrdinalIgnoreCase)) SetEnabled(true);
        }

        private static string Read()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                    return key == null ? null : key.GetValue(ValueName) as string;
            }
            catch (UnauthorizedAccessException) { return null; }
            catch (SecurityException) { return null; }
            catch (IOException) { return null; }
        }
    }
}
