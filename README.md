# DebugMenu

Unity のゲームを動かしながら、値を調整したり、テスト用の処理を呼び出したりできます。UI Toolkit を使ったメニューです。

![Game Debug のフィールドで Player パネルから騎士の HP、移動速度、所持金を調整する画面](Docs/DebugMenu.png)

- **画面下部のグローバルメニュー** は、デバッグメニューを開いている間、常に表示されます。画面の切り替えやログ表示など、どの画面でも使う操作を置けます。
- **画面上部のコンテンツメニュー** は、ホーム画面やバトル画面など、ゲームの画面ごとにメニューを切り替えたいときに使います。項目がないときはバーごと隠れます。

## インストール

Unity 6000.3 以降で使えます。Package Manager で **Install package from git URL** を選び、次のいずれかの URL を入力します。

**v0.1.0 を指定して導入する（推奨）**

```text
https://github.com/ggw-yamabato/DebugMenu.git?path=/Packages/jp.ggware.debugmenu#v0.1.0
```

**main の最新版を試す**

```text
https://github.com/ggw-yamabato/DebugMenu.git?path=/Packages/jp.ggware.debugmenu
```

インストール時のコミットは `packages-lock.json` に記録されます。更新するときは、使いたいタグの URL または最新版の URL をもう一度入力します。

ローカルから導入する場合は **Install package from disk** で [package.json](Packages/jp.ggware.debugmenu/package.json) を選びます。Game Debug と Basic に Input System は不要です。

**標準では Editor と Development Build でのみ動作します。** 製品ビルドではメニューを生成しません。設定は **Tools → Debug Menu → Settings** で変更できます。[ビルドごとの有効範囲](Packages/jp.ggware.debugmenu/Documentation~/index.md#ビルドごとの有効範囲)

## サンプルを試す

Package Manager の **DebugMenu → Samples** で試したいサンプルの **Import** を選びます。

- **Game Debug**　`GameDebug.unity` を再生すると、標準設定では冒頭の画像と同じ **Player** パネルが開きます。**Take Damage** で騎士の HP を減らすと、右上のゲージも変わります。[画像で見る操作例](#game-debug-の操作例) ・ [時刻や天候の変更など、詳しい操作](Packages/jp.ggware.debugmenu/README.md#game-debug-でゲームの状態を変える)
- **Basic**　`Basic.unity` を再生し、上部の **Tools → Log message** を押すと、Console に `Hello from DebugMenu!` が表示されます。
- **Input System**　[F1 キーやゲームパッドでメニューを操作](Packages/jp.ggware.debugmenu/Documentation~/index.md#input-system-サンプル)できます。Game Debug や Basic と組み合わせて使えます。

画面左下の **×** でメニューを閉じます。標準の呼び出し操作は画面左上を素早く3回クリックまたはタップです。

## やりたいことから探す

| やりたいこと | 使い方 |
| --- | --- |
| 自分のゲームにメニューを付ける | [そのまま使えるスクリプト](Packages/jp.ggware.debugmenu/README.md#自分のシーンに追加する) |
| ボタンやスライダーなどを追加する | [メニュー項目一覧とコード例](Packages/jp.ggware.debugmenu/Documentation~/index.md#メニュー項目一覧) |
| 画面ごとに操作を入れ替える | [上下のメニューの使い分け](Packages/jp.ggware.debugmenu/Documentation~/index.md#画面の切り替え) |
| Unity のシーンを切り替えても共通操作を使う | [シーン切り替え時の登録と解除](Packages/jp.ggware.debugmenu/Documentation~/index.md#unity-のシーンを切り替える) |
| 隠して起動する、タップ操作を変える | [呼び出し設定](Packages/jp.ggware.debugmenu/Documentation~/index.md#呼び出し設定) |
| F1 キーやゲームパッドで開く | [Input System サンプル](Packages/jp.ggware.debugmenu/Documentation~/index.md#input-system-サンプル) |

## Game Debug の操作例

`GameDebug.unity` を再生して試せます。各機能の見出しから、使い方やコード例を参照できます。

| [項目の絞り込み](Packages/jp.ggware.debugmenu/Documentation~/index.md#メニューアイテムフィルター) | [数値の直接入力](Packages/jp.ggware.debugmenu/Documentation~/index.md#数値入力) |
| --- | --- |
| ![Player で hp を検索し、HP と Restore HP だけが表示された状態](Docs/Features/PanelFilter.png) | ![Move Speed の入力欄に 6.25 を入力した状態](Docs/Features/NumberInput.png) |
| **Player** の検索欄に `hp` と入力すると、**HP** と **Restore HP** が残ります。 | 検索語を消して **Move Speed** の数値を押し、`6.25` と入力して **OK** を押します。 |

| [子パネルでの装備変更](Packages/jp.ggware.debugmenu/Documentation~/index.md#子パネル) | [カラーピッカー](Packages/jp.ggware.debugmenu/Documentation~/index.md#カラーピッカー) |
| --- | --- |
| ![Equipment で杖を装備し、盾を外した騎士](Docs/Features/Equipment.png) | ![Cape Color で変更前の赤と編集中の青緑を比較する画面](Docs/Features/ColorPicker.png) |
| **Player → Equipment** を開き、**Weapon** を **Staff** に変更します。**Shield** をオフにすると盾が消えます。 | **Cape Color** の色見本を押し、色を選ぶか `#13C7ADFF` と入力します。**OK** でマントの色が変わります。 |

| [検索付きコンボボックス](Packages/jp.ggware.debugmenu/Documentation~/index.md#リストボックスとコンボボックス) | [enum のリストボックス](Packages/jp.ggware.debugmenu/Documentation~/index.md#リストボックスとコンボボックス) |
| --- | --- |
| ![Enemy Type で ro に一致する Frost Slime と Royal Slime を表示](Docs/Features/ComboBox.png) | ![Difficulty の Easy、Normal、Hard のうち Normal が選択された状態](Docs/Features/EnumList.png) |
| 下部の **Battle** に切り替え、**Enemy Type** を開きます。`ro` で候補を絞り、敵を選んで **Spawn Enemy** を押します。 | **Difficulty** で難易度を選び、**Enemy Settings → Enemy Attack** を押すと、難易度と敵の数に応じて HP が減ります。 |

| [アラート](Packages/jp.ggware.debugmenu/Documentation~/index.md#ポップアップ) | [確認ダイアログ](Packages/jp.ggware.debugmenu/Documentation~/index.md#ポップアップ) |
| --- | --- |
| ![Ember Vale の操作案内と OK ボタン](Docs/Features/Alert.png) | ![Reload で状態をリセットする前に Cancel と OK を選べる画面](Docs/Features/Confirm.png) |
| 下部の **System → About** で操作案内を表示します。**OK** で閉じます。 | 下部の **Reload** を押します。**Cancel** で今の状態を保ち、**OK** で初期状態のフィールドに戻ります。 |

## Development シーンで各機能を試す

リポジトリ全体をクローンし、Unity Hub でルートフォルダーを開きます。使用する Unity のバージョンは [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) で確認できます。

[Development シーン](Assets/Scenes/Development.unity) を再生し、左上を素早く3回クリックまたはタップします。キーボードの **F1** またはゲームパッドの **Select / View** でも開けます。

| 試す機能 | 操作 |
| --- | --- |
| 画面の切り替え | 下部の **Home** と **Battle** で上部のメニューを切り替え、**Clear** で解除します。 |
| 項目の検索 | **Home Tools** の検索欄に `difficulty` を入力すると、グループ内の **Preview difficulty** も表示されます。 |
| 色の変更 | **Tint** で色を選び、**OK** を押すと Console にカラーコードが表示されます。 |
| ダイアログ | 上部の **Alert** で通知を表示し、**Confirm** で設定のリセットを試せます。 |
| メニュー全体を閉じる | 左下の **×** を押します。 |

[利用ガイド](Packages/jp.ggware.debugmenu/Documentation~/index.md) ・ [変更履歴](Packages/jp.ggware.debugmenu/CHANGELOG.md)

## ライセンス

[MIT License](LICENSE.md) © 2026 ggware
