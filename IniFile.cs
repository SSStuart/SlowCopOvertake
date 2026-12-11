using Rage;
using System;
using System.Windows.Forms;

namespace SlowCopOvertake
{
    internal static class Settings
    {
        internal static bool DEBUG = false;
        internal static float CHECK_FREQUENCY = 2f;
        internal static Keys MANUAL_ACTIVATION_KEY = Keys.None;
        internal static ControllerButtons MANUAL_ACTIVATION_CONT_BUTTON = ControllerButtons.None;
        internal static int MANUAL_ACTIVATION_TIME = 30;
        internal static bool MANUAL_ACTIVATION_NOTIFICATION = false;

        internal static void LoadSettings()
        {
            Game.LogTrivial("Loading plugin settings");
            var path = "Plugins/SlowCopOvertake.ini";
            var ini = new InitializationFile(path);
            ini.Create();

            KeysConverter parseKey = new KeysConverter();

            DEBUG = ini.ReadBoolean("Debug", "DEBUG", false);
            if (DEBUG)
                Game.LogTrivial($"- DEBUG Features: enabled");

            CHECK_FREQUENCY = (float)ini.ReadDouble("General", "CheckFrequency", 2f);
            Game.LogTrivial($"- Frequency: {CHECK_FREQUENCY}/sec");
            MANUAL_ACTIVATION_KEY = (Keys)parseKey.ConvertFromString(ini.ReadString("Manual Activation", "ManualActivationOnKey", "None"));
            Game.LogTrivial($"- Manual activation key: {MANUAL_ACTIVATION_KEY}");
            MANUAL_ACTIVATION_CONT_BUTTON = Enum.TryParse<ControllerButtons>(ini.ReadString("Manual Activation", "ManualActivationOnButton", "None"), true, out var parsedSelectButton) ? parsedSelectButton : MANUAL_ACTIVATION_CONT_BUTTON;
            Game.LogTrivial($"- Manual activation controller button: {MANUAL_ACTIVATION_CONT_BUTTON}");
            MANUAL_ACTIVATION_TIME = ini.ReadInt16("Manual Activation", "ManualActivationTime", 30);
            Game.LogTrivial($"- Manual activation time: {MANUAL_ACTIVATION_TIME}");
            MANUAL_ACTIVATION_NOTIFICATION = ini.ReadBoolean("Manual Activation", "ManualActivationNotification", false);
            Game.LogTrivial($"- Manual activation notifications: {MANUAL_ACTIVATION_NOTIFICATION}");

            Game.LogTrivial($"Plugin settings loaded.");
        }
    }
}
