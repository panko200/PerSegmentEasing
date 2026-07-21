using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

#nullable enable
namespace PerSegmentEasing;

/// <summary>
/// プラグインフォルダ内の config.json から設定を読み込む。
///
/// config.json の場所:
///   YMM4\user\plugin\PerSegmentEasing\config.json
///
/// 初回起動時に自動生成される。
/// BaseId が他のプラグインと競合する場合は config.json を直接編集してください。
/// 編集後は YMM4 を再起動する必要があります。
/// </summary>
internal static class PerSegmentEasingConfig
{
    private static readonly string ConfigPath =
        Path.Combine(
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".",
            "config.json");

    /// <summary>AnimationType のマーカー ID。</summary>
    public static int BaseId { get; private set; } = 3_000_000;

    public static void Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                var data = JsonSerializer.Deserialize<ConfigData>(json);
                if (data != null && data.BaseId > 0)
                    BaseId = data.BaseId;
            }
            else
            {
                Save();
            }
        }
        catch
        {
            // 読み込み失敗時はデフォルト値のまま続行
        }
    }

    private static void Save()
    {
        try
        {
            var data = new ConfigData { BaseId = BaseId };
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(ConfigPath, json);
        }
        catch { }
    }

    private sealed class ConfigData
    {
        /// <summary>
        /// AnimationType のマーカー ID。
        /// 他のプラグインと競合する場合は任意の大きな整数に変更してください。
        /// 変更後は YMM4 を再起動してください。
        /// </summary>
        [JsonPropertyName("BaseId")]
        public int BaseId { get; set; } = 3_000_000;
    }
}
