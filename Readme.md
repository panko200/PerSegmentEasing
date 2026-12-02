# プラグイン情報

[![Release](https://img.shields.io/github/v/release/panko200/PerSegmentEasing)](https://github.com/panko200/PerSegmentEasing)
[![Downloads](https://img.shields.io/github/downloads/panko200/PerSegmentEasing/total)](https://github.com/panko200/PerSegmentEasing/releases/latest)
[![License](https://img.shields.io/github/license/panko200/PerSegmentEasing)](https://github.com/panko200/PerSegmentEasing/blob/master/LICENSE)
[![Last Commit](https://img.shields.io/github/last-commit/panko200/PerSegmentEasing)](https://github.com/panko200/PerSegmentEasing/commits/master)

中間点個別イージング  
製作者：Panko200  
配布場所：https://github.com/panko200/PerSegmentEasing

## 概要

YukkuriMovieMaker4 にて動作するイージング拡張プラグインです。  
アニメーションスライダーの「中間点（キーフレーム）」ごとに、異なるイージング種別（直線移動、Quad、Bounce等）を個別かつ直感的に設定できるようにします。

## 使用方法

1. プラグインをインストールして YMM4 を起動する。
2. アニメーションさせたいアイテム（図形、テキスト、画像等）を追加する。
3. アニメーションスライダーの右側にあるアイコンボタンを右クリックする。
4. コンテキストメニューから `中間点個別イージング` > `有効にする` を選択する。
5. 右クリックメニューの `区間 1: ーー` / `区間 2: ーー` ... から各区間に適用したいイージングを設定する。

## アンインストール方法

1. YMM4 を起動して `ヘルプ(H)` > `その他` > `プラグインフォルダを開く` をクリックする。
2. YMM4 を終了する。
3. `PerSegmentEasing` という名前のフォルダを削除する。

## 注意点

OS : Windows11 (64bit)  
ゆっくりMovieMaker4 : v4.53.0.9  
CPU : Ryzen 7 9700X  
GPU : NVIDIA Geforce RTX 4070 Ti  
RAM : DDR5 64GB  
にて動作確認をしています。

### 運用上の注意

_免責事項: 作者は、本プラグインの使用または使用不能に起因するいかなる損害についても、一切の責任を負いません。_

### プロジェクト保存とファイル移動について

本プラグインは設定を保持するため、プロジェクトファイル（`.ymmp`）と同じ場所にファイル（`.ymmp.pse.json`）を作成します。  
プロジェクトファイルを別の場所に移動、もしくは配布する場合は、**`.ymmp` と `.ymmp.pse.json` を必ずセットで移動**してください。

### プラグイン未導入環境での閲覧について

本プラグインで「中間点個別イージング」を有効にしたプロジェクトを、**本プラグインがインストールされていないYMM4環境**で開くと、YMM4標準のイージング処理で未知のIDエラーが発生します。他環境でプロジェクトを開く際は本プラグインをあらかじめ導入してください。

### ID競合について

本プラグインは内部で AnimationType に独自の ID（デフォルト: `3000000`）を割り当てています。  
他のプラグインと ID が競合した場合、プラグインフォルダ内の `config.json` を開き、`BaseId` の値を別の大きな整数に変更してから YMM4 を再起動してください。

```json
{
  "BaseId": 3000000
}
```

**ただし、BaseId を変更すると、変更前の設定で保存されたプロジェクトでは「中間点個別イージング」の設定が正常に読み込めなくなります。**

## アップデート内容

v1.0.0  
公開

v1.0.1  
YMM4v4.58以降に対応

## ライセンス

このプラグインは、以下のライブラリを使用しています。

Harmony (Lib.Harmony)

- License: MIT License
- https://github.com/pardeike/Harmony

本プロジェクトは、MIT License のもと公開しています。  
[MIT License](./LICENSE)
