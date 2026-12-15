using GHPC.Camera;
using GHPC.Mission;
using HarmonyLib;

namespace PactIncreasedLethality
{
    // Vanilla picks the binocular model by referencing default FriendlyNames, this adds specific check for these units; 
    [HarmonyPatch(typeof(FirstPersonBinocularsAnimator), "CameraSlotChanged")]
    public static class BinocularsCameraSlotChanged
    {
        private static void Postfix(FirstPersonBinocularsAnimator __instance, CameraSlot cameraSlot)
        {
            if (cameraSlot == null || !cameraSlot.AllowFreeLook || !cameraSlot.AllowFreeZoom) return;
            if (__instance._unit == null) return;

            string unitFriendlyName = __instance._unit.FriendlyName;
            if (!unitFriendlyName.StartsWith("T-") && !unitFriendlyName.StartsWith("BMP") && !unitFriendlyName.StartsWith("BTR")) return;

            __instance._army = UnitSpawner.Instance.PrefabLookup.GetUnitDataByKey("T55A")?.Army;
            __instance.ShowModel(showModel: true, showReticle: false);
        }
    }
}
