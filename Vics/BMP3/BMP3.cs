using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CustomVicUtil;
using GHPC;
using GHPC.Audio;
using GHPC.Camera;
using GHPC.Crew;
using GHPC.Effects;
using GHPC.Equipment.Optics;
using GHPC.Mission;
using GHPC.Player;
using GHPC.State;
using GHPC.Utility;
using GHPC.Vehicle;
using GHPC.Weaponry;
using GHPC.Weapons;
using MelonLoader.Utils;
using ModUtil;
using NWH.VehiclePhysics;
using NWH.WheelController3D;
using UnityEngine;
using UnityEngine.AddressableAssets;
using VanillaAssetUtil.AssetUtil;

///// CONVERSION SECTIONS
// RELOAD SETUP
// TURRET DETACH SETUP
// COMPARTMENT SETUP
// INFANTRY SEATING 
// REPOSITIONING
// WEAPONS SETUP
// VEHICLE CONTROLLER SETUP

namespace PactIncreasedLethality.Vics.BMP3
{
    public class BMP3 : ModUtil.Module
    {
        internal static GameObject vis_3of70;
        internal static GameObject vis_9m117;

        private static GameObject bmp3_prefab;
        private static AssetBundle bmp3_bundle;
        private static AudioClip silence;
        private static GameObject muzzle_flash_105_prefab;
        private static GameObject stub_100_smoke_prefab;
        private static GameObject stub_100_prefab;

        private static GHPC.Weaponry.VehicleAmmoListScriptable gun_2a70_ammo_list;

        private static readonly Action<GameObject, Vehicle> on_spawned = (GameObject instance, Vehicle original_vic) =>
        {
            TrackedWheelNodeConfig wheel_node_cfg = original_vic.transform.Find("WheelControllers").GetComponent<TrackedWheelNodeConfig>();
            Transform wheel_arms = instance.transform.Find("RIG/HULL/wheel arms");
            Transform track_nodes = instance.transform.Find("RIG/HULL/tracks");

            float[] wheel_z = new float[]
            {
                1.019085f,
                0.2451292f,
                -0.6806521f,
                -1.473438f,
                -2.177661f,
                -3.055225f
            };

            for (int i = 0; i < 12; i++)
            {
                Transform arm = wheel_arms.GetChild(i);
                wheel_node_cfg.SwingArms[i] = arm.gameObject;
                wheel_node_cfg.VisualNodes[i] = arm.GetChild(0).GetChild(0).gameObject;
                wheel_node_cfg.TrackNodes[i] = track_nodes.GetChild(i).gameObject;

                int right_side = i >= 6 ? -1 : 1;
                Transform wheel_controller_tr = wheel_node_cfg.transform.GetChild(i);
                wheel_controller_tr.localPosition = new Vector3(-1.208f * right_side, 0.771f, wheel_z[i % 6]);

                WheelController wheel_controller = wheel_controller_tr.GetComponent<WheelController>();
                wheel_controller.TireRadius = 0.327f;
            }
        };

        private static void HandleConversion(Vehicle vic)
        {
            if (vic == null) return;
            if (vic.UniqueName != "PIL_BMP3") return;

            vic._friendlyName = "BMP-3";

            Transform bmp2_rig = vic.transform.Find("BMP2_rig");
            Transform bmp2_hull = bmp2_rig.Find("HULL");
            Transform bmp2_turret = bmp2_hull.Find("TURRET");

            LateFollowTarget bmp2_turret_lft = bmp2_turret.GetComponent<LateFollowTarget>();
            LateFollowTarget bmp2_hull_lft = vic.GetComponent<LateFollowTarget>();
            LateFollowTarget bmp2_mantlet_lft = bmp2_turret.Find("Main gun").GetComponent<LateFollowTarget>();
            LateFollowTarget bmp2_tc_ring_lft = bmp2_turret.Find("TC ring").GetComponent<LateFollowTarget>();

            IList<LateFollow> bmp2_hull_late_followers = bmp2_hull_lft._lateFollowers;
            IList<LateFollow> bmp2_turret_late_followers = bmp2_turret_lft._lateFollowers;
            IList<LateFollow> bmp2_mantlet_late_followers = bmp2_mantlet_lft._lateFollowers;
            IList<LateFollow> bmp2_tc_ring_late_followers = bmp2_tc_ring_lft._lateFollowers;

            Transform bmp2_tc_ring_aar = bmp2_turret.Find("TC ring/CUPOLA");
            Transform bmp2_tc_ring_aar_armour = bmp2_tc_ring_late_followers.Where(o => o.name.Contains("CUPOLA")).First().transform;

            Transform bmp2_mantlet_aar = bmp2_turret.Find("Main gun/GUN");
            Transform bmp2_mantlet_aar_armour = bmp2_mantlet_late_followers[0].transform;

            Transform bmp2_turret_aar = bmp2_turret.Find("TURRET");
            Transform bmp2_turret_aar_armour = bmp2_turret_late_followers.Where(o => o.name == "TURRET_TURRET").First().transform;

            Transform bmp3 = vic.transform.Find("bempeh3(Clone)");
            Transform bmp3_hull = bmp3.transform.Find("RIG/HULL");
            Transform bmp3_turret = bmp3_hull.transform.Find("TURRET");
            Transform bmp3_mantlet = bmp3_turret.transform.Find("MANTLET");

            Transform bmp3_turret_follower = bmp3_turret.Find("turret late follow");
            Transform bmp3_mantlet_follower = bmp3_turret.Find("mantlet late follow");
            Transform bmp3_hull_follower = bmp3_hull.Find("hull late follow");

            Compartment bmp3_hull_main_compartment = bmp3_hull_follower.Find("volumes/hull fighting compartment").GetComponent<Compartment>();
            Compartment bmp3_fuel_bay_compartment = bmp3_hull_follower.Find("volumes/fuel bay").GetComponent<Compartment>();
            Compartment bmp3_rear_bay_compartment = bmp3_hull_follower.Find("volumes/rear bay").GetComponent<Compartment>();
            Compartment bmp3_turret_compartment = bmp3_turret_follower.Find("turret fighting compartment").GetComponent<Compartment>();

            LateFollowTarget bmp3_hull_lft = bmp3_hull.gameObject.AddComponent<LateFollowTarget>();
            LateFollow bmp3_hull_lf = bmp3_hull_follower.gameObject.AddComponent<LateFollow>();
            bmp3_hull_lf.FollowTarget = bmp3_hull;
            bmp3_hull_lf.ForceToRoot = true;
            bmp3_hull_lf.enabled = true;
            bmp3_hull_lf.Awake();

            LateFollowTarget bmp3_turret_lft = bmp3_turret.gameObject.AddComponent<LateFollowTarget>();
            LateFollow bmp3_turret_lf = bmp3_turret_follower.gameObject.AddComponent<LateFollow>();
            bmp3_turret_lf.FollowTarget = bmp3_turret;
            bmp3_turret_lf.ForceToRoot = true;
            bmp3_turret_lf.enabled = true;
            bmp3_turret_lf.Awake();

            LateFollowTarget bmp3_mantlet_lft = bmp3_mantlet.gameObject.AddComponent<LateFollowTarget>();
            LateFollow bmp3_mantlet_lf = bmp3_mantlet_follower.gameObject.AddComponent<LateFollow>();
            bmp3_mantlet_lf.FollowTarget = bmp3_mantlet;
            bmp3_mantlet_lf.ForceToRoot = true;
            bmp3_mantlet_lf.enabled = true;
            bmp3_mantlet_lf.Awake();

            vic.transform.Find("BMP2_visual").gameObject.SetActive(false);
            vic.transform.Find("BMP2_markings").gameObject.SetActive(false);
            bmp2_hull.Find("numbers").gameObject.SetActive(false);
            bmp2_turret.Find("convoylight_002").gameObject.SetActive(false);
            bmp2_turret.Find("tactical marker").gameObject.SetActive(false);
            bmp2_turret.Find("tactical marker").gameObject.SetActive(false);
            bmp2_turret.Find("konkurs_azimuth").gameObject.SetActive(false);
            bmp2_turret.Find("turret scripts/R123_Prefab").gameObject.SetActive(false);

            Transform animated_scripts = bmp3.Find("animated scripts");
            AnimatedPart gun_2a70_recoil_start = animated_scripts.Find("2a70 recoil start").GetComponent<AnimatedPart>();
            AnimatedPart gun_2a70_recoil_end = animated_scripts.Find("2a70 recoil end").GetComponent<AnimatedPart>();

            AnimatedPart poop_chute_open = animated_scripts.Find("poop chute open").GetComponent<AnimatedPart>();
            AnimatedPart poop_chute_close = animated_scripts.Find("poop chute close").GetComponent<AnimatedPart>();

            Transform stub_ejection_path = bmp3_turret.Find("ejection path");
            Transform stub_torque = stub_ejection_path.Find("ejection torque");

            GameObject muzzle_flash_105 = GameObject.Instantiate(muzzle_flash_105_prefab);
            muzzle_flash_105.SetActive(true);

            /////////////////////////////////////////////////////////////////////////////////////////////////////////
            // RELOAD SETUP

            AudioSource atgm_reload_stage1 = bmp3_turret.Find("atgm stage 1 reload").GetComponent<AudioSource>();

            AudioSource atgm_reload_stage2 = bmp3_turret.Find("atgm stage 2 reload").GetComponent<AudioSource>();

            atgm_reload_stage1.clip = SharedAssets.reload_3s;

            AmmoFeed.ReloadStage[] clip_3of70_reload_stages = new AmmoFeed.ReloadStage[]
            {
                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.4f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.4f,
                    WaitForCarousel = true,
                    LessWaitSeconds = 0.2f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.2f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { poop_chute_open },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[]
                    {
                        new AmmoFeed.ReloadStage.FMODParameter()
                        {
                            Name = "WaitForCarousel",
                            Value = 0
                        }
                    }
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 1f,
                    EjectedPrefab = stub_100_prefab,
                    SpinAxis = stub_torque,
                    EjectionForward = stub_ejection_path,
                    EjectionVelocity = 6.5f,
                    Torque = 500f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 1f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { poop_chute_close },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.9f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { gun_2a70_recoil_end },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
            };

            AmmoFeed.ReloadStage[] clip_atgm_reload_stages = new AmmoFeed.ReloadStage[]
            {
                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.2f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.2f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { poop_chute_open },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 1f,
                    EjectedPrefab = stub_100_prefab,
                    SpinAxis = stub_torque,
                    EjectionForward = stub_ejection_path,
                    EjectionVelocity = 5.5f,
                    Torque = 500f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.3f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { poop_chute_close },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 5.70f,
                    StageAudio = atgm_reload_stage1,
                    StageClips = new AudioClip[] { SharedAssets.reload_9k111_7s },
                    AnimatedParts = new AnimatedPart[] { },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.01f,
                    StageAudio = atgm_reload_stage1,
                    StageClips = new AudioClip[] { silence },
                    AnimatedParts = new AnimatedPart[] { },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 8f,
                    StageAudio = atgm_reload_stage2,
                    StageClips = new AudioClip[] { SharedAssets.reload_105mm },
                    AnimatedParts = new AnimatedPart[] { },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.01f,
                    AnimatedParts = new AnimatedPart[] { gun_2a70_recoil_end },
                    StageClips = new AudioClip[] { SharedAssets.reload_105mm },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                }
            };

            AmmoFeed.ReloadStage[] gun_2a70_round_cycle_stages = new AmmoFeed.ReloadStage[] {
                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.05f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { gun_2a70_recoil_start },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },

                new AmmoFeed.ReloadStage()
                {
                    Duration = 0.3f,
                    StageClips = new AudioClip[] { },
                    AnimatedParts = new AnimatedPart[] { },
                    ClipReloadFMODParameters = new AmmoFeed.ReloadStage.FMODParameter[] {}
                },
            };

            /////////////////////////////////////////////////////////////////////////////////////////////////////////
            // TURRET DETACH SETUP
            DetachableParent detachable = bmp3_turret.Find("detach script").gameObject.AddComponent<DetachableParent>();
            detachable._chassis = vic._chassis;
            detachable.ForceReceivingLocation = bmp3_turret;
            detachable.Transform = bmp3_turret;
            detachable.MassDecreaseItem = vic.GetComponent<Rigidbody>();
            detachable.KillEngine = true;
            detachable.MassKg = 5000f;
            detachable.OverpressureTrigger = 500f;
            detachable.OverpressureToForceFactor = 140f;
            detachable.MaxTorque = 30000f;
            detachable.MinLateralForce = 25000f;
            detachable.MaxLateralForce = 35000f;
            detachable.MaxDetachForce = 200000f;
            detachable.DownforceMultiplier = 0.2f;
            detachable.LocalShiftOnDetach = new Vector3(0f, 0.05f, 0f);
            detachable.ColliderObjects = new GameObject[]
            {
                bmp3_turret.Find("thrown colliders/turret").gameObject,
                bmp3_turret.Find("thrown colliders/gun").gameObject,
            };
            detachable.ObjectsToDeactivate = new GameObject[] { };
            detachable.TransformsToLeaveBehind = new Transform[] { };
            detachable.AarHideItemsParents = new Transform[] { };
            detachable.OtherParents = new Transform[] { bmp3_turret_follower };
            detachable.enabled = true;

            /////////////////////////////////////////////////////////////////////////////////////////////////////////
            // COMPARTMENT SETUP
            FlammablesManager flammables_manager = vic.GetComponent<FlammablesManager>();
            flammables_manager.Compartments = new Compartment[]
            {
                bmp3_fuel_bay_compartment,
                bmp3_hull_main_compartment,
                bmp3_rear_bay_compartment,
                bmp3_turret_compartment
            };

            foreach (Compartment compartment in flammables_manager.Compartments)
            {
                compartment.RegisterFlammablesManager(flammables_manager);
            }

            bmp3_fuel_bay_compartment.TotalVolume = 0.2f;
            bmp3_rear_bay_compartment.TotalVolume = 2f;
            bmp3_hull_main_compartment.TotalVolume = 4f;
            bmp3_turret_compartment.TotalVolume = 3f;

            bmp3_turret_compartment.Parent = bmp3_hull_main_compartment;
            bmp3_turret_compartment.DetachThisFromParent = detachable;
            bmp3_hull_main_compartment.Detachables.Add(detachable);
            bmp3_hull_main_compartment._detachablesCumulativeOverpressure = new float[] { 0 };

            FlammablesCluster gun_2a72_flammable_cluster = new FlammablesCluster()
            {
                Items = new List<FlammableItem>()
                {
                    bmp2_turret_aar_armour.Find("AmmoRack_160X30mmAP").GetComponent<FlammableItem>(),
                    bmp2_turret_aar_armour.Find("AmmoRack_340X30mmHE").GetComponent<FlammableItem>(),
                    bmp2_turret_aar_armour.Find("AmmoRack_2000X7.62mm").GetComponent<FlammableItem>(),
                },
                TempGrowCoeff = 0.1f,
                MaxTempC = 2000f,
            };

            foreach (FlammableItem flammable in gun_2a72_flammable_cluster.Items)
            {
                // artificially lowering these otherwise the turret tosses as soon as any of the feeds are sneezed at
                flammable._tntEquivalent = flammable.name == "AmmoRack_340X30mmHE" ? 0.0165f : 0.01f;
                flammable.RegisterCluster(gun_2a72_flammable_cluster);
            }

            bmp3_turret_compartment.AddCluster(gun_2a72_flammable_cluster);
            bmp3_turret_compartment.AddCluster(new FlammablesCluster()
            {
                Items = new List<FlammableItem>()
                {
                    bmp3_turret_follower.Find("flammables/generic turret flammable").GetComponent<FlammableItem>()
                },
                _fireMarker = bmp3_turret_follower.Find("flammables/generic turret flammable"),
                TempGrowCoeff = 1f,
                MaxTempC = 2000f,
            });

            bmp3_hull_main_compartment.AddCluster(new FlammablesCluster()
            {
                Items = new List<FlammableItem>()
                {
                    bmp3_hull_follower.Find("flammables/generic hull flammable").GetComponent<FlammableItem>()
                },
                _fireMarker = bmp3_hull_follower.Find("flammables/generic hull flammable"),
                TempGrowCoeff = 1f,
                MaxTempC = 2000f,
            });

            bmp3_turret_compartment.Exits.Add(new CompartmentExit()
            {
                PositionMarker = bmp3_turret.Find("gunner hatch firemarker"),
                Closed = true,
                PressureToOpenBar = 10f,
                SourceType = FlammableSourceType.CrewHatch,
                Radius = 0.1f,
                FlameHeightThreshold = 0.2f,
                KillFireWhenDetached = true,
                DetachTrigger = detachable,
                AnimatedParts = new AnimatedPart[] { },
                Name = "gunner hatch"
            });

            bmp3_turret_compartment.Exits.Add(new CompartmentExit()
            {
                PositionMarker = bmp3_turret.Find("commander hatch firemarker"),
                Closed = true,
                PressureToOpenBar = 10f,
                SourceType = FlammableSourceType.CrewHatch,
                Radius = 0.1f,
                FlameHeightThreshold = 0.2f,
                KillFireWhenDetached = true,
                DetachTrigger = detachable,
                AnimatedParts = new AnimatedPart[] { },
                Name = "commander hatch",
            });

            bmp3_hull_main_compartment.Exits.Add(new CompartmentExit()
            {
                PositionMarker = bmp3_hull_follower.Find("hole firemarker"),
                Closed = true,
                KillFireWhenDetached = false,
                PressureToOpenBar = 0f,
                SourceType = FlammableSourceType.TopLarge,
                Radius = 1f,
                FlameHeightThreshold = 0f,
                DetachTrigger = detachable,
                AnimatedParts = new AnimatedPart[] { },
                Name = "hole",
                _compartment = bmp3_hull_main_compartment
            });

            foreach (CompartmentExit exit in bmp3_turret_compartment.Exits)
            {
                detachable.DidDetach += exit.DetachTriggered;
                exit._compartment = bmp3_turret_compartment;
            }

            //todo: make this less jank
            bmp3_hull_main_compartment.Exits.AddRange(bmp3_turret_compartment.Exits);
            detachable.DidDetach += bmp3_hull_main_compartment.Exits[0].DetachTriggered;

            CrewManager crew_manager = vic.GetComponent<CrewManager>();
            crew_manager.GetCrewMember(CrewPosition.Driver).Compartment = bmp3_hull_main_compartment;
            crew_manager.GetCrewMember(CrewPosition.Gunner).Compartment = bmp3_turret_compartment;
            crew_manager.GetCrewMember(CrewPosition.Commander).Compartment = bmp3_turret_compartment;

            bmp3_turret_compartment.FireStarted += crew_manager.DoFireEvacuation;
            bmp3_hull_main_compartment.FireStarted += crew_manager.DoFireEvacuation;
            bmp3_rear_bay_compartment.FireStarted += crew_manager.DoFireEvacuation;

            bmp3_turret_compartment.IsCrewCompartment = true;
            bmp3_hull_main_compartment.IsCrewCompartment = true;

            /////////////////////////////////////////////////////////////////////////////////////////////////////////
            // INFANTRY SEATING





            /////////////////////////////////////////////////////////////////////////////////////////////////////////
            // REPOSITIONING
            bmp2_turret.Find("turret scripts").SetParent(bmp3_turret);
            bmp2_turret.Find("Main gun/mantlet scripts").SetParent(bmp3_turret.Find("MANTLET"));

            AimablePlatform turret_platform = bmp3_turret.Find("turret scripts").GetComponent<AimablePlatform>();
            turret_platform.Transform = bmp3_turret;

            AimablePlatform mantlet_platform = bmp3_turret.Find("MANTLET/mantlet scripts").GetComponent<AimablePlatform>();
            mantlet_platform.Transform = bmp3_turret.Find("MANTLET");

            Util.Reposition
            (
                target: vic.transform.Find("Particles/Exhaust BMP"),
                to: bmp3.Find("exhaust marker"),
                delete_to: true
            );


            Util.Reposition
            (
                target: bmp2_turret_lft.LateFollowers[1].transform.Find("COMMANDER"),
                to: bmp3_turret_follower.Find("commander marker"),
                delete_to: true
            );

            Util.Reposition
            (
                target: bmp2_turret_lft.LateFollowers[1].transform.Find("GUNNER"),
                to: bmp3_turret_follower.Find("gunner marker"),
                delete_to: true
            );

            Util.Reposition
            (
                target: vic.transform.Find("DRIVER"),
                to: bmp3.Find("driver marker"),
                delete_to: true
            );

            Util.Reposition
            (
                target: vic.DesignatedCameraSlots.Where(o => o.name == "commander head").First().transform,
                to: bmp3_turret.transform.Find("commander head"),
                delete_to: true
            );

            Util.Reposition
            (
                targets: new Transform[] 
                {
                    bmp2_turret.Find("fire control"),
                    bmp2_turret.Find("gunner day sight 1P3-3"), 
                    bmp2_turret.Find("gunner night sight 1P3-3") 
                },
                to: bmp3_turret.transform.Find("gps"),
                delete_to: true
            );

            Util.Reposition
            (
                targets: new Transform[] 
                {
                    bmp3_mantlet.Find("mantlet scripts/30mm Gun 2A42"), 
                    bmp2_turret.Find("Main gun/Muzzle identity")
                },
                to: bmp3_turret.transform.Find("MANTLET/2a72 muzzle identity"),
                delete_to: true
            );

            Util.Reposition
            (
                target: bmp3_mantlet.Find("mantlet scripts/7.62mm Machine Gun PKT"),
                to: bmp3_turret.transform.Find("MANTLET/pkt muzzle identity"),
                delete_to: true
            );

            Util.Reposition
            (
                targets: new Transform[]
                {
                    bmp2_turret.Find("konkurs_azimuth/konkurs_elevation/launcher elevation/Launcher 9P135M"),
                    muzzle_flash_105.transform
                },
                to: bmp3_mantlet.transform.Find("2a70 muzzle identity"),
                delete_to: false
            );

            Util.Reposition
            (
                targets: new Transform[]
                {
                    bmp2_mantlet_aar.Find("MG_Coax_PKT_7.62mm"),
                    bmp2_mantlet_aar_armour.Find("MG_Coax_PKT_7.62mm")
                },
                to: bmp3_mantlet_follower.Find("MG_Coax_PKT_7.62mm marker"),
                delete_to: true
            );

            Util.Reposition
            (
                targets: new Transform[]
                {
                    bmp2_tc_ring_aar.Find("Commander_Periscope_TKN-3B_001"),
                    bmp2_tc_ring_aar_armour.Find("Commander_Periscope_TKN-3B_001")
                },
                to: bmp3_turret_follower.Find("Commander_Periscope_TKN-3B_001 marker"),
                delete_to: true
            );

            foreach (string part_id in BMP3Constants.bmp2_turret_lf_reposition)
            {
                Util.Reposition
                (
                    targets: new Transform[]
                    {
                        bmp2_turret_aar.Find(part_id),
                        bmp2_turret_aar_armour.Find(part_id)
                    },
                    to: bmp3_turret_follower.Find(part_id + " marker"),
                    delete_to: true
                );
            }

            LateFollow bmp2_turret_aar_armour_lf = bmp2_turret_aar_armour.GetComponent<LateFollow>();
            bmp2_turret_late_followers.Remove(bmp2_turret_aar_armour_lf);
            Component.DestroyImmediate(bmp2_turret_aar_armour_lf);

            Util.Reposition
            (
                targets: new Transform[]
                {
                    bmp2_turret_aar,
                    bmp2_turret_aar_armour
                },
                to: bmp3_turret_follower.Find("TURRET marker"),
                delete_to: true
            );

            bool turret_search_non_retained(Transform o) 
            {
                return o.name != "TURRET" && !BMP3Constants.bmp2_turret_lf_retained.Contains(o.name);
            }

            List<Transform> bmp2_turret_aar_delete = bmp2_turret_aar.GetComponentsInChildren<Transform>()
                .Where(turret_search_non_retained).ToList();

            List<Transform> bmp2_turret_aar_armour_delete = bmp2_turret_aar_armour.GetComponentsInChildren<Transform>()
                .Where(turret_search_non_retained).ToList();

            List<Transform> bmp2_turret_delete_combined = new List<Transform>(bmp2_turret_aar_delete);
            bmp2_turret_delete_combined.AddRange(bmp2_turret_aar_armour_delete);

            foreach (Transform t in bmp2_turret_delete_combined)
            {
                if (t != null)
                {
                    GameObject.DestroyImmediate(t.gameObject);
                }
            }

            void destroy_followers(IList<LateFollow> followers)
            {
                foreach (LateFollow f in followers)
                {
                    GameObject.DestroyImmediate(f.gameObject);
                }

                followers.Clear();
            }

            destroy_followers(bmp2_hull_late_followers);
            destroy_followers(bmp2_mantlet_late_followers);
            destroy_followers(bmp2_turret_late_followers);
            destroy_followers(bmp2_tc_ring_late_followers);

            GameObject.DestroyImmediate(vic.transform.Find("BMP2 AAR visuals only").gameObject);
            GameObject.DestroyImmediate(bmp2_tc_ring_aar.gameObject);
            GameObject.DestroyImmediate(bmp2_mantlet_aar.gameObject);

            /////////////////////////////////////////////////////////////////////////////////////////////////////////
            // WEAPONS SETUP
            List<CameraSlot> designated_camera_slots_temp = vic._designatedCameraSlots.ToList();
            designated_camera_slots_temp.RemoveAt(2);
            vic._designatedCameraSlots = designated_camera_slots_temp.ToArray();

            if (vic.GetInstanceID() == PlayerInput.Instance.CurrentPlayerUnit.GetInstanceID())
            {
                CameraManager.Instance.RescanCamSlots(vic._designatedCameraSlots);
            }

            LoadoutManager loadout_manager = vic.LoadoutManager;

            WeaponSystemInfo ws_gun_pk = loadout_manager._weaponsManager.GetWeaponInfoByRole(WeaponSystemRole.Coaxial);

            WeaponSystemInfo ws_gun_2a70 = loadout_manager._weaponsManager.GetWeaponInfoByRole(WeaponSystemRole.MountedLauncher);
            WeaponSystem wpn_gun_2a70 = ws_gun_2a70.Weapon;

            WeaponSystemInfo ws_gun_30_2a72 = loadout_manager._weaponsManager.GetWeaponInfoByRole(WeaponSystemRole.MainGun);
            WeaponSystem wpn_gun_30_2a72 = ws_gun_30_2a72.Weapon;

            FireControlSystem fcs = wpn_gun_30_2a72.FCS;
            UsableOptic day_optic = Util.GetDayOptic(fcs);

            Transform autoloader_carousel = bmp3_turret_follower.Find("autoloader/carousel");

            wpn_gun_2a70.Feed.ReloadMode = AmmoFeed.DoctrinalReloadMode.SwitchableAutomatic;

            GHPC.Weapons.AmmoRack gun_2a70_rack = wpn_gun_2a70.Feed.ReadyRack;
            gun_2a70_rack.Name = "autoloader carousel";
            gun_2a70_rack.ClipTypes = new AmmoType.AmmoClip[] { Ammo_100mm.clip_3of70 };
            gun_2a70_rack.ClipCapacity = 22;
            gun_2a70_rack.UseVisibleRounds = true;
            gun_2a70_rack.StoredClips.Clear();
            gun_2a70_rack._compartment = bmp3_turret_compartment;
            gun_2a70_rack.Flammables._fireMarker = autoloader_carousel;

            for (int i = 0; i < 22; i++)
            {
                gun_2a70_rack.VisualSlots.Add(autoloader_carousel.GetChild(i));
                gun_2a70_rack.AddVisibleClip(i, Ammo_100mm.clip_3of70, false);
            }

            bmp3_hull_main_compartment.AddCluster(gun_2a70_rack.Flammables);

            LoadoutManager.RackLoadout hull_3of70_loadout = new LoadoutManager.RackLoadout();
            hull_3of70_loadout.Name = "rear hull rack";
            hull_3of70_loadout.AdditiveRestockCapacities = new int[] { };
            hull_3of70_loadout.AmmoCounts = new int[] { };
            hull_3of70_loadout.ForbiddenAmmoIndices = new int[] { };
            hull_3of70_loadout.FixedChoices = new LoadoutManager.RackLoadoutFixedChoice[] { };
            hull_3of70_loadout.OverrideInitialClips = new GHPC.Weaponry.AmmoClipCodexScriptable[] { };
            hull_3of70_loadout.Rack = bmp3_hull_follower.Find("hull rack").GetComponent<GHPC.Weapons.AmmoRack>();

            LoadoutManager.RackLoadout hull_atgm_loadout = new LoadoutManager.RackLoadout();
            hull_atgm_loadout.Name = "missile hull rack";
            hull_atgm_loadout.AdditiveRestockCapacities = new int[] { };
            hull_atgm_loadout.AmmoCounts = new int[] { };
            hull_atgm_loadout.ForbiddenAmmoIndices = new int[] { };
            hull_atgm_loadout.FixedChoices = new LoadoutManager.RackLoadoutFixedChoice[] { };
            hull_atgm_loadout.OverrideInitialClips = new GHPC.Weaponry.AmmoClipCodexScriptable[] { };
            hull_atgm_loadout.Rack = bmp3_hull_follower.Find("hull atgm rack").GetComponent<GHPC.Weapons.AmmoRack>();

            LoadoutManager.RackLoadout autoloader_rack_loadout = loadout_manager.RackLoadouts[0];
            autoloader_rack_loadout.Name = "autoloader carousel";
            autoloader_rack_loadout.Rack = gun_2a70_rack;

            loadout_manager.RackLoadouts = new LoadoutManager.RackLoadout[]
            {
                autoloader_rack_loadout,
                hull_3of70_loadout,
                hull_atgm_loadout,
            };
            loadout_manager._loadedAmmoList = gun_2a70_ammo_list;
            loadout_manager.WeaponIndex = 1;
            loadout_manager.NoRestocking = false;

            foreach (LoadoutManager.RackLoadout rack_loadout in loadout_manager.RackLoadouts)
            {
                rack_loadout.Rack.AmmoSetupChanged -= loadout_manager.RefreshSnapshot;
                rack_loadout.Rack.AmmoSetupChanged += loadout_manager.RefreshSnapshot;
            }

            AmmoCarousel ammo_carousel = bmp3_turret_follower.Find("autoloader").gameObject.AddComponent<AmmoCarousel>();
            ammo_carousel.RotationTransform = autoloader_carousel;
            ammo_carousel.Mode = AmmoCarousel.RotationMode.Bidirectional;
            ammo_carousel.Acceleration = 50f;
            ammo_carousel.RotationSpeedDegreesPerSecond = 70f;
            ammo_carousel.Rack = wpn_gun_2a70.Feed.ReadyRack;
            ammo_carousel.Feed = wpn_gun_2a70.Feed;
            ammo_carousel.Capacity = 22;
            ammo_carousel.enabled = true;

            CameraSlot day_slot = day_optic.slot;
            day_slot.ZoomInAudioEvent = "event:/Effects/Optic/Optic_Zoom_In";
            day_slot.ZoomOutAudioEvent = "event:/Effects/Optic/Optic_Zoom_Out";
            day_slot.DefaultFov = 6.6f;
            day_slot.OtherFovs = new float[] { 3.5f };
            day_slot.ExclusiveWeapons = new WeaponSystem[] { };
            day_slot.LinkedNightSight.ExclusiveWeapons = new WeaponSystem[] { };
            day_slot.VibrationBlurScale = 0.1f;
            day_slot.VibrationShakeMultiplier = 0.05f;

            day_optic.Alignment = OpticAlignment.BoresightStabilized;
            day_optic.RotateAzimuth = true;

            fcs.WeaponAuthoritative = false;
            fcs.MaxLaserRange = 4000f;
            fcs.LaserAim = LaserAimMode.ImpactPoint;
            fcs.SuperelevateWeapon = true;
            List<WeaponSystem> temp_linked = fcs.LinkedWeaponSystems.ToList();
            temp_linked.Add(wpn_gun_2a70);
            fcs.LinkedWeaponSystems = temp_linked.ToArray();

            ws_gun_pk.ExcludeFromFcsUpdates = true;

            ws_gun_2a70.Name = "100mm cannon 2A70";
            ws_gun_2a70.FCS = fcs;
            ws_gun_2a70.ExcludeFromFcsUpdates = false;

            muzzle_flash_105.transform.localEulerAngles = Vector3.zero;
            muzzle_flash_105.transform.localPosition = new Vector3(0f, 0f, 4.394f);
            muzzle_flash_105.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            wpn_gun_2a70._muzzleEffects = new ParticleSystem[]
            {
                muzzle_flash_105.GetComponent<ParticleSystem>()
            };

            wpn_gun_2a70._muzzleIdentity = bmp3_mantlet.transform.Find("2a70 muzzle identity");
            wpn_gun_2a70.FCS = fcs;
            wpn_gun_2a70.TriggerAudioController = null;
            wpn_gun_2a70.WireGuided = false;
            wpn_gun_2a70.TriggerHoldTime = 0f;
            wpn_gun_2a70.WeaponSound.SingleShotEventPaths[0] = "event:/Weapons/canon_105mm-L7";
            wpn_gun_2a70.WeaponSound.LoopEventPath = "2a70";
            wpn_gun_2a70.Impulse = 3500f;
            wpn_gun_2a70._impulseLocation = bmp3_turret.Find("MANTLET");
            wpn_gun_2a70.BaseDeviationAngle = 0.060f;

            wpn_gun_2a70.Feed.RoundCycleStages = gun_2a70_round_cycle_stages;
            wpn_gun_2a70.Feed._clipReloadFMODEvent = "event:/Effects/Reload/MZ_Autoloader";
            wpn_gun_2a70.Feed.Carousel = ammo_carousel;
            wpn_gun_2a70.Feed.ClipReloadStages = clip_3of70_reload_stages;
            wpn_gun_2a70.Feed.HumanLoaded = false;
            wpn_gun_2a70.Feed.AmmoTypeInBreech = null;
            wpn_gun_2a70.Feed.Start();

            MissileGuidanceUnit mgu = fcs.gameObject.AddComponent<MissileGuidanceUnit>();
            mgu.AimElement = fcs.transform;
            wpn_gun_2a70.GuidanceUnit = mgu;
            wpn_gun_2a70.Feed._missileGuidance = mgu;

            ClipRackMap gun_2a70_cfmap = new ClipRackMap();
            gun_2a70_cfmap.Insert(Ammo_100mm.clip_3of70, wpn_gun_2a70.Feed.ReadyRack);
            gun_2a70_cfmap.Insert(Ammo_100mm.clip_9m117_bmp3, hull_atgm_loadout.Rack);
            gun_2a70_cfmap.OnChange = (AmmoType.AmmoClip queued_clip) =>
            {
                AmmoType ammo_type = queued_clip.MinimalPattern[0].AmmoType;
                AmmoFeed feed = wpn_gun_2a70.Feed;
                if (ammo_type.Guidance > AmmoType.GuidanceType.Unguided)
                {
                    feed.HumanLoaded = true;
                    feed._clipReloadFMODEvent = "";
                    feed.Carousel = null;
                    feed.ClipReloadStages = clip_atgm_reload_stages;
                    feed._totalReloadTime = 15.45f;
                    return;
                }

                feed.HumanLoaded = false;
                feed._clipReloadFMODEvent = "event:/Effects/Reload/MZ_Autoloader";
                feed.Carousel = ammo_carousel;
                feed.ClipReloadStages = clip_3of70_reload_stages;
            };
            MultiReadyRackManager.Register(wpn_gun_2a70.GetInstanceID(), gun_2a70_cfmap);

            ws_gun_30_2a72.Name = "30mm gun 2A72";
            wpn_gun_30_2a72.name = "bmp3 2a72";
            wpn_gun_30_2a72.CodexEntry = null;
            wpn_gun_30_2a72.BaseDeviationAngle = 0.155f;
            wpn_gun_30_2a72._cycleTimeSeconds = 0.16f;
            wpn_gun_30_2a72.Feed._totalCycleTime = 0.16f;
            wpn_gun_30_2a72.WeaponSound.SingleShotByDefault = true;
            wpn_gun_30_2a72.WeaponSound.SingleShotMode = true;
            wpn_gun_30_2a72.WeaponSound.SingleShotEventPaths = new string[] { "actually_2a72" };
            wpn_gun_30_2a72.Feed.ReadyRack._compartment = bmp3_turret_compartment;

            Sozh.Add(day_optic, wpn_gun_30_2a72, wpn_gun_2a70);

            detachable.AddDetachablesFromTransform(bmp3_turret);

            /////////////////////////////////////////////////////////////////////////////////////////////////////////
            // VEHICLE CONTROLLER SETUP
            NwhChassis chassis = vic.GetComponent<NwhChassis>();
            chassis._maxForwardSpeed = 21f;
            chassis._maxReverseSpeed = 6.3f;

            VehicleController vic_controller = vic.GetComponent<VehicleController>();
            vic_controller.engine.power = 500f;
            vic_controller.engine.maxRPM = 5000f;

            Tracks tracks = vic_controller.tracks;
            tracks.leftTrackRenderer = bmp3.transform.Find("LEFT TRACK").GetComponent<SkinnedMeshRenderer>();
            tracks.rightTrackRenderer = bmp3.transform.Find("RIGHT TRACK").GetComponent<SkinnedMeshRenderer>();
            tracks.leftMat = tracks.leftTrackRenderer.material;
            tracks.rightMat = tracks.rightTrackRenderer.material;
            tracks.uvDirection = new Vector2(0f, -0.8f);
        }

        private static IEnumerator Convert(GameState _)
        {
            foreach (Vehicle vic in Mod.vics)
            {
                HandleConversion(vic);
            }

            yield break;
        }

        public override void UnloadDynamicAssets()
        {
            CustomEjectorPrefab.Remove("bmp3 100mm stub");
        }

        public override void LoadDynamicAssets()
        {
            muzzle_flash_105_prefab = AssetUtilApi.CloneVanillaGameObject("T55A", "Gun Scripts/100mm Gun D-10T/GameObject/105mm Muzzle Flash");
            stub_100_smoke_prefab = AssetUtilApi.CloneVanillaGameObject("MARDER1A2", "gun scripts/20mm Gun MK20/Marder Vent Smoke long");

            // TODO update asset util to support this
            AssetUtilApi.LoadVanillaVehicle("T72M1", temp: true);
            GameObject stub_125 = Resources.FindObjectsOfTypeAll<ObjectImpactAudioEmitter>()
                .Where(o => o.name == "125mm charge endcap new").First().gameObject;

            stub_125.SetActive(false);

            stub_100_prefab = GameObject.Instantiate(stub_125);
            stub_100_prefab.transform.localScale = new Vector3(80f, 80f, 80f);
            stub_100_prefab.GetComponent<DestroyInSeconds>().enabled = false;
            stub_100_prefab.GetComponent<Rigidbody>().useGravity = false;
            stub_100_smoke_prefab.transform.SetParent(stub_100_prefab.transform);
            stub_100_smoke_prefab.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            stub_100_smoke_prefab.transform.localScale = new Vector3(1f, 1f, 1f);

            CustomEjectorPrefab custom_ejector_script = stub_100_prefab.AddComponent<CustomEjectorPrefab>();
            custom_ejector_script.Id = "bmp3 100mm stub";
            custom_ejector_script.HasSmoke = true;

            stub_100_prefab.SetActive(true);
            stub_125.SetActive(true);

            gun_2a70_ammo_list = new GHPC.Weaponry.VehicleAmmoListScriptable
            {
                AmmoClips = new GHPC.Weaponry.AmmoClipCodexScriptable[2]
            };
            gun_2a70_ammo_list.AmmoClips[0] = Ammo_100mm.clip_codex_3of70;
            gun_2a70_ammo_list.AmmoClips[1] = Ammo_100mm.clip_codex_9m117_bmp3;
        }

        public override void LoadStaticAssets()
        {
            bmp3_bundle = AssetBundle.LoadFromFile(Path.Combine(MelonEnvironment.ModsDirectory + "/PIL", "bmp3"));

            silence = bmp3_bundle.LoadAsset<AudioClip>("silence.wav");
            silence.hideFlags = HideFlags.DontUnloadUnusedAsset;

            Texture bmp3_albedo = bmp3_bundle.LoadAsset<Texture>("bmp3 albedo.TGA");
            Texture bmp3_occlusion = bmp3_bundle.LoadAsset<Texture>("bmp3 ao.png");
            Texture bmp3_normal = bmp3_bundle.LoadAsset<Texture>("bmp3 normal.TGA");
            Texture bmp3_sm = bmp3_bundle.LoadAsset<Texture>("bmp3 sm.png");

            Texture bmp3_track_albedo = bmp3_bundle.LoadAsset<Texture>("bmp3 track albedo.png");
            Texture bmp3_track_occlusion = bmp3_bundle.LoadAsset<Texture>("bmp3 track ao.png");
            Texture bmp3_track_normal = bmp3_bundle.LoadAsset<Texture>("bmp3 track normal.TGA");
            Texture bmp3_track_sm = bmp3_bundle.LoadAsset<Texture>("bmp3 track sm.png");

            bmp3_prefab = bmp3_bundle.LoadAsset<GameObject>("bempeh3.prefab");
            bmp3_prefab.hideFlags = HideFlags.DontUnloadUnusedAsset;

            vis_3of70 = bmp3_bundle.LoadAsset<GameObject>("3of70 vis.prefab");
            vis_3of70.AddComponent<AmmoStoredVisual>();
            vis_3of70.hideFlags = HideFlags.DontUnloadUnusedAsset;
            Helpers.ProcessCVScripts(vis_3of70.transform);

            vis_9m117 = bmp3_bundle.LoadAsset<GameObject>("9m117 vis.prefab");
            vis_9m117.AddComponent<AmmoStoredVisual>();
            vis_9m117.hideFlags = HideFlags.DontUnloadUnusedAsset;
            Helpers.ProcessCVScripts(vis_9m117.transform);

            Transform bmp3_hull = bmp3_prefab.transform.Find("RIG/HULL");
            Transform bmp3_turret = bmp3_hull.transform.Find("TURRET");

            Transform bmp3_hull_follower = bmp3_hull.transform.Find("hull late follow");
            Transform bmp3_turret_follower = bmp3_turret.Find("turret late follow");
            Transform bmp3_mantlet_follower = bmp3_turret.Find("mantlet late follow");

            foreach (Transform thrown_collider in bmp3_turret.Find("thrown colliders"))
            {
                thrown_collider.gameObject.tag = "Penetrable";
                thrown_collider.gameObject.layer = 14;
                //thrown_collider.GetComponent<MeshCollider>().material = Resources.FindObjectsOfTypeAll<PhysicMaterial>().Where(o => o.name == "Thrown turret").First();
            }

            Transform[] compartments = new Transform[]
            {
                bmp3_hull_follower.Find("volumes/hull fighting compartment"),
                bmp3_hull_follower.Find("volumes/fuel bay"),
                bmp3_hull_follower.Find("volumes/rear bay"),
                bmp3_turret_follower.Find("turret fighting compartment")
            };

            foreach(Transform compartment in compartments)
            {
                compartment.gameObject.tag = "Compartment";
                compartment.gameObject.layer = 8;
                Compartment compartment_comp = compartment.gameObject.AddComponent<Compartment>();
                compartment_comp.Name = compartment.name;
            }

            Transform autoloader_carousel = bmp3_turret_follower.Find("autoloader/carousel");
            for (int i = 0; i < 22; i++)
            {
                AmmoVisualPlaceholder placeholder = autoloader_carousel.GetChild(i).gameObject.AddComponent<AmmoVisualPlaceholder>();
                placeholder.RackIndex = i;
            }

            // 3of70 hull rack
            Transform hull_3of70_rack_transform = bmp3_hull_follower.Find("hull rack");
            GHPC.Weapons.AmmoRack hull_3of70_rack = hull_3of70_rack_transform.gameObject.AddComponent<GHPC.Weapons.AmmoRack>();
            hull_3of70_rack.Name = "rear hull rack";
            hull_3of70_rack._initialClipCounts = new int[] { 18 };
            hull_3of70_rack.ClipTypes = new AmmoType.AmmoClip[] { Ammo_100mm.clip_3of70 };
            hull_3of70_rack.UseVisibleRounds = true;
            hull_3of70_rack._compartment = bmp3_hull_follower.Find("volumes/rear bay").GetComponent<Compartment>();

            for (int i = 0; i < 18; i++)
            {
                AmmoVisualPlaceholder placeholder = hull_3of70_rack_transform.GetChild(i).gameObject.AddComponent<AmmoVisualPlaceholder>();
                placeholder.RackIndex = i;
            }

            //atgm hull rack
            Transform hull_atgm_rack_transform = bmp3_hull_follower.Find("hull atgm rack");
            GHPC.Weapons.AmmoRack hull_atgm_rack = hull_atgm_rack_transform.gameObject.AddComponent<GHPC.Weapons.AmmoRack>();
            hull_atgm_rack.Name = "ATGM hull rack";
            hull_atgm_rack._initialClipCounts = new int[] { 5 };
            hull_atgm_rack.ClipTypes = new AmmoType.AmmoClip[] { Ammo_100mm.clip_9m117_bmp3 };
            hull_atgm_rack.UseVisibleRounds = true;
            hull_atgm_rack._compartment = bmp3_hull_follower.Find("volumes/hull fighting compartment").GetComponent<Compartment>();

            for (int i = 0; i < 5; i++)
            {
                AmmoVisualPlaceholder placeholder = hull_atgm_rack_transform.GetChild(i).gameObject.AddComponent<AmmoVisualPlaceholder>();
                placeholder.RackIndex = i;
            }

            Transform wheel_arms = bmp3_hull.Find("wheel arms");

            Transform[] wheel_arms_transforms = new Transform[12];
            for (int i = 0; i < 12; i++)
            {
                wheel_arms_transforms[i] = wheel_arms.GetChild(i);
            }

            for (int i = 0; i < 12; i++)
            {
                Transform arm = wheel_arms_transforms[i];
                GameObject rotator = new GameObject();
                rotator.name = "rotator " + arm.name;
                rotator.transform.SetParent(wheel_arms);
                rotator.transform.position = arm.position;
                rotator.transform.localEulerAngles = new Vector3(-213.965f, 0f, 180f);
                arm.SetParent(rotator.transform);
            }

            Dictionary<string, ArmorCodexScriptable> armour_codices = new Dictionary<string, ArmorCodexScriptable>()
            {
                ["abt102"] = Armour.alloy_abt102_armour,
                ["hha"] = Armour.hhs_bt70sh_armour,
                ["fuel"] = Armour.fuel_tank_bmp3_armour
            };

            Helpers.ProcessCVScripts(bmp3_prefab.transform.Find("animated scripts"));
            Helpers.ProcessCVScripts(bmp3_hull_follower.Find("hull armour"), armour_codices);
            Helpers.ProcessCVScripts(bmp3_turret_follower.Find("turret armour"), armour_codices);
            Helpers.ProcessCVScripts(bmp3_mantlet_follower.transform.Find("mantlet armour"), armour_codices);
            Helpers.ProcessCVScripts(bmp3_turret_follower.Find("autoloader"));
            Helpers.ProcessCVScripts(bmp3_turret_follower.Find("flammables"));
            Helpers.ProcessCVScripts(bmp3_hull_follower.Find("flammables"));

            Material bmp3_material = Resources.FindObjectsOfTypeAll<Material>().Where(o => o.name == "MI_East_IFV_BMP3_01").First();
            Material bmp3_track_material = Resources.FindObjectsOfTypeAll<Material>().Where(o => o.name == "MI_East_IFV_BMP3_02").First();

            Util.MakeGhpcMat(bmp3_material,
                albedo: bmp3_albedo,
                occlusion: bmp3_occlusion,
                normal: bmp3_normal,
                smoothness: bmp3_sm
            );

            Util.MakeGhpcMat(bmp3_track_material,
                albedo: bmp3_track_albedo,
                occlusion: bmp3_track_occlusion,
                normal: bmp3_track_normal,
                smoothness: bmp3_track_sm,
                tracks: true
            );

            CustomSpawnInfo bmp3_spawn_info = new CustomSpawnInfo()
            {              
                Prefab = bmp3_prefab,
                Id = "PIL_BMP3",
                TargetId = "BMP2_SA",
                Name = "BMP-3",
                OnSpawned = on_spawned,
            };

            CustomSpawnHandler.RegisterCustomVic(bmp3_spawn_info);

            UnitPrefabLookupScriptable unit_prefab_lookup = Resources.FindObjectsOfTypeAll<UnitPrefabLookupScriptable>().First();
            List<UnitPrefabLookupScriptable.UnitPrefabMetadata> all_units_list = unit_prefab_lookup.AllUnits.ToList();

            UnitPrefabLookupScriptable.UnitPrefabMetadata bmp2_metadata = all_units_list.Where(o => o.Name == "BMP2_SA").First();

            all_units_list.Add(new UnitPrefabLookupScriptable.UnitPrefabMetadata()
            {
                AllowInCustomizer = true,
                Class = UnitClass.IFV,
                Army = Resources.FindObjectsOfTypeAll<ArmyBasicInfoScriptable>().Where(o => o.name == "USSR").First(),
                DecalLayout = GHPC.AI.Platoons.PlatoonDecalHelper.DecalLayoutPreset.Simple3,
                PrefabReference = bmp2_metadata.PrefabReference,
                BaseAmmoClipsReference = new AssetReference(),
                UseDecalLayout = false,
                AlternativeClasses = new UnitClass[] { UnitClass.APC, UnitClass.Scout },
                Name = "PIL_BMP3",
                FriendlyName = "BMP-3"
            });

            unit_prefab_lookup.AllUnits = all_units_list.ToArray();
        }

        public static void Init()
        {
            //if (!t72_patch.Value) return;

            StateController.RunOrDefer(GameState.PlayerReady, new GameStateEventHandler(Convert), GameStatePriority.Medium);
        }
    }
}
