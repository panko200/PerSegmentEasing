using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;

#nullable enable
namespace PerSegmentEasing;

/// <summary>
/// AnimationSlider の右クリックメニューに「中間点個別イージング」を追加する。
/// 選択すると AnimationType がマーカーID に設定される。
///
/// さらに、区間ごとのイージングを選択するためのサブメニューを表示する。
/// </summary>
[HarmonyPatch]
internal class ContextMenuPatch
{
    private const string ParentMenuTag = "PerSegmentEasing_Parent";

    private static MethodBase? TargetMethod()
        => typeof(AnimationSlider).GetMethod(
               "ContextMenu_Opened",
               BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>Prefix: 前回追加した我々のメニューを削除する</summary>
    private static void Prefix(object __instance)
    {
        try
        {
            var cm = GetContextMenu(__instance);
            if (cm == null) return;
            MenuItem? found = null;
            foreach (object item in (IEnumerable)cm.Items)
                if (item is MenuItem mi && mi.Tag is string t && t == ParentMenuTag)
                { found = mi; break; }
            if (found != null) cm.Items.Remove(found);
        }
        catch { }
    }

    /// <summary>Postfix: メニュー項目を追加する</summary>
    private static void Postfix(object __instance)
    {
        try
        {
            var cm = GetContextMenu(__instance);
            if (cm == null) return;

            var clickMethod = typeof(AnimationSlider).GetMethod(
                "ContextMenuItem_Click",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (clickMethod == null) return;

            int currentId = TryGetCurrentTypeId(__instance);
            bool isCurrentlyActive = PerSegmentEasingConsts.IsPerSegmentEasing(currentId);

            // ── メインメニュー項目 ──
            var parent = new MenuItem
            {
                Header = "中間点個別イージング(_P)",
                Tag = ParentMenuTag,
                IsChecked = isCurrentlyActive,
            };

            // 「有効/無効」の切り替え
            var toggleItem = new MenuItem
            {
                Header = isCurrentlyActive ? "無効にする" : "有効にする",
                IsCheckable = true,
                IsChecked = isCurrentlyActive,
            };
            toggleItem.Click += (sender, e) =>
            {
                try
                {
                    if (isCurrentlyActive)
                    {
                        // 無効化: 直線移動に戻す
                        var fakeItem = new MenuItem { Tag = ((int)AnimationType.直線移動).ToString() };
                        clickMethod.Invoke(__instance, new object[] { fakeItem, e });
                    }
                    else
                    {
                        // 有効化: マーカーIDを設定
                        var animation = GetAnimation(__instance);
                        if (animation != null)
                        {
                            // 区間データを初期化
                            int segmentCount = (animation.KeyFrames?.Count ?? 0) + 1;
                            PerSegmentEasingStore.InitializeForAnimation(animation, segmentCount);
                        }

                        var fakeItem = new MenuItem { Tag = PerSegmentEasingConsts.BaseId.ToString() };
                        clickMethod.Invoke(__instance, new object[] { fakeItem, e });
                    }
                }
                catch { }
            };
            parent.Items.Add(toggleItem);

            // ── 区間ごとのイージング設定（有効時のみ） ──
            if (isCurrentlyActive)
            {
                parent.Items.Add(new Separator());

                var animation = GetAnimation(__instance);
                if (animation != null)
                {
                    var storeData = PerSegmentEasingStore.GetData(animation);
                    int segmentCount = (animation.KeyFrames?.Count ?? 0) + 1;

                    // データがなければ初期化
                    if (storeData == null || storeData.SegmentEasings.Count == 0)
                    {
                        PerSegmentEasingStore.InitializeForAnimation(animation, segmentCount);
                        storeData = PerSegmentEasingStore.GetData(animation);
                    }

                    // 区間数の変化に対応
                    while (storeData != null && storeData.SegmentEasings.Count < segmentCount)
                        storeData.SegmentEasings.Add((int)AnimationType.直線移動);

                    for (int seg = 0; seg < segmentCount; seg++)
                    {
                        int capturedSeg = seg;
                        int currentEasingId = storeData != null && seg < storeData.SegmentEasings.Count
                            ? storeData.SegmentEasings[seg]
                            : (int)AnimationType.直線移動;

                        var segMenu = new MenuItem
                        {
                            Header = $"区間 {seg + 1}: {PerSegmentEasingConsts.GetEasingName(currentEasingId)}",
                        };

                        // サブメニューにイージング一覧を追加
                        foreach (var (easingName, easingId) in PerSegmentEasingConsts.AvailableEasings)
                        {
                            int capturedEasingId = easingId;
                            var easingItem = new MenuItem
                            {
                                Header = easingName,
                                IsCheckable = true,
                                IsChecked = currentEasingId == easingId,
                            };
                            easingItem.Click += (s, ev) =>
                            {
                                try
                                {
                                    var anim = GetAnimation(__instance);
                                    if (anim == null) return;
                                    PerSegmentEasingStore.SetSegmentEasing(anim, capturedSeg, capturedEasingId);
                                }
                                catch { }
                            };
                            segMenu.Items.Add(easingItem);
                        }

                        parent.Items.Add(segMenu);
                    }

                    // ── 一括設定 ──
                    parent.Items.Add(new Separator());
                    var bulkMenu = new MenuItem { Header = "一括設定" };
                    foreach (var (easingName, easingId) in PerSegmentEasingConsts.AvailableEasings)
                    {
                        int capturedEasingId = easingId;
                        var item = new MenuItem { Header = $"全区間を「{easingName}」に" };
                        item.Click += (s, ev) =>
                        {
                            try
                            {
                                var anim = GetAnimation(__instance);
                                if (anim == null) return;
                                int sc = (anim.KeyFrames?.Count ?? 0) + 1;
                                for (int i = 0; i < sc; i++)
                                    PerSegmentEasingStore.SetSegmentEasing(anim, i, capturedEasingId);
                            }
                            catch { }
                        };
                        bulkMenu.Items.Add(item);
                    }
                    parent.Items.Add(bulkMenu);
                }
            }

            cm.Items.Add(parent);
        }
        catch { }
    }

    // ─── ヘルパー ──────────────────────────────────────────

    private static ContextMenu? GetContextMenu(object instance)
        => typeof(AnimationSlider)
               .GetField("contextMenu", BindingFlags.Instance | BindingFlags.NonPublic)
               ?.GetValue(instance) as ContextMenu;

    private static int TryGetCurrentTypeId(object instance)
    {
        try
        {
            var anim = GetAnimation(instance);
            if (anim == null) return -1;
            return (int)anim.AnimationType;
        }
        catch { }
        return -1;
    }

    private static Animation? GetAnimation(object instance)
    {
        try
        {
            var animProp = typeof(AnimationSlider).GetProperty(
                "Animation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return animProp?.GetValue(instance) as Animation;
        }
        catch { }
        return null;
    }
}
