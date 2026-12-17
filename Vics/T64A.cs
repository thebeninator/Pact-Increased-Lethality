using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GHPC;
using GHPC.Equipment.Optics;
using GHPC.State;
using GHPC.Vehicle;
using GHPC.Weapons;
using MelonLoader;
using ModUtil;
using NWH.VehiclePhysics;
using Reticle;
using UnityEngine;

namespace PactIncreasedLethality
{
    public class T64A : Module
    {
        static MelonPreferences_Entry<bool> t64_patch;
        static MelonPreferences_Entry<string> engine_upr;
        static MelonPreferences_Entry<string> trans_upr;
        static MelonPreferences_Entry<string> t64_ammo_type;
        static MelonPreferences_Entry<bool> t64_random_ammo;
        static MelonPreferences_Entry<bool> has_drozd;
        static MelonPreferences_Entry<bool> has_lrf;
        static MelonPreferences_Entry<bool> thermals;
        static MelonPreferences_Entry<string> thermals_quality;
        internal static MelonPreferences_Entry<bool> lead_calculator_t64;
        static MelonPreferences_Entry<bool> du_armour;
        static MelonPreferences_Entry<bool> better_stab;
        static MelonPreferences_Entry<bool> tpn3;
        static MelonPreferences_Entry<List<string>> t64_random_ammo_pool;

        public static void Config(MelonPreferences_Category cfg)
        {
            var random_ammo_pool = new List<string>()
            {
                "3BM26",
                "3BM32",
                "3BM42",
                "3BM46"
            };

            t64_patch = cfg.CreateEntry<bool>("T-64A Patch", true);
            t64_patch.Description = "//////////////////////////////////////////////////////////////////////////////////////////";
            engine_upr = cfg.CreateEntry<string>("Engine Upgrade (T-64A)", "6TD");
            engine_upr.Comment = "Stock, 6TD (T-80UD), Super (2000 HP)";

            trans_upr = cfg.CreateEntry<string>("Transmission Upgrade (T-64A)", "Reverse");
            trans_upr.Comment = "Stock, 6TD (T-80UD), Super (6F 6R)";

            has_lrf = cfg.CreateEntry<bool>("Laser Rangefinder (T-64A)", true);
            has_lrf.Comment = "Replaces the coincidence rangefinder with a laser rangefinder";

            t64_ammo_type = cfg.CreateEntry<string>("AP Round (T-64A)", "3BM32");
            t64_ammo_type.Description = " ";
            t64_ammo_type.Comment = "3BM32, 3BM26 (composite optimized), 3BM42 (composite optimized)";

            t64_random_ammo = cfg.CreateEntry<bool>("Random AP Round (T-64A)", false);
            t64_random_ammo.Comment = "Randomizes ammo selection for T-64As (3BM26, 3BM32, 3BM42), 3BM46";
            t64_random_ammo_pool = cfg.CreateEntry<List<string>>("Random AP Round Pool (T-64A)", random_ammo_pool);
            t64_random_ammo_pool.Comment = "3BM26, 3BM32, 3BM42, 3BM46";

            lead_calculator_t64 = cfg.CreateEntry<bool>("Lead Calculator (T-64A)", true);
            lead_calculator_t64.Comment = "For use with the standard sight; displays a number that corresponds to the horizontal markings on the sight (LRF required)";
            lead_calculator_t64.Description = " ";

            //has_drozd = cfg.CreateEntry<bool>("Drozd APS (T-64A)", false);
            //has_drozd.Comment = "Intercepts incoming projectiles; covers the frontal arc of the tank relative to where the turret is facing";

            better_stab = cfg.CreateEntry<bool>("Better Stabilizer (T-64A)", true);
            better_stab.Comment = "Less reticle blur, shake while on the move";

            tpn3 = cfg.CreateEntry<bool>("TPN-3 Night Sight (T-64A)", true);
            tpn3.Comment = "Replaces the night sight with the one found on the T-80B/T-64B";

            thermals = cfg.CreateEntry<bool>("Has Thermals (T-64A)", false);
            thermals.Comment = "Replaces night vision sight with thermal sight";
            thermals_quality = cfg.CreateEntry<string>("Thermals Quality (T-64A)", "High");
            thermals_quality.Comment = "Low, High";
        }

        private static void HandleConversion(Vehicle vic)
        {
            GameObject vic_go = vic.gameObject;

            if (vic == null) return;
            if (vic.UniqueName != "T64A") return;

            WeaponSystem weapon = vic.GetComponent<WeaponsManager>().Weapons[0].Weapon;
            LoadoutManager loadout_manager = vic.GetComponent<LoadoutManager>();
            string cfg_trans = trans_upr.Value;
            string cfg_engine = engine_upr.Value;
            int rand = UnityEngine.Random.Range(0, Ammo_125mm.ap.Count);
            string ammo_str = t64_random_ammo.Value ? t64_random_ammo_pool.Value.ElementAt(rand) : t64_ammo_type.Value;

            FireControlSystem fcs = vic.GetComponentInChildren<FireControlSystem>();
            UsableOptic day_optic = Util.GetDayOptic(fcs);

            if (better_stab.Value)
            {
                day_optic.slot.VibrationBlurScale = 0.05f;
                day_optic.slot.VibrationShakeMultiplier = 0.1f;
            }

            if (tpn3.Value)
            {
                TPN3.Add(fcs, day_optic.slot.LinkedNightSight.PairedOptic, day_optic.slot.LinkedNightSight);
            }

            if (has_lrf.Value)
            {
                GameObject lase = GameObject.Instantiate(new GameObject("lase"), fcs.transform);

                fcs.LaserAim = LaserAimMode.Fixed;
                fcs.LaserOrigin = lase.transform;
                fcs.MaxLaserRange = 4000f;

                day_optic.reticleMesh.reticleSO = ReticleMesh.cachedReticles["T72"].tree;
                day_optic.reticleMesh.reticle = ReticleMesh.cachedReticles["T72"];
                day_optic.reticleMesh.SMR = null;
                day_optic.reticleMesh.Load();

                if (lead_calculator_t64.Value)
                    FireControlSystem1A40.Add(fcs, day_optic, new Vector3(-308.8629f, -6.6525f, 0f));

                fcs.Start();

                fcs.OpticalRangefinder = null;
            }

            try
            {
                if (ammo_str != "3BM15")
                    loadout_manager.LoadedAmmoList.AmmoClips[0] = Ammo_125mm.ap[ammo_str];

                for (int i = 0; i < loadout_manager.RackLoadouts.Length; i++)
                {
                    GHPC.Weapons.AmmoRack rack = loadout_manager.RackLoadouts[i].Rack;
                    Util.EmptyRack(rack);
                }

                loadout_manager.SpawnCurrentLoadout();
                weapon.Feed.AmmoTypeInBreech = null;
                weapon.Feed.Start();
                loadout_manager.RegisterAllBallistics();
            }
            catch (Exception)
            {
                MelonLogger.Msg("Loading default ammo for " + vic.FriendlyName);
            }

            if (cfg_engine != "Stock")
            {
                VehicleController this_vic_controller = vic_go.GetComponent<VehicleController>();
                Engine engine = this_vic_controller.engine;
                NwhChassis chassis = vic_go.GetComponent<NwhChassis>();

                this_vic_controller.engine.Initialize(this_vic_controller);
                this_vic_controller.engine.Start();

                if (cfg_engine == "6TD")
                {
                    engine.maxPower = 1000;
                    engine.forcedInduction.maxPowerGainMultiplier = 0.38f;
                    chassis._originalEnginePower = 1000;
                    engine.throttleSmoothing = 0.49f;
                    engine.maxRpmChange = 1100;
                }
                if (cfg_engine == "Super")
                {
                    engine.maxPower = 2000;
                    chassis._originalEnginePower = 2000;
                    engine.forcedInduction.maxPowerGainMultiplier = 0.58f;
                    engine.throttleSmoothing = 0.33f;
                    engine.maxRpmChange = 1700;

                }
            }
            if (cfg_trans != "Stock")
            {
                VehicleController this_vic_controller = vic_go.GetComponent<VehicleController>();
                Transmission trans = this_vic_controller.transmission;
                NwhChassis chassis = vic_go.GetComponent<NwhChassis>();
                CruiseControl cc = this_vic_controller.drivingAssists.cruiseControl;
                chassis.Start();

                trans.Initialize(this_vic_controller);

                if (cfg_trans == "Reverse")
                {
                    trans.reverseGears = new List<float> { -2.787f, -8.173f };
                    trans.gears = new List<float> { -2.787f, -8.173f, 0, 8.173f, 4.4f, 3.485f, 2.787f, 2.027f, 1.467f, 1f };
                    chassis._maxReverseSpeed = 30f;
                    trans.reverseThrottleLimit = 1;
                    cc.overspeedBrakeIntensity = 0.65f;

                }
                if (cfg_trans == "Super")
                {
                    trans.forwardGears = new List<float> { 6.173f, 4.5f, 2.787f, 1.98f, 1.35f, 1f };
                    trans.reverseGears = new List<float> { -1f, -1.35f, -1.98f, -2.787f, -4.5f, -6.173f };
                    trans.forwardThrottleLimits = new List<float> { 0.85f, 0.95f, 1, 1, 1, 1 };
                    trans.gears = new List<float> { -1f, -1.35f, -1.98f, -2.787f, -4.5f, -6.173f, 0, 6.173f, 4.5f, 2.787f, 1.98f, 1.35f, 1f };
                    trans.reverseThrottleLimit = 1;
                    chassis._maxReverseSpeed = 70f;
                    chassis._maxForwardSpeed = 25f;
                    trans.shiftDuration = 0.105f;
                    trans.shiftDurationRandomness = 0.05f;
                    trans.postShiftBan = 1;
                    cc.overspeedBrakeIntensity = 0.85f;
                    trans.transmissionType = Transmission.TransmissionType.Automatic;
                }
            }

            vic.AimablePlatforms[3].transform.Find("optic cover parent").gameObject.SetActive(false);

            if (thermals.Value)
            {
                PactThermal.Add(day_optic.slot.LinkedNightSight.PairedOptic, thermals_quality.Value.ToLower());
                vic.InfraredSpotlights[0].GetComponent<Light>().gameObject.SetActive(false);
            }
        }

        public static IEnumerator Convert(GameState _)
        {
            foreach (Vehicle vic in Mod.vics)
            {
                HandleConversion(vic);
            }

            yield break;
        }

        public static void Init()
        {
            if (!t64_patch.Value) return;

            StateController.RunOrDefer(GameState.PlayerReady, new GameStateEventHandler(Convert), GameStatePriority.Medium);
        }
    }
}
