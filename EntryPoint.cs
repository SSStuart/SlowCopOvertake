using Rage;
using Rage.Native;
using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

[assembly: Rage.Attributes.Plugin("SlowCopOvertake", Description = "", Author = "SSStuart", PrefersSingleInstance = true, SupportUrl = "https://ssstuart.net/discord")]

namespace SlowCopOvertake
{
    public static class EntryPoint
    {
        public static string pluginName = "SlowCopOvertake";
        public static string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();

        private static int checkDelayMs = 500;
        private static bool manualActivationEnabled = false;
        private static uint manualActivationNotification = 0;

        public static void Main()
        {
            Game.LogTrivial($"{pluginName} plugin v{pluginVersion} has been loaded.");

            Settings.LoadSettings();

            bool isKeyButtonDefined = Settings.MANUAL_ACTIVATION_KEY != Keys.None || Settings.MANUAL_ACTIVATION_CONT_BUTTON != ControllerButtons.None;

            float checkFrequency = Settings.CHECK_FREQUENCY;
            checkDelayMs = (int)(1 / checkFrequency) * 1000;

            uint manualActivationTimeout = 0;
            GameFiber manualActivationFiber = null;

            if (checkFrequency == 0 || checkFrequency > 100)
            {
                Game.LogTrivial("Plugin stopped! Check frequency is " + (checkFrequency == 0 ? "too low" : "too high"));
                return;
            }

            if (isKeyButtonDefined)
            {
                GameFiber.StartNew(delegate
                {
                    while (true)
                    {
                        GameFiber.Yield();

                        if (((Settings.MANUAL_ACTIVATION_KEY != Keys.None && Game.IsKeyDown(Settings.MANUAL_ACTIVATION_KEY)) || (Settings.MANUAL_ACTIVATION_CONT_BUTTON != ControllerButtons.None && Game.IsControllerButtonDown(Settings.MANUAL_ACTIVATION_CONT_BUTTON)))
                            && Game.LocalPlayer.Character.Exists() && Game.LocalPlayer.Character.IsInAnyPoliceVehicle)
                        {
                            manualActivationEnabled = !manualActivationEnabled;
                            DisplayStatusNotification(manualActivationEnabled);

                            if (!manualActivationEnabled)
                            {
                                if (manualActivationFiber != null && manualActivationFiber.IsAlive)
                                    manualActivationFiber.Abort();
                                continue;
                            }

                            manualActivationTimeout = Game.GameTime + (uint)(Settings.MANUAL_ACTIVATION_TIME * 1000);
                            manualActivationFiber = GameFiber.StartNew(delegate
                            {
                                while (manualActivationEnabled && (Settings.MANUAL_ACTIVATION_TIME == 0 || Game.GameTime < manualActivationTimeout))
                                {
                                    CheckForVehicles();
                                    GameFiber.Wait(checkDelayMs);
                                }
                                DisplayStatusNotification(false);
                            });
                        }
                    }
                });
            }
            else
            {
                GameFiber.StartNew(delegate
                {
                    while (true)
                    {
                        if (Game.LocalPlayer.Character.Exists() && Game.LocalPlayer.Character.IsInAnyPoliceVehicle && Game.LocalPlayer.Character.CurrentVehicle.Speed > 2)
                            CheckForVehicles();
                        GameFiber.Wait(checkDelayMs);
                    }
                });
            }
        }

        private static void CheckForVehicles()
        {
            Vehicle[] vehiclesOvertaking = World.GetEntities(GetEntitiesFlags.ConsiderGroundVehicles | GetEntitiesFlags.ExcludeEmptyVehicles | GetEntitiesFlags.ExcludePlayerVehicle).Cast<Vehicle>().ToArray();
            vehiclesOvertaking = vehiclesOvertaking.Where((vehicle) => DoesVehicleMeetCriteria(vehicle)).ToArray();

            NativeFunction.Natives.GET_VEHICLE_NODE_PROPERTIES(
                Game.LocalPlayer.Character.Position.X, Game.LocalPlayer.Character.Position.Y, Game.LocalPlayer.Character.Position.Z,
                out int _, out int flags);
            bool isOnHighway = (flags & (1 << 6)) != 0;

            foreach (Vehicle vehicle in vehiclesOvertaking)
            {
                if (!vehicle.Exists() || !vehicle.HasDriver)
                    continue;

                vehicle.Metadata.AoC_slowed = true;
                Blip vehBlip = null;
                if (Settings.DEBUG)
                {
                    vehBlip = new Blip(vehicle)
                    {
                        Sprite = BlipSprite.CarWash
                    };
                }
                vehicle.Driver.Tasks.PerformDrivingManeuver(VehicleManeuver.Wait).WaitForCompletion(500);
                uint timeout = Game.GameTime + 30000;
                GameFiber.StartNew(delegate
                {
                    while (manualActivationEnabled && Game.GameTime < timeout && vehicle.Exists() && Vector3.DistanceSquared(vehicle.Position, Game.LocalPlayer.Character.GetOffsetPosition(new Vector3(-6, -10, 0))) < 20 * 20)
                    {
                        vehicle.Driver.Tasks.CruiseWithVehicle(Math.Max(5, Game.LocalPlayer.Character.CurrentVehicle.Speed * (isOnHighway ? 0.45f : 1) + (float)MathHelper.GetRandomDouble(0, 2)));
                        GameFiber.Sleep(1000);
                    }

                    if (vehicle.Exists())
                    {
                        vehicle.Metadata.AoC_slowed = false;
                        vehicle.Driver.Tasks.Clear();
                    }
                    if (Settings.DEBUG && vehBlip.Exists())
                        vehBlip.Delete();
                });

                GameFiber.Yield();
            }
        }

        private static bool DoesVehicleMeetCriteria(Vehicle vehicle)
        {
            bool isVehicleValid = vehicle.Exists() && vehicle.HasDriver;
            if (!isVehicleValid)
                return false;
            bool isOccupied = vehicle.Metadata.AoC_slowed ?? false || vehicle.Metadata.KR_isGoingRight ?? false || (vehicle.Metadata.KR_timeout ?? Game.GameTime - 1000) > Game.GameTime;
            bool isVehicleBehindLeft = Vector3.DistanceSquared(vehicle.Position, Game.LocalPlayer.Character.GetOffsetPosition(new Vector3(-10, -20, 0))) < 6 * 6;
            bool isDriverTaskFree = vehicle.Driver.Tasks.CurrentTaskStatus == TaskStatus.NoTask;
            bool isVehicleDrivingFastEnough = vehicle.Speed > 3 && vehicle.Speed > Game.LocalPlayer.Character.Speed - 2;
            bool isVehicleHeadingSimilarToPlayer = Math.Abs(vehicle.Heading - Game.LocalPlayer.Character.Heading) < 20;

            return isVehicleValid && !isOccupied && isVehicleBehindLeft && isDriverTaskFree && isVehicleDrivingFastEnough && isVehicleHeadingSimilarToPlayer && !vehicle.IsSirenOn;
        }


        private static void DisplayStatusNotification(bool enabled)
        {
            Game.LogTrivial((enabled ? "Started" : "Stopped") + " slowing down passing drivers");

            if (Settings.MANUAL_ACTIVATION_NOTIFICATION)
            {
                Game.RemoveNotification(manualActivationNotification);
                manualActivationNotification = Game.DisplayNotification((enabled ? "~g~Started" : "~y~<i>Stopped") + " slowing down passing drivers</i>");
            }
        }
        private static void OnUnload(bool variable)
        {
            Game.LogTrivial("Unloaded");
        }
    }
}
