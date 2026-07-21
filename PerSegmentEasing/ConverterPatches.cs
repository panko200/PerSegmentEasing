using HarmonyLib;
using System;
using System.Globalization;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;

#nullable enable
namespace PerSegmentEasing;

/// <summary>
/// AnimationTypeToCharConverter / AnimationTypeToToolTipConverter のパッチ。
/// マーカーID に対して適切な表示文字・ツールチップを返す。
/// </summary>

[HarmonyPatch(typeof(AnimationTypeToCharConverter), "Convert",
    new Type[] { typeof(object), typeof(Type), typeof(object), typeof(CultureInfo) })]
internal class AnimationTypeToCharConverterPatch
{
    private static bool Prefix(object value, ref object __result)
    {
        try
        {
            if (value is AnimationType typeId &&
                PerSegmentEasingConsts.IsPerSegmentEasing((int)typeId))
            {
                __result = PerSegmentEasingConsts.GetShortLabel();
                return false;
            }
        }
        catch { }
        return true;
    }
}

[HarmonyPatch(typeof(AnimationTypeToToolTipConverter), "ConvertText",
    new Type[] { typeof(AnimationType), typeof(bool) })]
internal class ConvertTextPatch
{
    private static bool Prefix(AnimationType type, bool ignoreModes, ref string __result)
    {
        try
        {
            if (PerSegmentEasingConsts.IsPerSegmentEasing((int)type))
            {
                __result = PerSegmentEasingConsts.GetTooltip();
                return false;
            }
        }
        catch { }
        return true;
    }
}
