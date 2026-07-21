using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

#nullable enable
namespace PerSegmentEasing;

/// <summary>
/// プロジェクトの保存・読み込みをフックして
/// サイドカーファイルの書き出し・復元を行う。
///
/// 保存: MainModel.SaveProject(string file) の Postfix で即座にサイドカーを書き出す。
/// 読込: OpenProjectAsync は async のため Postfix のタイミングが難しい。
///       代わりに以下の戦略を取る:
///       1. OpenProjectAsync の Prefix で MainModel インスタンスとパスを記録
///       2. GetValue で初めてマーカーID に遭遇した時に、遅延読込を行う
///       3. ChangeProjectPath もフックして、確実にパスを記録する
/// </summary>
internal static class SaveLoadPatch
{
    internal static void Apply(Harmony harmony)
    {
        try
        {
            var ymmAssembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "YukkuriMovieMaker");
            if (ymmAssembly == null) return;

            var mainModelType = ymmAssembly.GetType("YukkuriMovieMaker.Project.MainModel");
            if (mainModelType == null) return;

            // ── SaveProject パッチ（同期メソッド、確実に動く）──
            var saveMethod = mainModelType.GetMethod(
                "SaveProject",
                BindingFlags.Instance | BindingFlags.Public,
                null,
                new Type[] { typeof(string) },
                null);

            if (saveMethod != null)
            {
                harmony.Patch(saveMethod,
                    postfix: new HarmonyMethod(typeof(SaveLoadPatch), nameof(SaveProject_Postfix)));
            }

            // ── OpenProjectAsync パッチ（Prefix でインスタンスとパスを記録）──
            var openMethods = mainModelType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => m.Name == "OpenProjectAsync")
                .ToArray();

            foreach (var openMethod in openMethods)
            {
                try
                {
                    harmony.Patch(openMethod,
                        prefix: new HarmonyMethod(typeof(SaveLoadPatch), nameof(OpenProject_Prefix)));
                }
                catch { }
            }

            // ── ChangeProjectPath パッチ（プロジェクトパス変更検出）──
            var changePathMethod = mainModelType.GetMethod(
                "ChangeProjectPath",
                BindingFlags.Instance | BindingFlags.Public,
                null,
                new Type[] { typeof(string) },
                null);

            if (changePathMethod != null)
            {
                harmony.Patch(changePathMethod,
                    postfix: new HarmonyMethod(typeof(SaveLoadPatch), nameof(ChangeProjectPath_Postfix)));
            }

            // ── CreateNewProject パッチ（新規プロジェクト作成検出）──
            var createNewMethods = mainModelType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => m.Name == "CreateNewProject")
                .ToArray();

            foreach (var method in createNewMethods)
            {
                try
                {
                    harmony.Patch(method,
                        prefix: new HarmonyMethod(typeof(SaveLoadPatch), nameof(CreateNewProject_Prefix)));
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PerSegmentEasing] SaveLoadPatch.Apply error: {ex.Message}");
        }
    }

    /// <summary>
    /// SaveProject の Postfix: プロジェクト保存後にサイドカーファイルを書き出す。
    /// </summary>
    private static void SaveProject_Postfix(object __instance, string file)
    {
        try
        {
            // MainModel インスタンスを記録
            PerSegmentEasingStore.CurrentMainModel = __instance;
            PerSegmentEasingStore.CurrentProjectFilePath = file;

            var timelines = GetTimelines(__instance);
            if (timelines == null) return;
            PerSegmentEasingStore.SaveSidecar(file, timelines.Cast<object>());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PerSegmentEasing] SaveProject_Postfix error: {ex.Message}");
        }
    }

    /// <summary>
    /// OpenProjectAsync の Prefix: MainModel インスタンスとパスを記録する。
    /// 実際の読込は遅延読込（GetValue 時）で行う。
    /// </summary>
    private static void OpenProject_Prefix(object __instance, string filePath)
    {
        try
        {
            PerSegmentEasingStore.CurrentMainModel = __instance;
            if (!string.IsNullOrEmpty(filePath))
            {
                PerSegmentEasingStore.CurrentProjectFilePath = filePath;
                PerSegmentEasingStore.ResetLazyLoadFlag();
            }
        }
        catch { }
    }

    /// <summary>
    /// ChangeProjectPath の Postfix: 「名前を付けて保存」等でパスが変わった場合。
    /// </summary>
    private static void ChangeProjectPath_Postfix(object __instance, string path)
    {
        try
        {
            PerSegmentEasingStore.CurrentMainModel = __instance;
            if (!string.IsNullOrEmpty(path))
            {
                PerSegmentEasingStore.CurrentProjectFilePath = path;
            }
        }
        catch { }
    }

    /// <summary>
    /// CreateNewProject の Prefix: 新規プロジェクト作成時にデータをリセット。
    /// </summary>
    private static void CreateNewProject_Prefix(object __instance)
    {
        try
        {
            PerSegmentEasingStore.CurrentMainModel = __instance;
            PerSegmentEasingStore.CurrentProjectFilePath = null;
            PerSegmentEasingStore.ResetLazyLoadFlag();
        }
        catch { }
    }

    // ─── ヘルパー ──────────────────────────────────────────

    private static System.Collections.IEnumerable? GetTimelines(object mainModel)
    {
        try
        {
            var scenesProp = mainModel.GetType().GetProperty("Scenes",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var scenes = scenesProp?.GetValue(mainModel);
            if (scenes == null) return null;

            var timelinesProp = scenes.GetType().GetProperty("Timelines",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return timelinesProp?.GetValue(scenes) as System.Collections.IEnumerable;
        }
        catch { }
        return null;
    }
}
