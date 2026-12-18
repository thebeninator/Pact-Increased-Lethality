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
using UnityEngine;

namespace PactIncreasedLethality
{
    public class T64B : Module
    {
        static MelonPreferences_Entry<bool> t64_patch;
        static MelonPreferences_Entry<string> engine_upr;
        static MelonPreferences_Entry<string> trans_upr;
        static MelonPreferences_Entry<string> t64_ammo_type;
        static MelonPreferences_Entry<bool> t64_random_ammo;
        static MelonPreferences_Entry<List<string>> t64_random_ammo_pool;
        static MelonPreferences_Entry<bool> has_drozd;
        static MelonPreferences_Entry<bool> thermals;
        static MelonPreferences_Entry<string> thermals_quality;
        static MelonPreferences_Entry<bool> du_armour;
        static MelonPreferences_Entry<bool> zoom_snapper;

        public static void Config(MelonPreferences_Category cfg)
        {
            var random_ammo_pool = new List<string>()
            {
                "3BM26",
                "3BM32",
                "3BM42",
                "3BM46"
            };

            t64_patch = cfg.CreateEntry<bool>("T-64B Patch", true);
            t64_patch.Description = "//////////////////////////////////////////////////////////////////////////////////////////";
           
            engine_upr = cfg.CreateEntry<string>("Engine Upgrade (T-64B)", "6TD");
            engine_upr.Comment = "Stock, 6TD (T-80UD), Super (2000 HP)";

            trans_upr = cfg.CreateEntry<string>("Transmission Upgrade (T-64B)", "Reverse");
            trans_upr.Comment = "Stock, 6TD (T-80UD), Super (6F 6R)";

            t64_ammo_type = cfg.CreateEntry<string>("AP Round (T-64B)", "3BM32");
            t64_ammo_type.Comment = "3BM32, 3BM26 (composite optimized), 3BM42 (composite optimized), 3BM46";
            

            t64_random_ammo = cfg.CreateEntry<bool>("Random AP Round (T-64B)", false);
            t64_random_ammo_pool = cfg.CreateEntry<List<string>>("Random AP Round Pool (T-64B)", random_ammo_pool);
            t64_random_ammo_pool.Comment = "3BM26, 3BM32, 3BM42, 3BM46";

            thermals = cfg.CreateEntry<bool>("Has Thermals (T-64B)", false);
            thermals.Description = " ";
            thermals.Comment = "Replaces night vision sight with thermal sight";
            thermals_quality = cfg.CreateEntry<string>("Thermals Quality (T-64B)", "High");
            thermals_quality.Comment = "Low, High";

            //has_drozd = cfg.CreateEntry<bool>("Drozd APS (T-64B)", false);
            //has_drozd.Comment = "Intercepts incoming projectiles; covers the frontal arc of the tank relative to where the turret is facing";

            zoom_snapper = cfg.CreateEntry<bool>("Quick Zoom Switch (T-64B)", true);
            zoom_snapper.Comment = "Press middle mouse to instantly switch between low and high magnification on the daysight";
        }

        private static void HandleConversion(Vehicle vic)
        {
            GameObject vic_go = vic.gameObject;

            if (vic == null) return;
            if (!vic.FriendlyName.Contains("T-64B")) return;

            WeaponSystem weapon = vic.GetComponent<WeaponsManager>().Weapons[0].Weapon;
            LoadoutManager loadout_manager = vic.GetComponent<LoadoutManager>();
            string cfg_trans = trans_upr.Value;
            string cfg_engine = engine_upr.Value;

            int rand = UnityEngine.Random.Range(0, Ammo_125mm.ap.Count);
            string ammo_str = t64_random_ammo.Value ? t64_random_ammo_pool.Value.ElementAt(rand) : t64_ammo_type.Value;

            FireControlSystem fcs = vic.GetComponentInChildren<FireControlSystem>();
            UsableOptic day_optic = Util.GetDayOptic(fcs);
            UsableOptic night_optic = day_optic.slot.LinkedNightSight.PairedOptic;

            if (zoom_snapper.Value)
                day_optic.gameObject.AddComponent<DigitalZoomSnapper>();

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

            Transform canvas = vic.transform.Find("---T64A_MESH---/HULL/TURRET/Main gun/---MAIN GUN SCRIPTS---/2A46/1G42 gunner's sight/GPS/1G42 Canvas/GameObject");
            canvas.Find("ammo text APFSDS (TMP)").gameObject.SetActive(true);
            // engine //
            if (cfg_engine != "Stock")
            {
                VehicleController this_vic_controller = vic_go.GetComponent<VehicleController>();
                Engine engine = this_vic_controller.engine;
                NwhChassis chassis = vic_go.GetComponent<NwhChassis>();

                this_vic_controller.engine.Initialize(this_vic_controller);
                this_vic_controller.engine.Start();
                Engines.Engine replacement_engine = Engines.T64Engines[cfg_engine];

                chassis._originalEnginePower = replacement_engine.MaxPower;
                engine.maxPower = replacement_engine.MaxPower;
                engine.forcedInduction.useForcedInduction = replacement_engine.Turbocharged;
            }
            // transmission //
            if (cfg_trans != "Stock")
            {
                VehicleController this_vic_controller = vic_go.GetComponent<VehicleController>();
                Transmission trans = this_vic_controller.transmission;
                NwhChassis chassis = vic_go.GetComponent<NwhChassis>();
                CruiseControl cc = this_vic_controller.drivingAssists.cruiseControl;
                chassis.Start();

                trans.Initialize(this_vic_controller);

                Transmissions.Trans reptrans = Transmissions.T72Transmissions[cfg_trans];

                trans.reverseGears = reptrans.ReverseGears;
                trans.forwardGears = reptrans.ForwardGears;
                trans.gears = reptrans.Gears;
                trans.reverseThrottleLimit = reptrans.ReverseThrottleLimit;
                chassis._maxForwardSpeed = reptrans.MaxForwardSpeed;
                chassis._maxReverseSpeed = reptrans.MaxReverseSpeed;
                cc.overspeedBrakeIntensity = reptrans.overspeedBrakeIntensity;
            }

            vic.AimablePlatforms[3].transform.Find("optic cover parent").gameObject.SetActive(false);

            if (thermals.Value)
            {
                PactThermal.Add(night_optic, thermals_quality.Value.ToLower(), true);
                vic.InfraredSpotlights[0].GetComponent<Light>().gameObject.SetActive(false);

                night_optic.Alignment = OpticAlignment.BoresightStabilized;
                night_optic.RotateAzimuth = true;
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
