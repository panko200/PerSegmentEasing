using HarmonyLib;
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace PerSegmentEasing;

/// <summary>
/// Animation.GetValue をパッチして、
/// 中間点個別イージングモードの場合に区間ごとのイージングで補間する。
///
/// YMM4 の GetValue は IsKeyFrameSupported() が true の場合、
/// GetKeyFrame で区間を特定し、GetEasingRate で rate を変換している。
/// 我々はこの流れを乗っ取り、区間ごとに異なるイージングを適用する。
/// </summary>
[HarmonyPatch]
internal class AnimationGetValuePatch
{
    private static readonly FieldInfo? _animationTypeField =
        typeof(Animation).GetField("animationType", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo? _valuesField =
        typeof(Animation).GetField("values", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo? _lengthField =
        typeof(Animation).GetField("length", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo? _videoFpsField =
        typeof(Animation).GetField("videoFPS", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly MethodInfo? _getKeyFrameMethod =
        typeof(Animation).GetMethod("GetKeyFrame",
            BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly MethodInfo? _getKeyFrameValueMethod =
        typeof(Animation).GetMethod("GetKeyFrameValue",
            BindingFlags.Instance | BindingFlags.NonPublic);

    private static MethodBase? TargetMethod()
        => typeof(Animation).GetMethod(
               "GetValue",
               BindingFlags.Instance | BindingFlags.Public,
               null,
               new Type[] { typeof(long), typeof(long), typeof(int) },
               null);

    private static bool Prefix(
        Animation __instance,
        long frame, long totalFrame, int fps,
        ref double __result)
    {
        try
        {
            if (!PerSegmentEasingConsts.IsPerSegmentEasing(__instance.AnimationType))
                return true;

            // まずデータを取得。なければ遅延読込を試みる
            var storeData = PerSegmentEasingStore.GetData(__instance);
            if (storeData == null || storeData.SegmentEasings.Count == 0)
            {
                // 遅延読み込みを試行
                PerSegmentEasingStore.TryLazyLoad(__instance);
                storeData = PerSegmentEasingStore.GetData(__instance);
            }
            // ※ storeData が null でも元のメソッドに戻さない！
            //    元の GetEasingRate はマーカーID を知らず NotImplementedException を投げるため。
            //    データなしの場合は直線移動（rate そのまま）で安全に処理する。

            // ── 区間を特定 ──
            var keyFrames = __instance.KeyFrames;
            int keyFrameCount = keyFrames?.Count ?? 0;
            int segmentCount = keyFrameCount + 1;

            // GetKeyFrame で現在の区間インデックスと区間内レートを取得
            if (_getKeyFrameMethod == null || _getKeyFrameValueMethod == null)
                return true;

            var result = _getKeyFrameMethod.Invoke(__instance, new object[] { frame, totalFrame, fps });
            if (result == null) return true;

            // ValueTuple<int, double> をアンパック
            var tuple = ((int index, double rate))result;
            int segmentIndex = tuple.index;
            double segmentRate = tuple.rate;

            // 区間のイージング種別を取得
            int easingTypeId = PerSegmentEasingStore.GetSegmentEasing(__instance, segmentIndex);

            // イージングレートを計算
            double easedRate = CalculateEasingRate((AnimationType)easingTypeId, segmentRate, __instance);

            // 区間の開始値と終了値を取得
            double startValue = (double)_getKeyFrameValueMethod.Invoke(__instance, new object[] { segmentIndex })!;
            double endValue = (double)_getKeyFrameValueMethod.Invoke(__instance, new object[] { segmentIndex + 1 })!;

            // 補間
            __result = startValue + (endValue - startValue) * easedRate;

            // MinValue / MaxValue のクランプ
            if (__result < __instance.MinValue)
                __result = __instance.MinValue;
            else if (__instance.MaxValue < __result)
                __result = __instance.MaxValue;

            // Loop 処理
            if (__instance.Loop != 0.0)
                __result %= __instance.Loop;

            return false; // 元のメソッドをスキップ
        }
        catch
        {
            return true; // エラー時は元のメソッドにフォールバック
        }
    }

    /// <summary>
    /// AnimationType に応じたイージングレートを計算する。
    /// Animation.GetEasingRate の処理を再実装。
    /// </summary>
    private static double CalculateEasingRate(AnimationType type, double rate, Animation animation)
    {
        switch (type)
        {
            case AnimationType.直線移動:
                return rate;
            case AnimationType.瞬間移動:
                return 0.0;
            case AnimationType.加減速移動:
                return (Math.Cos(rate * Math.PI + Math.PI) + 1.0) / 2.0;
            case AnimationType.Quad_In:
            case AnimationType.Quad_In_Int:
                return Easing.Quad.In(rate);
            case AnimationType.Quad_Out:
            case AnimationType.Quad_Out_Int:
                return Easing.Quad.Out(rate);
            case AnimationType.Quad_InOut:
            case AnimationType.Quad_InOut_Int:
                return Easing.Quad.InOut(rate);
            case AnimationType.Quad_OutIn:
            case AnimationType.Quad_OutIn_Int:
                return Easing.Quad.OutIn(rate);
            case AnimationType.Cubic_In:
            case AnimationType.Cubic_In_Int:
                return Easing.Cubic.In(rate);
            case AnimationType.Cubic_Out:
            case AnimationType.Cubic_Out_Int:
                return Easing.Cubic.Out(rate);
            case AnimationType.Cubic_InOut:
            case AnimationType.Cubic_InOut_Int:
                return Easing.Cubic.InOut(rate);
            case AnimationType.Cubic_OutIn:
            case AnimationType.Cubic_OutIn_Int:
                return Easing.Cubic.OutIn(rate);
            case AnimationType.Quart_In:
            case AnimationType.Quart_In_Int:
                return Easing.Quart.In(rate);
            case AnimationType.Quart_Out:
            case AnimationType.Quart_Out_Int:
                return Easing.Quart.Out(rate);
            case AnimationType.Quart_InOut:
            case AnimationType.Quart_InOut_Int:
                return Easing.Quart.InOut(rate);
            case AnimationType.Quart_OutIn:
            case AnimationType.Quart_OutIn_Int:
                return Easing.Quart.OutIn(rate);
            case AnimationType.Quint_In:
            case AnimationType.Quint_In_Int:
                return Easing.Quint.In(rate);
            case AnimationType.Quint_Out:
            case AnimationType.Quint_Out_Int:
                return Easing.Quint.Out(rate);
            case AnimationType.Quint_InOut:
            case AnimationType.Quint_InOut_Int:
                return Easing.Quint.InOut(rate);
            case AnimationType.Quint_OutIn:
            case AnimationType.Quint_OutIn_Int:
                return Easing.Quint.OutIn(rate);
            case AnimationType.Sine_In:
            case AnimationType.Sine_In_Int:
                return Easing.Sine.In(rate);
            case AnimationType.Sine_Out:
            case AnimationType.Sine_Out_Int:
                return Easing.Sine.Out(rate);
            case AnimationType.Sine_InOut:
            case AnimationType.Sine_InOut_Int:
                return Easing.Sine.InOut(rate);
            case AnimationType.Sine_OutIn:
            case AnimationType.Sine_OutIn_Int:
                return Easing.Sine.OutIn(rate);
            case AnimationType.Circ_In:
            case AnimationType.Circ_In_Int:
                return Easing.Circ.In(rate);
            case AnimationType.Circ_Out:
            case AnimationType.Circ_Out_Int:
                return Easing.Circ.Out(rate);
            case AnimationType.Circ_InOut:
            case AnimationType.Circ_InOut_Int:
                return Easing.Circ.InOut(rate);
            case AnimationType.Circ_OutIn:
            case AnimationType.Circ_OutIn_Int:
                return Easing.Circ.OutIn(rate);
            case AnimationType.Expo_In:
            case AnimationType.Expo_In_Int:
                return Easing.Expo.In(rate);
            case AnimationType.Expo_Out:
            case AnimationType.Expo_Out_Int:
                return Easing.Expo.Out(rate);
            case AnimationType.Expo_InOut:
            case AnimationType.Expo_InOut_Int:
                return Easing.Expo.InOut(rate);
            case AnimationType.Expo_OutIn:
            case AnimationType.Expo_OutIn_Int:
                return Easing.Expo.OutIn(rate);
            case AnimationType.Back_In:
            case AnimationType.Back_In_Int:
                return Easing.Back.In(rate);
            case AnimationType.Back_Out:
            case AnimationType.Back_Out_Int:
                return Easing.Back.Out(rate);
            case AnimationType.Back_InOut:
            case AnimationType.Back_InOut_Int:
                return Easing.Back.InOut(rate);
            case AnimationType.Back_OutIn:
            case AnimationType.Back_OutIn_Int:
                return Easing.Back.OutIn(rate);
            case AnimationType.Elastic_In:
            case AnimationType.Elastic_In_Int:
                return Easing.Elastic.In(rate);
            case AnimationType.Elastic_Out:
            case AnimationType.Elastic_Out_Int:
                return Easing.Elastic.Out(rate);
            case AnimationType.Elastic_InOut:
            case AnimationType.Elastic_InOut_Int:
                return Easing.Elastic.InOut(rate);
            case AnimationType.Elastic_OutIn:
            case AnimationType.Elastic_OutIn_Int:
                return Easing.Elastic.OutIn(rate);
            case AnimationType.Bounce_In:
            case AnimationType.Bounce_In_Int:
                return Easing.Bounce.In(rate);
            case AnimationType.Bounce_Out:
            case AnimationType.Bounce_Out_Int:
                return Easing.Bounce.Out(rate);
            case AnimationType.Bounce_InOut:
            case AnimationType.Bounce_InOut_Int:
                return Easing.Bounce.InOut(rate);
            case AnimationType.Bounce_OutIn:
            case AnimationType.Bounce_OutIn_Int:
                return Easing.Bounce.OutIn(rate);
            case AnimationType.Linear_Bezier:
            case AnimationType.Interpolation_Bezier:
                return animation.Bezier.GetAnimation(rate);
            default:
                return rate;
        }
    }
}
