using HarmonyLib;
using UnityEngine;

namespace ActiveProtectionSystem
{
    [HarmonyPatch(typeof(GHPC.Weapons.LiveRound), "penCheck")]
    public class InterceptionHandler
    {
        private static bool Prefix(GHPC.Weapons.LiveRound __instance, object[] __args)
        {
            if (__instance.IsSpall) return true;

            Collider collider = (Collider)__args[0];
            Vector3 surface_normal = (Vector3)__args[1];
            Vector3 round_path = (Vector3)__args[2];
            Vector3 impact_point = (Vector3)__args[3];
            APSCollider aps = collider.GetComponent<APSCollider>();

            if (aps == null) return true;
            if (__instance.ShotInfo.TypeInfo.Caliber < aps.schema.min_engage_caliber && __instance.ShotInfo.TypeInfo.Caliber != 0f) return true;
            if (__instance.CurrentSpeed < aps.schema.min_engage_velocity || __instance.CurrentSpeed > aps.schema.max_engage_velocity) return true;

            __instance.AddEvent("Detected by APS radar");

            if (!aps.TryFireProjectile(__instance._lastFramePosition))
            {
                __instance.AddEvent("APS launcher expended");
                return true;
            }

            __instance.AddEvent("Intercepted by APS");

            var frame_data = __instance._frameData = new GHPC.Weapons.ShotInfo.ShotFrameData(
                vehicleStruck: aps.parent_unit, null, null, null, null,
                false, false, hitSomething: true, false, false, isExplosive: true
            );

            __instance._frameData = frame_data;
            __instance.ShotInfo.AddShotFrame(
                impact_point,
                round_path,
                frame_data,
                __instance.transform.localPosition,
                __instance.transform.parent
            );

            __instance.ShotInfo.Distance = Vector3.Distance(impact_point, __instance.Shooter.transform.position);
            __instance._parentUnit = aps.parent_unit;
            __instance._impactObject = collider.gameObject;
            __instance._framePos = impact_point;
            __instance._frameDir = round_path;
            __instance._impactNormal = surface_normal;
            __instance.createExplosion(false, 0f, Vector3.zero, 0.03f, 55);
            __instance.Detonate();

            return false;
        }
    }
}
