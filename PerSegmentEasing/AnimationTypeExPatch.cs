using HarmonyLib;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace PerSegmentEasing;

/// <summary>
/// AnimationTypeEx のパッチ群。
/// マーカーID に対して中間点サポート・ベジエ判定などを正しく返す。
/// </summary>
internal static class AnimationTypeExPatch
{
    /// <summary>
    /// IsKeyFrameSupported: 中間点個別イージングモードでは中間点をサポートする。
    /// </summary>
    [HarmonyPatch(typeof(AnimationTypeEx), nameof(AnimationTypeEx.IsKeyFrameSupported))]
    internal class IsKeyFrameSupportedPatch
    {
        private static bool Prefix(AnimationType animationType, ref bool __result)
        {
            if (PerSegmentEasingConsts.IsPerSegmentEasing((int)animationType))
            {
                __result = true; // 中間点をサポート
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// IsBeizer: マーカーID はベジエではない。
    /// </summary>
    [HarmonyPatch(typeof(AnimationTypeEx), nameof(AnimationTypeEx.IsBeizer))]
    internal class IsBeizerPatch
    {
        private static bool Prefix(AnimationType animationType, ref bool __result)
        {
            if (PerSegmentEasingConsts.IsPerSegmentEasing((int)animationType))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// IsInterpolationEasing: マーカーID は補間イージングではない。
    /// （補間イージングだと GetValue で異なるパスに入ってしまうため）
    /// </summary>
    [HarmonyPatch(typeof(AnimationTypeEx), nameof(AnimationTypeEx.IsInterpolationEasing))]
    internal class IsInterpolationEasingPatch
    {
        private static bool Prefix(AnimationType animationType, ref bool __result)
        {
            if (PerSegmentEasingConsts.IsPerSegmentEasing((int)animationType))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }
}
