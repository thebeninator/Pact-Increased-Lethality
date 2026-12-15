using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ActiveProtectionSystem;
using GHPC;
using GHPC.Effects.Voices;
using GHPC.Equipment.Optics;
using GHPC.State;
using GHPC.Utility;
using GHPC.Vehicle;
using GHPC.Weaponry;
using GHPC.Weapons;
using MelonLoader;
using MelonLoader.Utils;
using ModUtil;
using NWH.VehiclePhysics;
using Reticle;
using TMPro;
using UnityEngine;
using VanillaAssetUtil.AssetUtil;

namespace PactIncreasedLethality
{
    public class T55 : Module
    {
        internal static GameObject range_readout;
        internal static ReticleSO reticleSO;
        internal static ReticleMesh.CachedReticle reticle_cached;

        static AmmoClipCodexScriptable clip_codex_3bm25;
        static AmmoType.AmmoClip clip_3bm25;
        static AmmoCodexScriptable ammo_codex_3bm25;
        static AmmoType ammo_3bm25;
        static GameObject ammo_3bm25_vis = null;

        static AmmoClipCodexScriptable clip_codex_3bk17m;
        static AmmoType.AmmoClip clip_3bk17m;
        static AmmoCodexScriptable ammo_codex_3bk17m;
        static AmmoType ammo_3bk17m;
        static GameObject ammo_3bk17m_vis = null;

        internal static AmmoClipCodexScriptable clip_codex_9m117;
        static AmmoType.AmmoClip clip_9m117;
        static AmmoCodexScriptable ammo_codex_9m117;
        static AmmoType ammo_9m117;
        static GameObject ammo_9m117_vis = null;

        static AmmoType ammo_9m111;

        static MelonPreferences_Entry<bool> t55_patch;
        static MelonPreferences_Entry<bool> soviet_t55a;
        static GameObject soviet_crew_voice;
        static MelonPreferences_Entry<bool> use_3bk17m;
        static MelonPreferences_Entry<bool> use_3bm25;
        static MelonPreferences_Entry<bool> use_br412d;
        static MelonPreferences_Entry<bool> use_9m117;
        static MelonPreferences_Entry<bool> better_stab;
        static MelonPreferences_Entry<bool> has_lrf;
        static MelonPreferences_Entry<bool> has_drozd;
        static MelonPreferences_Entry<bool> tpn3;
        static MelonPreferences_Entry<bool> applique;
        static MelonPreferences_Entry<bool> engine_upr;
        static MelonPreferences_Entry<int> max_drozd;

        static MelonPreferences_Entry<int> drozd_min_engage_caliber;
        static MelonPreferences_Entry<float> drozd_intercept_delay;
        static MelonPreferences_Entry<float> drozd_min_engage_velocity;
        static MelonPreferences_Entry<float> drozd_max_engage_velocity;

        static GameObject t55am_lrf;
        static GameObject t55am_kit;
        static Mesh t55am_hull;
        static Texture2D cleaned_texture;

        static Mesh t55_drozd_turret;
        static GameObject t55_drozd;

        private static AmmoType ammo_3bk5m;
        private static AmmoType ammo_3of412;
        private static AmmoType ammo_3bm20;
        private static AmmoClipCodexScriptable clip_codex_br412d;
        private static APSSchema drozd_schema = new APSSchema();

        private static Dictionary<int, int> DrozdPlatoonTracker = new Dictionary<int, int>();

        public static void Config(MelonPreferences_Category cfg)
        {
            t55_patch = cfg.CreateEntry<bool>("T-55 Patch", true);


            soviet_t55a = cfg.CreateEntry<bool>("Soviet Crew (T-55A)", false);
            soviet_t55a.Comment = "Adds Russian voice acting";
            soviet_t55a.Description = " ";


            use_3bm25 = cfg.CreateEntry<bool>("Use 3BM25", true);
            use_3bm25.Comment = "Replaces 3BM20 (improved penetration)";

            use_3bk17m = cfg.CreateEntry<bool>("Use 3BK17M", true);
            use_3bk17m.Comment = "Replaces 3BK5M (improved ballistics, marginally better penetration)";

            use_9m117 = cfg.CreateEntry<bool>("Use 9M117 (T-55)", true);
            use_9m117.Comment = "GLATGM, has its own sight with fixed 8x magnification";

            use_br412d = cfg.CreateEntry<bool>("Use BR-412D (T-55)", true);
            use_br412d.Comment = "Replaces 3OF412 with BR-412D APHE-T";

            better_stab = cfg.CreateEntry<bool>("Better Stabilizer (T-55)", true);
            better_stab.Comment = "Less reticle blur, shake while on the move";

            has_lrf = cfg.CreateEntry<bool>("Laser Rangefinder (T-55)", true);
            has_lrf.Comment = "Only gives range: user will need to set range manually";

            tpn3 = cfg.CreateEntry<bool>("TPN-3 Night Sight (T-55)", true);
            tpn3.Comment = "Replaces the night sight with the one found on the T-80B/T-64B";

            applique = cfg.CreateEntry<bool>("BDD Applique (T-55)", true);
            applique.Comment = "Composite applique hull and turret cheek armour";

            engine_upr = cfg.CreateEntry<bool>("Engine Upgrade (T-55)", true);

            has_drozd = cfg.CreateEntry<bool>("Drozd APS (T-55)", false);
            has_drozd.Comment = "Intercepts incoming projectiles; covers the frontal arc of the tank relative to where the turret is facing";

            max_drozd = cfg.CreateEntry<int>("Max Drozd APS per platoon (T-55)", 2);
            max_drozd.Comment = "Limit how many T-55s in a platoon can have Drozd. Set to -1 to uncap";

            drozd_min_engage_caliber = cfg.CreateEntry<int>("Min Engagement Caliber (T-55/Drozd)", 70);
            drozd_min_engage_caliber.Comment = "Minimum caliber a projectile has to be for it to be detected by Drozd";

            //drozd_intercept_delay = cfg.CreateEntry<float>("Intercept Cooldown (T-55/Drozd)", 2f);
            //drozd_intercept_delay.Comment = "Cooldown in seconds after Drozd intercepts a projectile";

            drozd_min_engage_velocity = cfg.CreateEntry<float>("Min Engagement Velocity (T-55/Drozd)", 70f);
            drozd_min_engage_velocity.Comment = "Minimum velocity a projectile needs to be travelling at for it to be engaged by Drozd";

            drozd_max_engage_velocity = cfg.CreateEntry<float>("Max Engagement Velocity (T-55/Drozd)", 700f);
            drozd_max_engage_velocity.Comment = "Maximum velocity a projectile can travel at for it to be engaged by Drozd";


        }

        private static void HandleConversion(Vehicle vic)
        {
            GameObject vic_go = vic.gameObject;

            if (vic == null) return;
            if (vic.FriendlyName != "T-55A") return;

            bool can_have_drozd = true;

            if (vic.Platoon != null && max_drozd.Value > -1 && has_drozd.Value)
            {
                int platoon_id = vic.Platoon.GetInstanceID();

                if (!DrozdPlatoonTracker.ContainsKey(platoon_id))
                {
                    DrozdPlatoonTracker.Add(platoon_id, 0);
                }

                if (DrozdPlatoonTracker[platoon_id] < max_drozd.Value)
                {
                    DrozdPlatoonTracker[platoon_id]++;
                }
                else
                {
                    can_have_drozd = false;
                }
            }

            LoadoutManager loadout_manager = vic.GetComponent<LoadoutManager>();
            WeaponSystem weapon = vic.GetComponent<WeaponsManager>().Weapons[0].Weapon;
            FireControlSystem fcs = vic.GetComponentInChildren<FireControlSystem>();
            UsableOptic day_optic = Util.GetDayOptic(fcs);
            Transform lrf_canvas = null;

            Transform hull = vic.transform.Find("T55A_base (1)/hull");
            Transform turret = vic.transform.Find("T55A_skeleton/HULL/Turret");

            bool actually_has_drozd = has_drozd.Value && can_have_drozd;

            if (actually_has_drozd)
            {
                Transform turret_smr = vic.transform.Find("T55A_base (1)/LP_turret");
                turret_smr.GetComponent<SkinnedMeshRenderer>().sharedMesh = t55_drozd_turret;

                GameObject drozd = GameObject.Instantiate(t55_drozd, turret_smr);
                drozd.transform.SetParent(turret.GetComponent<LateFollowTarget>()._lateFollowers[0].transform);
                turret.Find("lp_canvas_a").gameObject.SetActive(false);
                turret.Find("T55A_markings/storage_number_0").gameObject.SetActive(false);

                Transform[] launchers = new Transform[]
                {
                    drozd.transform.Find("L1"),
                    drozd.transform.Find("L2"),
                    drozd.transform.Find("R1"),
                    drozd.transform.Find("R2"),
                };

                Transform colliders_holder = drozd.transform.Find("COLLIDERS");
                Transform[] colliders = colliders_holder.GetComponentsInChildren<Transform>().Where(t => t != colliders_holder).ToArray();
                int[][] assignments = new int[][]
                {
                    // centre
                    new int[] { 0, 3 },
                    // left 1
                    new int[] { 0 },
                    // left 2
                    new int[] { 1 },
                    // right 1
                    new int[] { 2 },
                    // right 2
                    new int[] { 3 },
                };

                APS.Add(launchers, colliders, assignments, drozd_schema);
                vic._friendlyName += "D";
            }

            if (has_lrf.Value)
            {
                GameObject lrf_holder = GameObject.Instantiate(t55am_lrf, vic.transform.Find("T55A_base (1)"));
                Transform lrf = lrf_holder.transform.Find("LRF");
                Transform gun = vic.transform.Find("T55A_skeleton/HULL/Turret/GUN");
                lrf_holder.transform.SetParent(gun.GetComponent<LateFollowTarget>()._lateFollowers[0].transform);

                Transform laser_armour = lrf.transform.Find("ARMOUR");
                GHPC.Equipment.DestructibleComponent laser_destr = laser_armour.gameObject.AddComponent<GHPC.Equipment.DestructibleComponent>();
                laser_destr._health = 5f;
                laser_destr._fullHealth = 5f;
                laser_destr._pressureTolerance = 1f;
                laser_destr._name = "laser rangefinder";

                fcs.LaserComponent = laser_destr;
                laser_destr.Destroyed += fcs.LaserDestroyed;

                weapon.FCS.gameObject.AddComponent<LimitedLRF>();
                fcs.MaxLaserRange = 4000f;

                GameObject t = GameObject.Instantiate(range_readout);
                lrf_canvas = t.transform;
                t.GetComponent<Reparent>().NewParent = Util.GetDayOptic(fcs).transform;
                t.transform.GetChild(0).transform.localPosition = new Vector3(-284.1897f, -5.5217f, 0.1f);
                t.SetActive(true);

                weapon.FCS.GetComponent<LimitedLRF>().canvas = t.transform;

                day_optic.reticleMesh.reticleSO = reticleSO;
                day_optic.reticleMesh.reticle = reticle_cached;
                day_optic.reticleMesh.SMR = null;
                day_optic.reticleMesh.Load();
            }

            if (better_stab.Value)
            {
                day_optic.slot.VibrationBlurScale = 0.1f;
                day_optic.slot.VibrationShakeMultiplier = 0.2f;
            }

            if (use_9m117.Value)
            {
                turret.Find("Night sight cover").localScale = Vector3.zero;

                GameObject guidance_computer_obj = new GameObject("guidance computer");
                guidance_computer_obj.transform.parent = vic.transform;
                guidance_computer_obj.AddComponent<MissileGuidanceUnit>();

                guidance_computer_obj.AddComponent<Reparent>();
                Reparent reparent = guidance_computer_obj.GetComponent<Reparent>();
                reparent.NewParent = turret.gameObject.transform;
                reparent.Awake();

                MissileGuidanceUnit computer = guidance_computer_obj.GetComponent<MissileGuidanceUnit>();
                computer.AimElement = weapon.FCS.AimTransform;
                weapon.GuidanceUnit = computer;

                weapon.Feed.ReloadDuringMissileTracking = false;
                weapon.Feed._missileGuidance = computer;

                BOM.Add(day_optic.transform, lrf_canvas);

                loadout_manager.LoadedAmmoList.AmmoClips = Util.AppendToArray(loadout_manager.LoadedAmmoList.AmmoClips, clip_codex_9m117);
                loadout_manager._totalAmmoTypes = 4;
                loadout_manager.TotalAmmoCounts = new int[] { 16, 18, 6, 3 };
            }

            if (use_3bm25.Value)
            {
                loadout_manager.LoadedAmmoList.AmmoClips[0] = clip_codex_3bm25;
            }

            if (use_br412d.Value)
            {
                loadout_manager.LoadedAmmoList.AmmoClips[2] = clip_codex_br412d;
            }

            if (use_3bk17m.Value)
            {
                loadout_manager.LoadedAmmoList.AmmoClips[1] = clip_codex_3bk17m;
            }

            for (int i = 0; i <= 4; i++)
            {
                GHPC.Weapons.AmmoRack rack = loadout_manager.RackLoadouts[i].Rack;

                if (use_9m117.Value && (i == 0 || i == 3))
                {
                    loadout_manager.RackLoadouts[i].FixedChoices = new LoadoutManager.RackLoadoutFixedChoice[] {
                        new LoadoutManager.RackLoadoutFixedChoice() {
                            AmmoClipIndex = 3,
                            RackSlotIndex = 0,
                        },
                        new LoadoutManager.RackLoadoutFixedChoice() {
                            AmmoClipIndex = 3,
                            RackSlotIndex = 1,
                        }
                    };
                }

                Util.EmptyRack(rack);
            }

            loadout_manager.SpawnCurrentLoadout();
            weapon.Feed.AmmoTypeInBreech = null;
            weapon.Feed.Start();
            loadout_manager.RegisterAllBallistics();

            if (tpn3.Value)
            {
                TPN3.Add(fcs, day_optic.slot.LinkedNightSight.PairedOptic, day_optic.slot.LinkedNightSight);
            }

            if (engine_upr.Value)
            {
                vic.transform.GetComponent<VehicleController>().engine.power += 100f;
                vic.transform.GetComponent<VehicleController>().engine.maxRPM += 150f;
            }

            if (applique.Value)
            {
                SkinnedMeshRenderer turret_skinned = vic.transform.Find("T55A_base (1)/LP_turret").GetComponent<SkinnedMeshRenderer>();
                Material[] new_materials = turret_skinned.materials;
                Material mat = new_materials[0];

                // https://github.com/Unity-Technologies/UnityCsReference/blob/1d7b2b49b93ea5773aa4e8dfa504e3c1533ce282/Editor/Mono/Inspector/StandardShaderGUI.cs#L369
                mat.SetTexture("_Albedo", cleaned_texture);
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetFloat("_ZWrite", 1.0f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                new_materials[1] = mat;
                turret_skinned.materials = new_materials;

                hull.GetComponent<MeshFilter>().sharedMesh = t55am_hull;

                turret.Find("Night sight cover").localScale = Vector3.zero;
                turret.Find("T55A_markings").gameObject.SetActive(false);
                turret.Find("cunt cover").gameObject.SetActive(true); // yes, this is what the glass protecting the gunner's sight is called 

                Transform fenders_parent = vic.transform.Find("T55A_variant");
                fenders_parent.Find("cut fender").gameObject.SetActive(false);
                fenders_parent.Find("rubber fender").gameObject.SetActive(false);
                fenders_parent.Find("steel fender").gameObject.SetActive(true);

                GameObject t55am1_kit = GameObject.Instantiate(t55am_kit, vic.transform.Find("T55A_base (1)"));

                MeshRenderer t55am1_skirts_rend = t55am1_kit.transform.Find("HULL/SKIRTS").GetComponent<MeshRenderer>();
                t55am1_skirts_rend.sharedMaterial = SharedAssets.t80b_mat;

                Transform hull_parts = t55am1_kit.transform.Find("HULL");
                hull_parts.SetParent(vic.GetComponent<LateFollowTarget>()._lateFollowers[0].transform);

                Transform turret_parts = t55am1_kit.transform.Find("TURRET");
                turret_parts.SetParent(turret.GetComponent<LateFollowTarget>()._lateFollowers[0].transform);

                Transform gdr_roundel = turret_parts.Find("CHEEKS/GDR ROUNDEL");
                gdr_roundel.gameObject.SetActive(!soviet_t55a.Value);

                if (actually_has_drozd)
                {
                    turret_parts.gameObject.SetActive(false);
                }

                Transform gun_parts = t55am1_kit.transform.Find("GUN");
                Transform gun = turret.Find("GUN");
                gun_parts.transform.Find("SLEEVE").SetParent(gun.Find("gun_recoil"));
                gun_parts.SetParent(gun.GetComponent<LateFollowTarget>()._lateFollowers[0].transform);

                vic._friendlyName = "T-55AM2";
                if (use_9m117.Value) vic._friendlyName += "B";
                if (actually_has_drozd)
                {
                    vic._friendlyName = "T-55AMD";

                    if (engine_upr.Value) vic._friendlyName += "-1";
                }
            }
            if (soviet_t55a.Value)
            {

                vic.transform.Find("DE Tank Voice").gameObject.SetActive(false);
                GameObject crew_voice = GameObject.Instantiate(soviet_crew_voice, vic.transform);
                crew_voice.transform.localPosition = new Vector3(0, 0, 0);
                crew_voice.transform.localEulerAngles = new Vector3(0, 0, 0);
                CrewVoiceHandler handler = crew_voice.GetComponent<CrewVoiceHandler>();
                handler._chassis = vic._chassis as NwhChassis;
                vic._crewVoiceHandler = handler;
                crew_voice.SetActive(true);

            }

        }

        public static IEnumerator Convert(GameState _)
        {
            foreach (Vehicle vic in Mod.vics)
            {
                HandleConversion(vic);
            }

            DrozdPlatoonTracker.Clear();

            yield break;
        }

        private static void LRFReticle()
        {
            reticleSO = ScriptableObject.Instantiate(ReticleMesh.cachedReticles["T55"].tree);
            reticleSO.name = "T55withdalaser";

            Util.ShallowCopy(reticle_cached, ReticleMesh.cachedReticles["T55"]);
            reticle_cached.tree = reticleSO;

            reticle_cached.tree.lights = new List<ReticleTree.Light>()
            {
                new ReticleTree.Light(),
            };

            reticle_cached.tree.lights[0] = ReticleMesh.cachedReticles["T55"].tree.lights[0];

            List<ReticleTree.TransformElement> ffp_elements = reticleSO.planes[0].elements;

            ReticleTree.Angular lase_point = new ReticleTree.Angular(new Vector2(0, 0), null, ReticleTree.GroupBase.Alignment.LasePoint);
            reticle_cached.mesh = null;

            lase_point.name = "LasePoint";
            lase_point.position = new ReticleTree.Position(0, 0, AngularLength.AngularUnit.MIL_USSR, LinearLength.LinearUnit.M);

            for (int i = 0; i <= 1; i++)
            {
                ReticleTree.Line line = new ReticleTree.Line
                (
                    position: new AngularVector2(new Vector2(0f, 0f), unit: AngularLength.AngularUnit.MIL_USSR),
                    degrees: 0f,
                    length: new AngularLength(2.5f, AngularLength.AngularUnit.MIL_USSR),
                    thickness: new AngularLength(0.15f, AngularLength.AngularUnit.MIL_USSR),
                    roundness: 1f
                );
                line.visualType = ReticleTree.VisualElement.Type.Painted;
                line.illumination = ReticleTree.Light.Type.NightIllumination;
                line.rotation = new AngularLength(90f * i, AngularLength.AngularUnit.DEG);

                lase_point.elements.Add(line);
            }

            ffp_elements.Add(lase_point);

            ReticleSO t72_so = ReticleMesh.cachedReticles["T72"].tree;
            ReticleTree.Angular t72_rangewheel = t72_so.planes[0].elements[0] as ReticleTree.Angular;
            reticleSO.planes[0].elements.Add(t72_rangewheel);

            // vertical range
            for (int i = 7; i >= 0; i--)
            {
                if (i >= 5) continue;
                (ffp_elements[1] as ReticleTree.Angular).elements.RemoveAt(i);
            }

            // boresight line
            ffp_elements.RemoveAt(0);
        }

        public override void UnloadDynamicAssets()
        {
            GameObject.DestroyImmediate(ammo_9m117_vis);
            GameObject.DestroyImmediate(ammo_3bm25_vis);
            GameObject.DestroyImmediate(ammo_3bk17m_vis);
            GameObject.DestroyImmediate(range_readout);
            ScriptableObject.DestroyImmediate(reticleSO);
        }

        public override void LoadDynamicAssets()
        {
            drozd_schema.min_engage_caliber = drozd_min_engage_caliber.Value;
            drozd_schema.min_engage_velocity = drozd_min_engage_velocity.Value;
            drozd_schema.max_engage_velocity = drozd_max_engage_velocity.Value;

            if (soviet_t55a.Value && AssetUtilApi.VehicleInMission("T55A"))
            {
                Vehicle t80b = AssetUtilApi.LoadVanillaVehicle("T80B", temp: true);
                soviet_crew_voice = t80b.GetComponentInChildren<CrewVoiceHandler>().gameObject;
            }

            AmmoClipCodexScriptable[] clip_codex_scriptables = Resources.FindObjectsOfTypeAll<AmmoClipCodexScriptable>();
            AmmoCodexScriptable[] codex_scriptables = Resources.FindObjectsOfTypeAll<AmmoCodexScriptable>();

            ammo_3bk5m = codex_scriptables.Where(o => o.name == "ammo_3BK5M").FirstOrDefault().AmmoType;
            ammo_3of412 = codex_scriptables.Where(o => o.name == "ammo_3OF412").FirstOrDefault().AmmoType;
            ammo_3bm20 = codex_scriptables.Where(o => o.name == "ammo_3BM20").FirstOrDefault().AmmoType;
            clip_codex_br412d = clip_codex_scriptables.Where(o => o.name == "clip_BR-412D").FirstOrDefault();

            ammo_3bm25 = new AmmoType();
            Util.ShallowCopy(ammo_3bm25, ammo_3bm20);
            ammo_3bm25.Name = "3BM25 APFSDS-T";
            ammo_3bm25.RhaPenetration = 380f;

            Util.Coalesce(ref ammo_codex_3bm25);
            ammo_codex_3bm25.AmmoType = ammo_3bm25;
            ammo_codex_3bm25.name = "ammo_3bm25";

            clip_3bm25 = new AmmoType.AmmoClip();
            clip_3bm25.Capacity = 1;
            clip_3bm25.Name = "3BM25 APFSDS-T";
            clip_3bm25.MinimalPattern = new AmmoCodexScriptable[1];
            clip_3bm25.MinimalPattern[0] = ammo_codex_3bm25;

            Util.Coalesce(ref clip_codex_3bm25);
            clip_codex_3bm25.name = "clip_3bm25";
            clip_codex_3bm25.ClipType = clip_3bm25;

            ammo_3bm25_vis = GameObject.Instantiate(ammo_3bm20.VisualModel);
            ammo_3bm25_vis.name = "3bm25 visual";
            ammo_3bm25.VisualModel = ammo_3bm25_vis;
            ammo_3bm25.VisualModel.GetComponent<AmmoStoredVisual>().AmmoType = ammo_3bm25;
            ammo_3bm25.VisualModel.GetComponent<AmmoStoredVisual>().AmmoScriptable = ammo_codex_3bm25;

            ammo_3bk17m = new AmmoType();
            Util.ShallowCopy(ammo_3bk17m, ammo_3bk5m);
            ammo_3bk17m.Name = "3BK17M HEAT-FS-T";
            ammo_3bk17m.Mass = 10.0f;
            ammo_3bk17m.Coeff = 0.25f;
            ammo_3bk17m.MuzzleVelocity = 1085f;
            ammo_3bk17m.RhaPenetration = 400f;
            ammo_3bk17m.TntEquivalentKg = 0.25f;

            Util.Coalesce(ref ammo_codex_3bk17m);
            ammo_codex_3bk17m.AmmoType = ammo_3bk17m;
            ammo_codex_3bk17m.name = "ammo_3bk17m";

            clip_3bk17m = new AmmoType.AmmoClip();
            clip_3bk17m.Capacity = 1;
            clip_3bk17m.Name = "3BK17M HEAT-FS-T";
            clip_3bk17m.MinimalPattern = new AmmoCodexScriptable[1];
            clip_3bk17m.MinimalPattern[0] = ammo_codex_3bk17m;

            Util.Coalesce(ref clip_codex_3bk17m);
            clip_codex_3bk17m.name = "clip_3bk17m";
            clip_codex_3bk17m.ClipType = clip_3bk17m;

            ammo_3bk17m_vis = GameObject.Instantiate(ammo_3bk5m.VisualModel);
            ammo_3bk17m_vis.name = "3bk17m visual";
            ammo_3bk17m.VisualModel = ammo_3bk17m_vis;
            ammo_3bk17m.VisualModel.GetComponent<AmmoStoredVisual>().AmmoType = ammo_3bk17m;
            ammo_3bk17m.VisualModel.GetComponent<AmmoStoredVisual>().AmmoScriptable = ammo_codex_3bk17m;

            if (true)
            {
                AssetUtilApi.LoadVanillaVehicle("STATIC_9K111", temp: true);

                codex_scriptables = Resources.FindObjectsOfTypeAll<AmmoCodexScriptable>();
                ammo_9m111 = codex_scriptables.Where(o => o.name == "ammo_9M111").FirstOrDefault().AmmoType;

                ammo_9m117 = new AmmoType();
                Util.ShallowCopy(ammo_9m117, ammo_9m111);
                ammo_9m117.Name = "9M117 Bastion";
                ammo_9m117.Mass = 18.8f;
                ammo_9m117.Coeff = 0.25f;
                ammo_9m117.Caliber = 100f;
                ammo_9m117.MuzzleVelocity = 350f;
                ammo_9m117.RhaPenetration = 550f;
                ammo_9m117.TntEquivalentKg = 4.77f;
                ammo_9m117.Guidance = AmmoType.GuidanceType.SACLOS;
                ammo_9m117.TurnSpeed = 0.25f;
                ammo_9m117.RangedFuseTime = 12.5f;
                ammo_9m117.SpiralPower = 25f;
                ammo_9m117.SpiralAngularRate = 1800f;
                ammo_9m117.ArmingDistance = 45f;
                ammo_9m117.ImpactAudio = GHPC.Audio.ImpactAudioType.Missile;
                ammo_9m117.ShortName = AmmoType.AmmoShortName.Missile;

                Util.Coalesce(ref ammo_codex_9m117);
                ammo_codex_9m117.AmmoType = ammo_9m117;
                ammo_codex_9m117.name = "ammo_9m117";

                clip_9m117 = new AmmoType.AmmoClip();
                clip_9m117.Capacity = 1;
                clip_9m117.Name = "9M117 Bastion";
                clip_9m117.MinimalPattern = new AmmoCodexScriptable[1];
                clip_9m117.MinimalPattern[0] = ammo_codex_9m117;

                Util.Coalesce(ref clip_codex_9m117);
                clip_codex_9m117.name = "clip_9m117";
                clip_codex_9m117.ClipType = clip_9m117;

                ammo_9m117_vis = GameObject.Instantiate(ammo_3of412.VisualModel);
                ammo_9m117_vis.name = "9M117 visual";
                ammo_9m117.VisualModel = ammo_9m117_vis;
                ammo_9m117.VisualModel.GetComponent<AmmoStoredVisual>().AmmoType = ammo_9m117;
                ammo_9m117.VisualModel.GetComponent<AmmoStoredVisual>().AmmoScriptable = ammo_codex_9m117;
            }

            if ((AssetUtilApi.VehicleInMission("T55A") && has_lrf.Value) || (AssetUtilApi.VehicleInMission("T62") && T62.has_lrf.Value))
            {
                Vehicle t72m1 = AssetUtilApi.LoadVanillaVehicle("T72M1", temp: true);
                t72m1.transform.Find("---MAIN GUN SCRIPTS---/2A46/TPD-K1 gunner's sight/GPS/Reticle Mesh").GetComponent<ReticleMesh>().Load();

                range_readout = GameObject.Instantiate(SharedAssets.m1ip_range_canvas);
                GameObject.DestroyImmediate(range_readout.transform.GetChild(2).gameObject);
                GameObject.DestroyImmediate(range_readout.transform.GetChild(0).gameObject);
                range_readout.AddComponent<Reparent>();
                range_readout.SetActive(false);
                range_readout.hideFlags = HideFlags.DontUnloadUnusedAsset;
                range_readout.name = "t55 range canvas";

                TextMeshProUGUI text = range_readout.GetComponentInChildren<TextMeshProUGUI>();
                text.font = SharedAssets.sov_7_segment_font;
                text.fontSize = 25f;
                text.fontSizeMax = 72f;
                text.fontSizeMin = 18f;
                text.color = new Color(255f, 255f, 255f);
                text.faceColor = new Color(255f, 11f, 14f);
                text.outlineColor = new Color(0f, 0f, 0f, 255f);
                text.SetText("0000");

                LRFReticle();
            }
        }

        public override void LoadStaticAssets() {
            if (!t55_patch.Value) return;

            var t55am_bundle = AssetBundle.LoadFromFile(Path.Combine(MelonEnvironment.ModsDirectory + "/PIL", "t55amv2"));
            var drozd_bundle = AssetBundle.LoadFromFile(Path.Combine(MelonEnvironment.ModsDirectory + "/PIL", "drozdv2"));

            t55am_kit = t55am_bundle.LoadAsset<GameObject>("t55am1_v2_fullkit.prefab");
            t55am_kit.hideFlags = HideFlags.DontUnloadUnusedAsset;

            t55am_lrf = t55am_bundle.LoadAsset<GameObject>("t55am1 LRF.prefab");
            t55am_lrf.hideFlags = HideFlags.DontUnloadUnusedAsset;

            cleaned_texture = t55am_bundle.LoadAsset<Texture2D>("CLEANED TEXTURE.png");
            cleaned_texture.hideFlags = HideFlags.DontUnloadUnusedAsset;

            t55am_hull = t55am_bundle.LoadAsset<Mesh>("t55am_hull.asset");
            t55am_hull.hideFlags = HideFlags.DontUnloadUnusedAsset;

            t55_drozd_turret = drozd_bundle.LoadAsset<Mesh>("t55_cleaned_drozd.asset");
            t55_drozd_turret.hideFlags = HideFlags.DontUnloadUnusedAsset;

            t55_drozd = drozd_bundle.LoadAsset<GameObject>("drozd_t55.prefab");
            t55_drozd.hideFlags = HideFlags.DontUnloadUnusedAsset;

            Util.SetupFLIRShaders(t55_drozd);

            Transform[] radar_colliders = t55_drozd.transform.Find("COLLIDERS")
                .GetComponentsInChildren<Transform>().Where(o => o.name != "COLLIDERS").ToArray();
            foreach (Transform collider in radar_colliders)
            {
                collider.gameObject.layer = 7;
                collider.tag = "Untagged";
            }

            Transform[] drozd_armour = t55_drozd.transform.Find("ARMOUR")
                .GetComponentsInChildren<Transform>().Where(o => o.name != "COLLIDERS").ToArray();
            foreach (Transform t in drozd_armour)
            {
                t.gameObject.tag = "Penetrable";
                t.gameObject.layer = 8;
                UniformArmor armour = t.gameObject.AddComponent<UniformArmor>();

                if (t.name != "radar")
                {
                    armour.SetName("APS launcher");
                    armour.PrimaryHeatRha = 15f;
                    armour.PrimarySabotRha = 15f;
                }
                else
                {
                    armour.SetName("APS radar");
                    armour.PrimaryHeatRha = 20f;
                    armour.PrimarySabotRha = 20f;
                }
            }

            Util.SetupFLIRShaders(t55am_lrf);
            Util.SetupFLIRShaders(t55am_kit);

            Transform hull_armour = t55am_kit.transform.Find("HULL/HULL PLATE/ARMOUR");
            

            
            Transform turret_armour = t55am_kit.transform.Find("TURRET/CHEEKS/ARMOUR");
            Transform lrf = t55am_lrf.transform.Find("LRF");
            Transform[] all_armour_transforms = new Transform[] { hull_armour, turret_armour };

            foreach (Transform t in all_armour_transforms)
            {
                foreach (Transform t_child in t.GetComponentsInChildren<Transform>())
                {
                    t_child.gameObject.tag = "Penetrable";
                    t_child.gameObject.layer = 8;
                }
            }

            lrf.Find("ARMOUR").gameObject.tag = "Penetrable";
            lrf.Find("ARMOUR").gameObject.layer = 8;
            UniformArmor armor_lrf = lrf.Find("ARMOUR").gameObject.AddComponent<UniformArmor>();
            armor_lrf.SetName("laser rangefinder box");
            armor_lrf.PrimaryHeatRha = 15f;
            armor_lrf.PrimarySabotRha = 15f;

            GameObject turret_mpoly = turret_armour.transform.Find("MPOLY").gameObject;
            VariableArmor armour_turret_mpoly = turret_mpoly.AddComponent<VariableArmor>();
            armour_turret_mpoly.SetName("metal-polymer block");
            armour_turret_mpoly._armorType = Armour.cheek_metal_polymer;
            armour_turret_mpoly._spallForwardRatio = 0.2f;
            armour_turret_mpoly._noImpactDecals = true;
            AarVisual aar_cheek = turret_mpoly.AddComponent<AarVisual>();
            aar_cheek.SwitchMaterials = false;
            aar_cheek.HideUntilAar = true;

            GameObject turret_casing = turret_armour.transform.Find("CHEEKS").gameObject;
            UniformArmor armour_turret_casing = turret_casing.AddComponent<UniformArmor>();
            armour_turret_casing.SetName("applique cheek armor");
            armour_turret_casing._armorType = Armour.ru_cast_armor;
            armour_turret_casing.PrimaryHeatRha = 20f;
            armour_turret_casing.PrimarySabotRha = 20f;
            armour_turret_casing._normalizesHits = true;

            GameObject hull_mpoly_block = hull_armour.transform.Find("MPOLY BLOCK").gameObject;
            VariableArmor armor_mpoly_block = hull_mpoly_block.AddComponent<VariableArmor>();
            armor_mpoly_block.SetName("metal-polymer block");
            armor_mpoly_block._armorType = Armour.hull_metal_polymer;
            armor_mpoly_block._spallForwardRatio = 0.01f;
            AarVisual aar_mpoly_block = hull_mpoly_block.AddComponent<AarVisual>();
            aar_mpoly_block.SwitchMaterials = false;
            aar_mpoly_block.HideUntilAar = true;

            GameObject hull_casing = hull_armour.transform.Find("OUTER CASING ").gameObject;
            VariableArmor armor_casing = hull_casing.AddComponent<VariableArmor>();
            armor_casing.SetName("upper glacis applique armor");
            armor_casing._armorType = Armour.ru_welded_armor;
            armor_casing._spallForwardRatio = 0.01f;
            armor_casing._normalizesHits = true;
        }

        public static void Init()
        {
            if (!t55_patch.Value) return;

            StateController.RunOrDefer(GameState.PlayerReady, new GameStateEventHandler(Convert), GameStatePriority.Medium);
        }
    }
}
