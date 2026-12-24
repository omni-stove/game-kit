using System;
using System.Globalization;

namespace GameKit.Core
{
    public static class SettingsMenuLog
    {
        public const string Tag = "[SettingsMenu]";

        public static string Configured(SettingsMenuKeys keys)
        {
            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys));
            }

            return Tag + " configured prefix=" + keys.Prefix + " volume=" + keys.Volume + " controls=" + keys.Controls + " bindings=" + keys.Bindings;
        }

        public static string Opened(SettingsMenuPage page, bool timeFrozen, int suspended)
        {
            return Tag + " opened page=" + page + " time=" + (timeFrozen ? "frozen" : "running") + " suspended=" + Number(suspended);
        }

        public static string Closed(float timeScale, int resumed, int waiting)
        {
            return Tag + " closed time=" + timeScale.ToString("0.###", CultureInfo.InvariantCulture) + " resumed=" + Number(resumed)
                + " waitingForRelease=" + Number(waiting);
        }

        public static string PageChanged(SettingsMenuPage from, SettingsMenuPage to)
        {
            return Tag + " page " + from + " -> " + to;
        }

        public static string ValueChanged(SettingsMenu menu, SettingsMenuItem item)
        {
            if (menu == null)
            {
                throw new ArgumentNullException(nameof(menu));
            }

            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            string value;
            if (item.IsValue)
            {
                value = Number(menu.ValueOf(item));
            }
            else if (item.IsSwitch)
            {
                value = menu.IsOn(item) ? "on" : "off";
            }
            else if (item.Kind == SettingsMenuItemKind.Binding)
            {
                var conflicts = menu.ConflictsOf(item.Slot);
                value = conflicts.Count == 0 ? "rebound" : "rebound conflicts=" + string.Join(",", conflicts);
            }
            else
            {
                value = item.Kind.ToString();
            }

            return Tag + " value " + item.Id + "=" + value;
        }

        public static string Reset(SettingsMenuPage page)
        {
            return Tag + " reset page=" + page;
        }

        public static string Command(SettingsMenuItem item)
        {
            return Tag + " command " + (item == null ? "none" : item.Id);
        }

        public static string Saved(SettingsMenuSaveParts part, string key)
        {
            return Tag + " saved " + part + " key=" + key;
        }

        public static string SaveFailed(SettingsMenuSaveParts part, string key, string message)
        {
            return Tag + " could not save " + part + " to '" + key + "': " + message;
        }

        public static string HandlerThrew(string eventName, string message)
        {
            return Tag + " an " + eventName + " handler threw: " + message;
        }

        public static string NotConfigured(string what)
        {
            return Tag + " " + what + " was called before Configure; pass the kit's key prefix first";
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
