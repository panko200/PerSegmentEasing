using HarmonyLib;
using System;
using System.Reflection;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace PerSegmentEasing;

/// <summary>
/// Animation.GetEasingRate をパッチして、
/// マーカーID (3000000) が来ても NotImplementedException を投げないようにする。
///
/// GetValue の Prefix で処理できなかった場合（例: WeakTable にデータがない場合）の
/// セーフティネットとして機能する。
/// </summary>
[HarmonyPatch]
internal class AnimationGetEasingRatePatch
{
    private static MethodBase? TargetMethod()
        => typeof(Animation).GetMethod(
               "GetEasingRate",
               BindingFlags.Instance | BindingFlags.NonPublic);

    private static bool Prefix(Animation __instance, double rate, ref double __result)
    {
        try
        {
            if (!PerSegmentEasingConsts.IsPerSegmentEasing(__instance.AnimationType))
                return true;

            // マーカーID の場合、区間データを参照してイージングを決定
            var storeData = PerSegmentEasingStore.GetData(__instance);
            if (storeData == null || storeData.SegmentEasings.Count == 0)
            {
                // データがない場合は直線移動として処理（セーフティネット）
                __result = rate;
                return false;
            }

            // GetEasingRate は区間情報なしで呼ばれるため、
            // ここでは直線移動としてフォールバックする。
            // 実際の区間ごとのイージングは AnimationGetValuePatch で処理される。
            __result = rate;
            return false;
        }
        catch
        {
            // エラー時も直線移動として処理（NotImplementedException を防ぐ）
            __result = rate;
            return false;
        }
    }
}
