using HarmonyLib;
using System;
using System.Reflection;
using System.Windows;
using YukkuriMovieMaker.Plugin;

#nullable enable
namespace PerSegmentEasing;

/// <summary>
/// 中間点個別イージングプラグイン
///
/// YMM4 の各アニメーションパラメータ（X, Y, 不透明度 等）に対して、
/// 中間点（キーフレーム）ごとに異なるイージングを設定できるようにする。
///
/// 技術的アプローチ:
///   1. AnimationType に 1つだけマーカーID を使い「中間点個別イージングモード」を示す
///   2. 区間ごとのイージング情報は ConditionalWeakTable で保持
///   3. Animation.GetValue を Harmony Prefix でパッチし、区間ごとに異なるイージングで補間
///   4. プロジェクト保存時にサイドカーファイル (.ymmp.pse.json) へ書き出し、読み込み時に復元
/// </summary>
public class PerSegmentEasingPlugin : IPlugin
{
    private static bool _initialized;

    static PerSegmentEasingPlugin()
    {
        if (_initialized) return;
        Initialize();
        _initialized = true;
    }

    public string Name => "中間点個別イージング";

    private static void Initialize()
    {
        try
        {
            PerSegmentEasingConfig.Load();

            var harmony = new Harmony("com.PerSegmentEasing.persegmenteasing");

            // 属性で書けるパッチは一括適用
            harmony.PatchAll(Assembly.GetExecutingAssembly());

            // 拡張メソッドは手動で適用（属性方式だと誤動作する）
            ToExoStringPatch.Apply(harmony);

            // 保存/読み込みフック
            SaveLoadPatch.Apply(harmony);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"初期化エラー: {ex.Message}\n\n{ex.StackTrace}",
                "PerSegmentEasingPlugin Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
