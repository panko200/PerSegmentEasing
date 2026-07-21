using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace PerSegmentEasing;

/// <summary>
/// 区間ごとのイージング設定を管理するストア。
///
/// ・メモリ上: ConditionalWeakTable&lt;Animation, SegmentEasingData&gt;
///   → Animation インスタンスが GC されると自動で解放される
///
/// ・永続化: サイドカーファイル (.ymmp.pse.json)
///   → プロジェクト保存時に書き出し、読み込み時に復元
///
/// Animation インスタンスの識別は、
/// プロジェクト構造をリフレクションで走査し、
/// Timeline → Item(Layer+Frame) → プロパティ名 で特定する。
/// </summary>
internal static class PerSegmentEasingStore
{
    // ─── メモリ上のデータ ──────────────────────────────────

    /// <summary>区間ごとのイージングデータ</summary>
    internal sealed class SegmentEasingData
    {
        /// <summary>
        /// 区間ごとのイージング種別 (AnimationType の int 値)。
        /// Index 0 = 最初の区間, Index 1 = 2番目の区間, ...
        /// 区間数 = 中間点数 + 1
        /// </summary>
        public List<int> SegmentEasings { get; set; } = new();
    }

    private static readonly ConditionalWeakTable<Animation, SegmentEasingData> _store = new();

    /// <summary>
    /// Animation に紐付いた区間ごとイージング設定を取得する。
    /// 存在しない場合は null を返す。
    /// </summary>
    public static SegmentEasingData? GetData(Animation animation)
    {
        _store.TryGetValue(animation, out var data);
        return data;
    }

    /// <summary>
    /// Animation に区間ごとイージング設定を紐付ける。
    /// 既に紐付いている場合は上書きする。
    /// </summary>
    public static SegmentEasingData GetOrCreateData(Animation animation)
    {
        return _store.GetOrCreateValue(animation);
    }

    /// <summary>
    /// Animation に区間ごとイージング設定をセットする。
    /// </summary>
    public static void SetData(Animation animation, SegmentEasingData data)
    {
        // ConditionalWeakTable にはRemoveがないため、
        // GetOrCreateValue で取得してから中身を差し替える
        var existing = _store.GetOrCreateValue(animation);
        existing.SegmentEasings = data.SegmentEasings;
    }

    /// <summary>
    /// 指定区間のイージング種別を取得する。
    /// 区間データが存在しないか、インデックスが範囲外の場合は直線移動を返す。
    /// </summary>
    public static int GetSegmentEasing(Animation animation, int segmentIndex)
    {
        var data = GetData(animation);
        if (data == null || segmentIndex < 0 || segmentIndex >= data.SegmentEasings.Count)
            return (int)AnimationType.直線移動;
        return data.SegmentEasings[segmentIndex];
    }

    /// <summary>
    /// 指定区間のイージング種別を設定する。
    /// 必要に応じてリストを拡張する。
    /// </summary>
    public static void SetSegmentEasing(Animation animation, int segmentIndex, int easingTypeId)
    {
        var data = GetOrCreateData(animation);
        // リストを必要なサイズまで拡張
        while (data.SegmentEasings.Count <= segmentIndex)
            data.SegmentEasings.Add((int)AnimationType.直線移動);
        data.SegmentEasings[segmentIndex] = easingTypeId;
    }

    /// <summary>
    /// 中間点個別イージングモードを初期化する。
    /// 全区間を直線移動で初期化する。
    /// </summary>
    public static void InitializeForAnimation(Animation animation, int segmentCount)
    {
        var data = GetOrCreateData(animation);
        data.SegmentEasings.Clear();
        for (int i = 0; i < segmentCount; i++)
            data.SegmentEasings.Add((int)AnimationType.直線移動);
    }

    // ─── 遅延読込のためのインフラ ──────────────────────────

    /// <summary>現在のプロジェクトファイルパス（SaveProject / OpenProject で更新される）</summary>
    internal static string? CurrentProjectFilePath { get; set; }

    /// <summary>現在の MainModel インスタンス（Timelines を取得するために必要）</summary>
    internal static object? CurrentMainModel { get; set; }

    /// <summary>遅延読込が完了済みかどうか</summary>
    private static string? _lastLazyLoadedPath;

    /// <summary>
    /// GetValue から呼ばれる遅延読み込み。
    /// マーカーID の Animation が見つかったがデータがない場合、
    /// サイドカーファイルからデータを復元する。
    /// </summary>
    public static void TryLazyLoad(Animation animation)
    {
        try
        {
            string? path = CurrentProjectFilePath;
            if (string.IsNullOrEmpty(path)) return;

            // 同じパスで既に読込済みなら再実行しない
            if (_lastLazyLoadedPath == path) return;
            _lastLazyLoadedPath = path;

            string sidecarPath = GetSidecarPath(path!);
            if (!File.Exists(sidecarPath)) return;

            // MainModel から Timelines を取得
            var timelines = GetTimelinesFromMainModel();
            if (timelines == null) return;

            LoadSidecar(path!, timelines.Cast<object>());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PerSegmentEasing] TryLazyLoad error: {ex.Message}");
        }
    }

    /// <summary>
    /// MainModel から Timelines を取得するヘルパー。
    /// </summary>
    private static System.Collections.IEnumerable? GetTimelinesFromMainModel()
    {
        try
        {
            var mainModel = CurrentMainModel;
            if (mainModel == null) return null;

            var scenesProp = mainModel.GetType().GetProperty("Scenes",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);
            var scenes = scenesProp?.GetValue(mainModel);
            if (scenes == null) return null;

            var timelinesProp = scenes.GetType().GetProperty("Timelines",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);
            return timelinesProp?.GetValue(scenes) as System.Collections.IEnumerable;
        }
        catch { }
        return null;
    }

    /// <summary>遅延読込フラグをリセットする（プロジェクト切り替え時に呼ぶ）</summary>
    internal static void ResetLazyLoadFlag()
    {
        _lastLazyLoadedPath = null;
    }

    // ─── サイドカーファイル ──────────────────────────────────

    /// <summary>
    /// サイドカーファイルのパスを取得する。
    /// </summary>
    public static string GetSidecarPath(string projectFilePath)
        => projectFilePath + ".pse.json";

    /// <summary>
    /// サイドカーファイルを保存する。
    /// プロジェクト全体の Timeline → Items を走査して、
    /// PerSegmentEasing が有効な Animation のデータを書き出す。
    /// </summary>
    public static void SaveSidecar(string projectFilePath, IEnumerable<object> timelines)
    {
        try
        {
            var sidecarData = new SidecarData { Version = 1, Entries = new List<SidecarEntry>() };

            int timelineIndex = 0;
            foreach (var timeline in timelines)
            {
                var itemsProp = timeline.GetType().GetProperty("Items");
                if (itemsProp == null) { timelineIndex++; continue; }

                var items = itemsProp.GetValue(timeline) as System.Collections.IEnumerable;
                if (items == null) { timelineIndex++; continue; }

                foreach (var item in items)
                {
                    var layerProp = item.GetType().GetProperty("Layer");
                    var frameProp = item.GetType().GetProperty("Frame");
                    if (layerProp == null || frameProp == null) continue;

                    int layer = (int)(layerProp.GetValue(item) ?? -1);
                    int frame = (int)(frameProp.GetValue(item) ?? -1);

                    // Animation プロパティを走査
                    foreach (var prop in item.GetType().GetProperties())
                    {
                        if (prop.PropertyType != typeof(Animation) || !prop.CanRead || prop.GetMethod == null) continue;

                        var animation = prop.GetValue(item) as Animation;
                        if (animation == null) continue;

                        if (!PerSegmentEasingConsts.IsPerSegmentEasing(animation.AnimationType))
                            continue;

                        var data = GetData(animation);
                        if (data == null || data.SegmentEasings.Count == 0) continue;

                        sidecarData.Entries.Add(new SidecarEntry
                        {
                            TimelineIndex = timelineIndex,
                            Layer = layer,
                            Frame = frame,
                            PropertyName = prop.Name,
                            SegmentEasings = new List<int>(data.SegmentEasings),
                        });
                    }

                    // VideoEffects 内の Animation も走査
                    ScanEffects(item, "VideoEffects", sidecarData, timelineIndex, layer, frame);
                    ScanEffects(item, "AudioEffects", sidecarData, timelineIndex, layer, frame);
                }
                timelineIndex++;
            }

            if (sidecarData.Entries.Count == 0)
            {
                string path = GetSidecarPath(projectFilePath);
                if (File.Exists(path))
                    File.Delete(path);
                return;
            }

            string json = JsonSerializer.Serialize(sidecarData, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(GetSidecarPath(projectFilePath), json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PerSegmentEasing] SaveSidecar error: {ex.Message}");
        }
    }

    /// <summary>
    /// サイドカーファイルを読み込み、Animation インスタンスにデータを復元する。
    /// </summary>
    public static void LoadSidecar(string projectFilePath, IEnumerable<object> timelines)
    {
        try
        {
            string path = GetSidecarPath(projectFilePath);
            if (!File.Exists(path)) return;

            string json = File.ReadAllText(path);
            var sidecarData = JsonSerializer.Deserialize<SidecarData>(json);
            if (sidecarData == null || sidecarData.Entries == null) return;

            // Timeline → Items をインデックス化
            var timelineList = timelines.ToList();

            foreach (var entry in sidecarData.Entries)
            {
                if (entry.TimelineIndex < 0 || entry.TimelineIndex >= timelineList.Count)
                    continue;

                var timeline = timelineList[entry.TimelineIndex];
                var itemsProp = timeline.GetType().GetProperty("Items");
                if (itemsProp == null) continue;

                var items = itemsProp.GetValue(timeline) as System.Collections.IEnumerable;
                if (items == null) continue;

                foreach (var item in items)
                {
                    var layerProp = item.GetType().GetProperty("Layer");
                    var frameProp = item.GetType().GetProperty("Frame");
                    if (layerProp == null || frameProp == null) continue;

                    int layer = (int)(layerProp.GetValue(item) ?? -1);
                    int frame = (int)(frameProp.GetValue(item) ?? -1);

                    if (layer != entry.Layer || frame != entry.Frame) continue;

                    // エフェクト内のプロパティかどうかで分岐
                    if (entry.PropertyName.Contains("."))
                    {
                        RestoreEffectAnimation(item, entry);
                    }
                    else
                    {
                        var prop = item.GetType().GetProperty(entry.PropertyName);
                        if (prop == null || prop.PropertyType != typeof(Animation) || !prop.CanRead || prop.GetMethod == null) continue;

                        var animation = prop.GetValue(item) as Animation;
                        if (animation == null) continue;

                        if (PerSegmentEasingConsts.IsPerSegmentEasing(animation.AnimationType))
                        {
                            SetData(animation, new SegmentEasingData
                            {
                                SegmentEasings = new List<int>(entry.SegmentEasings)
                            });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PerSegmentEasing] LoadSidecar error: {ex.Message}");
        }
    }

    // ─── ヘルパー ──────────────────────────────────────────

    private static void ScanEffects(
        object item, string effectsPropertyName,
        SidecarData sidecarData, int timelineIndex, int layer, int frame)
    {
        var effectsProp = item.GetType().GetProperty(effectsPropertyName);
        if (effectsProp == null) return;

        var effects = effectsProp.GetValue(item) as System.Collections.IEnumerable;
        if (effects == null) return;

        int effectIndex = 0;
        foreach (var effect in effects)
        {
            foreach (var prop in effect.GetType().GetProperties())
            {
                if (prop.PropertyType != typeof(Animation) || !prop.CanRead || prop.GetMethod == null) continue;

                var animation = prop.GetValue(effect) as Animation;
                if (animation == null) continue;

                if (!PerSegmentEasingConsts.IsPerSegmentEasing(animation.AnimationType))
                    continue;

                var data = GetData(animation);
                if (data == null || data.SegmentEasings.Count == 0) continue;

                sidecarData.Entries.Add(new SidecarEntry
                {
                    TimelineIndex = timelineIndex,
                    Layer = layer,
                    Frame = frame,
                    PropertyName = $"{effectsPropertyName}[{effectIndex}].{prop.Name}",
                    SegmentEasings = new List<int>(data.SegmentEasings),
                });
            }
            effectIndex++;
        }
    }

    private static void RestoreEffectAnimation(object item, SidecarEntry entry)
    {
        try
        {
            // "VideoEffects[0].X" のようなパスをパース
            string path = entry.PropertyName;
            int bracketStart = path.IndexOf('[');
            int bracketEnd = path.IndexOf(']');
            int dotAfterBracket = path.IndexOf('.', bracketEnd);

            if (bracketStart < 0 || bracketEnd < 0 || dotAfterBracket < 0) return;

            string effectsName = path.Substring(0, bracketStart);
            string indexStr = path.Substring(bracketStart + 1, bracketEnd - bracketStart - 1);
            string propName = path.Substring(dotAfterBracket + 1);

            if (!int.TryParse(indexStr, out int effectIndex)) return;

            var effectsProp = item.GetType().GetProperty(effectsName);
            if (effectsProp == null) return;

            var effects = effectsProp.GetValue(item) as System.Collections.IList;
            if (effects == null || effectIndex >= effects.Count) return;

            var effect = effects[effectIndex];
            if (effect == null) return;

            var prop = effect.GetType().GetProperty(propName);
            if (prop == null || prop.PropertyType != typeof(Animation) || !prop.CanRead || prop.GetMethod == null) return;

            var animation = prop.GetValue(effect) as Animation;
            if (animation == null) return;

            if (PerSegmentEasingConsts.IsPerSegmentEasing(animation.AnimationType))
            {
                SetData(animation, new SegmentEasingData
                {
                    SegmentEasings = new List<int>(entry.SegmentEasings)
                });
            }
        }
        catch { }
    }

    // ─── サイドカー JSON モデル ──────────────────────────────

    internal sealed class SidecarData
    {
        [JsonPropertyName("Version")]
        public int Version { get; set; } = 1;

        [JsonPropertyName("Entries")]
        public List<SidecarEntry> Entries { get; set; } = new();
    }

    internal sealed class SidecarEntry
    {
        [JsonPropertyName("TimelineIndex")]
        public int TimelineIndex { get; set; }

        [JsonPropertyName("Layer")]
        public int Layer { get; set; }

        [JsonPropertyName("Frame")]
        public int Frame { get; set; }

        /// <summary>
        /// "X", "Y", "Opacity" などのプロパティ名。
        /// エフェクト内の場合は "VideoEffects[0].X" 形式。
        /// </summary>
        [JsonPropertyName("PropertyName")]
        public string PropertyName { get; set; } = "";

        [JsonPropertyName("SegmentEasings")]
        public List<int> SegmentEasings { get; set; } = new();
    }
}
