using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Infusion.Comps;
using RimWorld;
using Verse;

namespace Infusion.Harmonize;

public static class VerbPatches
{
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "burstShotsLeft")]
    private static extern int GetBurstShotsLeft(Verb obj);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "currentTarget")]
    private static extern LocalTargetInfo GetCurrentTarget(Verb obj);

    [HarmonyPatch(typeof(Verb), "TryCastNextBurstShot")]
    public static class TryCastNextBurstShot
    {
        public static void Postfix(Verb __instance)
        {
            if (GetBurstShotsLeft(__instance) != 0)
            {
                return;
            }

            ClearUnstableBurstProjectileCache(__instance);

            LocalTargetInfo localTargetInfo = GetCurrentTarget(__instance);
            CompEquippable equipmentCompSource = __instance.EquipmentCompSource;
            if (equipmentCompSource?.parent == null)
            {
                return;
            }
            (List<OnHitWorker>, CompInfusion)? tuple = CompInfusionExtensions.ForOnHitWorkers(
                equipmentCompSource.parent
            );
            if (!tuple.HasValue)
            {
                return;
            }
            var (list, compInfusion) = tuple.Value;
            foreach (OnHitWorker item in list)
            {
                bool flag = __instance.GetType().IsSubclassOf(typeof(Verb_MeleeAttack));
                VerbRecordData data = new VerbRecordData(
                    0f,
                    compInfusion.parent,
                    localTargetInfo.Thing,
                    __instance
                );
                VerbCastedRecord verbCastedRecord = null;
                verbCastedRecord = (
                    (!flag)
                        ? ((VerbCastedRecord)new VerbCastedRecordRanged(data))
                        : ((VerbCastedRecord)new VerbCastedRecordMelee(data))
                );
                item.AfterAttack(verbCastedRecord);
            }
        }

        private static void ClearUnstableBurstProjectileCache(Verb verb)
        {
            if (verb is not Verb_LaunchProjectile)
            {
                return;
            }

            var equipmentSource = verb.EquipmentSource;

            if (equipmentSource == null)
            {
                return;
            }

            Current
                .Game.GetComponent<GameComponent_Infusion>()
                .ClearUnstableBurstProjectile(equipmentSource);
        }
    }

    [HarmonyPatch(typeof(Verb), "BurstShotCount", MethodType.Getter)]
    public static class BurstShotCount
    {
        public static void Postfix(Verb __instance, ref int __result)
        {
            if (__instance.EquipmentSource == null)
            {
                return;
            }

            CompInfusion comp = __instance.EquipmentSource.TryGetComp<CompInfusion>();

            if (comp == null)
            {
                return;
            }

            InfusionDef barrageInfusion = comp.TryGetInfusionDefWithTag(InfusionTags.BARRAGE);
            if (barrageInfusion == null)
            {
                return;
            }
            __result = (int)(
                __result
                * barrageInfusion.keyedFloats[
                    KeyedDataHelper.ConvertToString(KeyedData.BARRAGE_BURSTCOUNT_MULTIPLIER)
                ]
            );
        }
    }
}
