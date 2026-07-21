using System;
using System.Collections.Generic;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace PerSegmentEasing;

/// <summary>
/// 中間点個別イージングプラグインの定数・ユーティリティ。
///
/// AnimationType に 1つだけマーカーID (BaseId) を使う。
/// このIDが設定されている Animation は「中間点個別イージング」モードであることを示す。
/// 実際の区間ごとのイージング情報は PerSegmentEasingStore で管理する。
/// </summary>
internal static class PerSegmentEasingConsts
{
    public static int BaseId => PerSegmentEasingConfig.BaseId;

    /// <summary>マーカーIDかどうか判定する。</summary>
    public static bool IsPerSegmentEasing(int typeId)
        => typeId == BaseId;

    /// <summary>マーカーIDかどうか判定する (AnimationType版)。</summary>
    public static bool IsPerSegmentEasing(AnimationType type)
        => (int)type == BaseId;

    // ─── UI 表示 ──────────────────────────────────────────
    public static string GetShortLabel() => "個";

    public static string GetTooltip()
        => $"中間点個別イージング\nBaseId: {BaseId}";

    // ─── 利用可能なイージングのテーブル ──────────────────────

    /// <summary>
    /// 区間ごとに設定可能なイージングの一覧。
    /// (表示名, AnimationType値) のペア。
    /// </summary>
    public static readonly (string Name, int TypeId)[] AvailableEasings = BuildEasingTable();

    /// <summary>
    /// イージングIDから表示名を取得する。
    /// </summary>
    public static string GetEasingName(int easingTypeId)
    {
        foreach (var (name, id) in AvailableEasings)
        {
            if (id == easingTypeId) return name;
        }
        return "直線移動";
    }

    /// <summary>
    /// イージングIDのインデックスを取得する。
    /// </summary>
    public static int GetEasingIndex(int easingTypeId)
    {
        for (int i = 0; i < AvailableEasings.Length; i++)
        {
            if (AvailableEasings[i].TypeId == easingTypeId) return i;
        }
        return 0; // 見つからなければ直線移動
    }

    private static (string Name, int TypeId)[] BuildEasingTable()
    {
        var list = new List<(string, int)>
        {
            ("直線移動",           (int)AnimationType.直線移動),
            ("瞬間移動",           (int)AnimationType.瞬間移動),
            ("加減速移動",         (int)AnimationType.加減速移動),
            // Quad
            ("Quad In",           (int)AnimationType.Quad_In),
            ("Quad Out",          (int)AnimationType.Quad_Out),
            ("Quad InOut",        (int)AnimationType.Quad_InOut),
            ("Quad OutIn",        (int)AnimationType.Quad_OutIn),
            // Cubic
            ("Cubic In",          (int)AnimationType.Cubic_In),
            ("Cubic Out",         (int)AnimationType.Cubic_Out),
            ("Cubic InOut",       (int)AnimationType.Cubic_InOut),
            ("Cubic OutIn",       (int)AnimationType.Cubic_OutIn),
            // Quart
            ("Quart In",          (int)AnimationType.Quart_In),
            ("Quart Out",         (int)AnimationType.Quart_Out),
            ("Quart InOut",       (int)AnimationType.Quart_InOut),
            ("Quart OutIn",       (int)AnimationType.Quart_OutIn),
            // Quint
            ("Quint In",          (int)AnimationType.Quint_In),
            ("Quint Out",         (int)AnimationType.Quint_Out),
            ("Quint InOut",       (int)AnimationType.Quint_InOut),
            ("Quint OutIn",       (int)AnimationType.Quint_OutIn),
            // Sine
            ("Sine In",           (int)AnimationType.Sine_In),
            ("Sine Out",          (int)AnimationType.Sine_Out),
            ("Sine InOut",        (int)AnimationType.Sine_InOut),
            ("Sine OutIn",        (int)AnimationType.Sine_OutIn),
            // Circ
            ("Circ In",           (int)AnimationType.Circ_In),
            ("Circ Out",          (int)AnimationType.Circ_Out),
            ("Circ InOut",        (int)AnimationType.Circ_InOut),
            ("Circ OutIn",        (int)AnimationType.Circ_OutIn),
            // Expo
            ("Expo In",           (int)AnimationType.Expo_In),
            ("Expo Out",          (int)AnimationType.Expo_Out),
            ("Expo InOut",        (int)AnimationType.Expo_InOut),
            ("Expo OutIn",        (int)AnimationType.Expo_OutIn),
            // Back
            ("Back In",           (int)AnimationType.Back_In),
            ("Back Out",          (int)AnimationType.Back_Out),
            ("Back InOut",        (int)AnimationType.Back_InOut),
            ("Back OutIn",        (int)AnimationType.Back_OutIn),
            // Elastic
            ("Elastic In",        (int)AnimationType.Elastic_In),
            ("Elastic Out",       (int)AnimationType.Elastic_Out),
            ("Elastic InOut",     (int)AnimationType.Elastic_InOut),
            ("Elastic OutIn",     (int)AnimationType.Elastic_OutIn),
            // Bounce
            ("Bounce In",         (int)AnimationType.Bounce_In),
            ("Bounce Out",        (int)AnimationType.Bounce_Out),
            ("Bounce InOut",      (int)AnimationType.Bounce_InOut),
            ("Bounce OutIn",      (int)AnimationType.Bounce_OutIn),
        };
        return list.ToArray();
    }
}
