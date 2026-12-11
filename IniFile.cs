using Rage;

namespace SlowCopOvertake
{
    internal static class Settings
    {
        internal static bool DEBUG = false;
        internal static float CHECK_FREQUENCY = 2f;

        internal static void LoadSettings()
        {
            Game.LogTrivial("Loading plugin settings");
            var path = "Plugins/SlowCopOvertake.ini";
            var ini = new InitializationFile(path);
            ini.Create();

            DEBUG = ini.ReadBoolean("Debug", "DEBUG", false);
            if (DEBUG)
                Game.LogTrivial($"- DEBUG Features: enabled");

            CHECK_FREQUENCY = (float)ini.ReadDouble("Behavior", "CheckFrequency", 2f);
            Game.LogTrivial($"- Frequency: {CHECK_FREQUENCY}/sec");

            Game.LogTrivial($"Plugin settings loaded.");
        }
    }
}
