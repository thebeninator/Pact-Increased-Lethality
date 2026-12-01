using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GHPC;
using GHPC.Effects;
using GHPC.Equipment.Optics;
using GHPC.Thermals;
using GHPC.Weaponry;
using GHPC.Weapons;
using UnityEngine;

namespace ModUtil
{
    public sealed class AlreadyConverted : MonoBehaviour
    {
        void Awake() 
        {
            enabled = false;
        }
    }

    public sealed class Util
    {
        private static Texture scorch_co;
        private static Texture scorch_nm;

        public static ImpactEffectsDatabaseScriptable impact_fx_db;

        public static string[] MenuScreensWithLoader = new string[] {
            "MainMenu2_Scene",
            "MainMenu2-1_Scene",
            "LOADER_MENU",
            "LOADER_INITIAL",
            "t64_menu",
            "leo2_menu"
        };

        public static string[] MenuScreens = new string[] {
            "MainMenu2_Scene",
            "MainMenu2-1_Scene",
            "t64_menu",
            "leo2_menu"
        };

        public static void MakeGhpcMat(
            ref Material mat, Texture albedo, Texture occlusion, Texture normal, Texture smoothness, bool tracks = false)
        {
            if (scorch_co == null)
            {
                scorch_co = Resources.FindObjectsOfTypeAll<Texture>().Where(o => o.name == "scorch_co").First();
                scorch_nm = Resources.FindObjectsOfTypeAll<Texture>().Where(o => o.name == "scorch_nm").First();
            }

            mat.shader = tracks ? Shader.Find("TrackShader") : Shader.Find("GHPC/VehicleShader");
            mat.EnableKeyword("_METALLICGLOSSMAP");
            mat.EnableKeyword("_NORMALMAP");
            mat.EnableKeyword("_ALPHATEST_ON");

            if (tracks)
            {
                mat.SetTexture("_Colour", albedo);
                mat.SetTexture("_MainTex", albedo);
                mat.SetTexture("_Occlusion", occlusion);
                mat.SetTexture("_Normal", normal);
                mat.SetTexture("_Smoothness", smoothness);

                return;
            }

            mat.SetTexture("_Albedo", albedo);
            mat.SetTexture("_Occlusion", occlusion);
            mat.SetTexture("_Normal", normal);
            mat.SetTexture("_Smoothness", smoothness);
            mat.SetTexture("_ScorchAlbedo", scorch_co);
            mat.SetTexture("_scorchnormal", scorch_nm);
        }

        public static void Reposition(Transform target, Transform to, bool delete_to = false, bool sendback = false)
        {
            Transform original_parent_transform = target.parent;
            target.SetParent(to);
            target.localPosition = Vector3.zero;
            target.SetParent(sendback ? original_parent_transform : to.parent);

            if (delete_to)
            {
                GameObject.Destroy(to.gameObject);
            }
        }

        public static void Reposition(Transform[] targets, Transform to, bool delete_to = false, bool sendback = false)
        {
            foreach (Transform target in targets)
            {
                Reposition(target, to);
            }

            if (delete_to)
            {
                GameObject.Destroy(to.gameObject);
            }
        }

        public static void CacheAmmo(AmmoType ammo)
        {
            if (impact_fx_db == null)
            {
                impact_fx_db = Resources.FindObjectsOfTypeAll<ImpactEffectsDatabaseScriptable>()[0];
            }

            int id;
            ImpactDecalsManager.Instance._ImpactDecalsScriptable.CacheNewData(ammo, out id);
            impact_fx_db.CacheNewData(ammo, out id);
            ammo.CachedIndex = id;
        }

        public static void CreateUniformArmour(GameObject go, string name, float rha_sabot, float rha_heat, ArmorCodexScriptable codex = null) {
            UniformArmor component = go.AddComponent<UniformArmor>();
            go.tag = "Penetrable";
            go.layer = 8;
            component.SetName(name);
            component.PrimaryHeatRha = rha_heat;
            component.PrimarySabotRha = rha_sabot;

            if (codex != null) {
                component._armorType = codex;
            }
        }

        public static T[] AppendToArray<T>(T[] array, T new_item)
        {
            List<T> values = new List<T>();
            foreach (T old_item in array)
            {
                values.Add(old_item);
            }

            values.Add(new_item);

            return values.ToArray();
        }

        public static void Coalesce<T>(ref T obj) where T : new()
        {
            if (obj != null) return;
            obj = new T();
        }

        public static void SetupFLIRShaders(GameObject parent)
        {
            foreach (MeshRenderer mrend in parent.GetComponentsInChildren<MeshRenderer>())
            {
                foreach (Material mat in mrend.sharedMaterials)
                {
                    if (mat == null) continue;
                    
                    mat.shader = Shader.Find("Standard (FLIR)");
                }
            }

            HeatSource src = parent.AddComponent<HeatSource>();
            src.heat = 0.4f;
        }

        public static void ShallowCopy(System.Object dest, System.Object src)
        {
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo[] destFields = dest.GetType().GetFields(flags);
            FieldInfo[] srcFields = src.GetType().GetFields(flags);

            foreach (FieldInfo srcField in srcFields)
            {
                FieldInfo destField = destFields.FirstOrDefault(field => field.Name == srcField.Name);

                if (destField != null && !destField.IsLiteral)
                {
                    if (srcField.FieldType == destField.FieldType)
                        destField.SetValue(dest, srcField.GetValue(src));
                }
            }
        }

        public static UsableOptic GetDayOptic(FireControlSystem fcs)
        {
            if (fcs.MainOptic.slot.IsLinkedNightSight)
            {
                return fcs.MainOptic.slot.LinkedDaySight.PairedOptic;
            }
            else
            {
                return fcs.MainOptic;
            }
        }

        public static void EmptyRack(GHPC.Weapons.AmmoRack rack)
        {
            MethodInfo removeVis = typeof(GHPC.Weapons.AmmoRack).GetMethod("RemoveAmmoVisualFromSlot", BindingFlags.Instance | BindingFlags.NonPublic);

            PropertyInfo stored_clips = typeof(GHPC.Weapons.AmmoRack).GetProperty("StoredClips");
            stored_clips.SetValue(rack, new List<AmmoType.AmmoClip>());

            rack.SlotIndicesByAmmoType = new Dictionary<AmmoType, List<byte>>();

            foreach (Transform transform in rack.VisualSlots)
            {
                AmmoStoredVisual vis = transform.GetComponentInChildren<AmmoStoredVisual>();

                if (vis != null && vis.AmmoType != null)
                {
                    removeVis.Invoke(rack, new object[] { transform });
                }
            }
        }
    }
}