# DebugMenu 利用ガイド

[自分のシーンに追加する](../README.md#自分のシーンに追加する) の例で **Tools** パネルを開けたら、目的に合う項目を追加してください。

- [メニュー項目一覧](#メニュー項目一覧) ・ [パネルの幅](#パネルの幅) ・ [項目の絞り込み](#メニューアイテムフィルター)
- [上部と下部の使い分け](#画面の切り替え) ・ [Unity のシーンを切り替える](#unity-のシーンを切り替える)
- [呼び出し設定](#呼び出し設定) ・ [キーボードとゲームパッド](#キーボードとゲームパッド) ・ [ポップアップ](#ポップアップ)
- [ビルドごとの有効範囲](#ビルドごとの有効範囲) ・ [配色](#配色とフォーカス表示) ・ [フォントサイズ](#フォントサイズ)

## メニュー項目一覧

バーに直接置けるのは、押したらすぐに実行するボタンと、パネルを開くボタンです。パネルの中には値の調整や一覧からの選択など、複数の項目を並べられます。

| 項目 | メソッド | 使い方 |
| --- | --- | --- |
| [ボタン](#ボタン) | `AddButton` | 押すたびに処理を実行します。バーにも置けます。 |
| [パネル](#パネルを開く) | `AddPanel` | バーに開閉ボタンを置きます。 |
| [ラベル](#ラベルと区切り線) | `AddLabel` | 見出しや説明文を表示します。 |
| [区切り線](#ラベルと区切り線) | `AddSeparator` | 前後の項目を線で区切ります。 |
| [チェックボックス](#チェックボックス) | `AddCheckBox` | オン・オフを切り替えます。 |
| [数値スライダー](#数値スライダー) | `AddValue` | 整数または小数をドラッグで調整します。数値欄から直接入力もできます。 |
| [リストボックス](#リストボックスとコンボボックス) | `AddListBox` | 文字列の一覧から選び、選んだ位置を受け取ります。 |
| [コンボボックス](#リストボックスとコンボボックス) | `AddComboBox` | 文字列の一覧を入力した文字で絞り込めます。 |
| [列挙型のリストボックス](#リストボックスとコンボボックス) | `AddEnumListBox` | enum のメンバー名から選び、列挙値を受け取ります。 |
| [列挙型のコンボボックス](#リストボックスとコンボボックス) | `AddEnumComboBox` | enum のメンバー名を検索して選びます。 |
| [カラーピッカー](#カラーピッカー) | `AddColorPicker` | 色と透明度を調整し、確定した `Color` を受け取ります。 |
| [折り畳みグループ](#折り畳みグループ) | `AddGroup` | 関連する項目をパネル内でまとめて開閉します。 |
| [子パネル](#子パネル) | `AddChildPanel` | 詳細な設定を別のパネルに分けます。 |
| [作成済みの項目](#作成済みの項目を追加する) | `AddItem` | 作成した項目をパネルやグループに追加し、後から値や表示を変えられます。 |

### パネルを開く

[最初のスクリプト](../README.md#自分のシーンに追加する) と同じく、`using ggw.DebugMenu;` と `using UnityEngine;` を追加します。以下の例では `menu` を上部バー、`panel` を **Tools** パネルとして使います。各項目のコードは `panel` を作った後に追加します。

```csharp
var menu = new MenuBar();
var panel = menu.AddPanel(new Panel("Tools"));
DebugMenuSystem.SetContentMenu(menu);
```

**Tools** を押すとパネルが開き、もう一度押すと閉じます。別のパネルを開くと前のパネルは閉じます。コードからは `menu.TogglePanel(panel)` で開閉し、`panel.IsVisible` で表示状態を確認できます。不要になったら `menu.RemovePanel(panel)` でバーから外します。

### ボタン

すぐに実行したい操作はバーに、パネルを開いたときだけ使う操作はパネルに追加します。コールバックには押された `Button` が渡ります。引数を使わない場合は `_` と書けます。バーに追加した項目は `menu.FindItem("Version")` のように名前で探せます。

```csharp
menu.AddButton("Version", _ => DebugMenuSystem.ShowAlert("Version", Application.version));
panel.AddButton("Reset speed", button =>
{
    Time.timeScale = 1f;
    Debug.Log(button.Label);
});
```

### ラベルと区切り線

`AddLabel` は操作を受け付けない文字列を表示します。`AddSeparator` は項目の間に線を引きます。

```csharp
panel.AddLabel("Build " + Application.version);
panel.AddSeparator();
panel.AddLabel("Player settings");
```

### チェックボックス

第2引数で初期状態を指定します。状態が変わると、コールバックにオンなら `true`、オフなら `false` が `bool` 型で渡されます。

```csharp
var details = panel.AddCheckBox("Show details", false, isOn =>
    Debug.Log(isOn ? "Details on" : "Details off"));
panel.AddButton("Hide details", _ => details.IsChecked = false);
```

戻り値の `IsChecked` で状態を読み書きできます。コードから変更した場合も、状態が変わったときだけ通知します。後から処理を登録する場合は、第3引数を省略して `OnValueChanged` を使います。

```csharp
var verbose = panel.AddCheckBox("Verbose", false);
verbose.OnValueChanged += isOn => Debug.Log(isOn ? "Verbose on" : "Verbose off");
```

### 数値スライダー

`panel.AddValue` と `group.AddValue` に項目名、最小値、最大値、初期値を指定します。最後に変更時の処理を渡すこともできます。整数には `int`、大きな整数には `long`（末尾に `L`）、小数には `float`（末尾に `f`）を使います。

```csharp
Value<float> speed = panel.AddValue("Speed", 0f, 2f, 1f, v => Time.timeScale = v);
Value<int> count = panel.AddValue("Count", 1, 10, 3, v => Debug.Log(v));
Value<long> score = panel.AddValue("Score", 0L, long.MaxValue, 9_007_199_254_740_993L);
score.OnValueChanged += v => Debug.Log(v);
score.CurrentValue += 1L;
```

戻り値の `CurrentValue` と `OnValueChanged` は指定した数値と同じ型です。整数に小数を入力すると最も近い整数に丸め、ちょうど中間なら偶数を選びます。範囲外の値は上限または下限に収まります。確定値が変わったときだけ通知します。

範囲が広いと、ドラッグでは一度に多くの値を飛び越えます。整数を1ずつ変えるには左右キーかゲームパッドを使います。正確な値を指定するには数値欄を押して [数値入力](#数値入力) を開きます。

### 折り畳みグループ

`panel.AddGroup` が返す `Group` に項目を追加します。初めは閉じており、見出しを押すと開きます。閉じても中の値は保たれます。

```csharp
var group = panel.AddGroup("Camera");
group.AddCheckBox("Follow", true, value => Debug.Log(value));
group.AddValue("Distance", 1f, 20f, 5f, distance => Debug.Log(distance));
```

ボタン、ラベル、区切り線、チェックボックス、数値、各種選択欄、カラーピッカーはグループにも追加できます。`AddGroup` と `AddChildPanel` は `Panel` から呼び出します。

### 子パネル

親パネルに表示するボタン名と、開きたい `Panel` を渡します。下の例では **Tools → Open network** で **Network** が開きます。戻るボタンで **Tools** に戻ります。

```csharp
var network = new Panel("Network");
network.AddButton("Ping", _ => Debug.Log("Ping"));
panel.AddChildPanel("Open network", network);
```

子パネルにも子パネルを追加できます。同じ子を複数の親に登録したり、自分自身や祖先を子に指定したりすることはできません。

親のないパネルは、上下のバーに同じものを登録できます。たとえば、**Tools** を両方のバーに登録すると、どちらからも **Tools → Open network** で **Network** を開けます。

子パネルを `MenuBar.AddPanel` に渡した場合や、バーに登録中のパネルを `AddChildPanel` に渡した場合は `InvalidOperationException` が発生します。バーのパネルを子に変更するには、登録先すべてで `menu.RemovePanel(panel)` を呼んでから `AddChildPanel` に渡します。バーを非表示にしたり、別のメニューに切り替えたりしても、そのバーへの登録は残ります。

### 作成済みの項目を追加する

後から表示を更新したい場合は、項目を自分で作って `AddItem` に渡します。下の例では、**Hit** を押すたびに同じラベルの表示を更新します。

```csharp
var counter = new ggw.DebugMenu.Label("Hits 0");
int hits = 0;
panel.AddItem(counter);
panel.AddButton("Hit", _ => counter.Text = $"Hits {++hits}");
```

スライダーを自分で作る場合は、`new Value<int>(...)`、`new Value<long>(...)`、`new Value<float>(...)` を `AddItem` に渡します。従来の `new Value(...)` の `CurrentValue` と `OnValueChanged` は `float` 型です。整数を正確に扱うには型を指定するか、`AddValue` の戻り値を使ってください。

独自の項目を追加する場合は `IDebugMenuParts` を実装します。

## リストボックスとコンボボックス

`Panel` と `Group` の両方に追加できます。`using System.Collections.Generic;` を追加すると、候補を `List<string>` で渡せます。すべての選択項目は普段は現在値だけを表示し、押すと選択中の候補にフォーカスして一覧を開きます。

| 操作 | 文字列リスト | enum |
| --- | --- | --- |
| 一覧から選択 | `AddListBox` | `AddEnumListBox` |
| 一覧から選択・文字で絞り込み | `AddComboBox` | `AddEnumComboBox` |

コンボボックスでは一覧から直接選ぶか、検索欄に候補名の一部を入力してください。大文字・小文字は区別しません。例として `la` で `Lake` を選ぶと、コールバックに渡るのは下の例の元の位置 `2` です。入力した文字列自体は登録されません。候補がない場合は検索語を修正するかキャンセルできます。開き直すと検索欄は空になります。

```csharp
// クラス内で宣言
private enum Difficulty { Easy = 10, Normal = 20, Hard = 50 }

private void AddChoices(ggw.DebugMenu.Panel panel)
{
    var cameras = new List<string> { "Follow", "Free", "Fixed" };
    var camera = panel.AddListBox("Camera", cameras, 0, i => UnityEngine.Debug.Log(cameras[i]));
    var stages = new List<string> { "Town", "Forest", "Lake" };
    var stage = panel.AddComboBox("Stage", stages, 1, i => UnityEngine.Debug.Log(stages[i]));

    var difficulty = panel.AddEnumListBox("Difficulty", Difficulty.Normal, ApplyDifficulty);
    var group = panel.AddGroup("Preview");
    group.AddEnumComboBox("Difficulty", Difficulty.Easy, value => UnityEngine.Debug.Log(value));

    stage.SelectedIndex = 2;                    // Lake を選択
    difficulty.SelectedValue = Difficulty.Hard; // ApplyDifficulty に Hard を渡す
    UnityEngine.Debug.Log(camera.SelectedText);
}

private void ApplyDifficulty(Difficulty value) => UnityEngine.Debug.Log(value);
```

- 文字列の候補では `Selection<int>` を返します。コールバックと `SelectedValue` は 0 始まりのインデックスです。初期位置を省略すると先頭が選択されます。候補は `IReadOnlyList<string>` で受け取り、追加時にコピーします。元のリストを後から変更しても表示内容は変わりません。
- enum では `Selection<TEnum>` を返します。`SelectedValue` とコールバックは enum 型です。値が飛び飛びでも使えます。同じ値の別名は一つにまとめます。`[Flags]` も定義済みの値から一つだけ選びます。
- どちらも `SelectedIndex` で位置、`SelectedText` で表示名を取得できます。`SelectedIndex` または `SelectedValue` をコードから変更した場合も、値が変わったときだけ `OnValueChanged` を1回通知します。初期化時と再選択時には通知しません。
- 候補が空、候補名が空白、位置が範囲外、enum 値が未定義の場合は引数例外になります。
- 上下でフォーカスを移動し、決定またはクリック・タップで選びます。どちらも選択して閉じてから通知するので、コールバック内で確認ダイアログを開けます。キャンセル、背景のクリック、パネルの終了時には値を保ちます。

## カラーピッカー

パネルと折り畳みグループに `AddColorPicker` で追加できます。次の例では、変更対象の `SpriteRenderer` を `spriteRenderer` に指定し、確定した色をスプライトに反映します。

```csharp
var tint = panel.AddColorPicker("Tint", spriteRenderer.color, color => spriteRenderer.color = color);
```

色見本を押すと、左に元の色、右に編集中の色が並びます。市松模様は透け具合を示します。

- **H** で色相を選び、色の面をドラッグして横方向に彩度、縦方向に明度を調整します。**A** で透明度を変更できます（0% で完全に透明、100% で不透明）。
- キーボードやゲームパッドでは上下で項目を移動し、左右で **H**（色相）、**S**（彩度）、**V**（明度）、**A**（アルファ）を調整します。
- カラーコードは `#RRGGBB` で編集中のアルファを維持し、`#RRGGBBAA` でアルファも指定します。先頭の `#` は省略できます。形式が正しくない場合は確定できません。

**OK** または入力欄で Enter を押すと確定します。**Cancel** または Esc で変更を破棄できます。編集途中の色は `tint.Value` に反映されません。

`tint.Value` にコードから代入することもできます。RGBA の各成分は 0～1 に制限されます。確定または代入で値が変わったときだけ、登録したコールバックと `OnValueChanged` の購読者に通知します。

## ポップアップ

`ShowAlert` と `ShowConfirm` は表示できたときに `true` を返します。メニューを閉じているときや `DebugMenuSystem.IsPopupOpen` が `true` のときは、表示を変えずに `false` を返します。予約や自動再表示はしません。

```csharp
panel.AddButton("Reset", _ =>
{
    DebugMenuSystem.ShowConfirm("Reset speed?", "Return to normal speed?",
        onConfirm: () =>
        {
            UnityEngine.Time.timeScale = 1f;
            DebugMenuSystem.ShowAlert("Done", "Normal speed restored.");
        },
        onCancel: () => UnityEngine.Debug.Log("Cancelled"),
        confirmText: "Reset", cancelText: "Cancel");
});
```

- アラートの `onOk` は決定時だけ実行します。ボタン名は `okText` で変更できます。
- 確認ダイアログを開くと、最初はキャンセルが選択されています。決定時は `onConfirm`、キャンセルボタン・Esc・ナビゲーションのキャンセル時は `onCancel` を実行します。背景を押しても決定しません。
- ポップアップを閉じてからコールバックを実行するため、次のダイアログをその中から表示できます。メニュー全体を閉じたりバーを差し替えたりした場合はコールバックを実行しません。
- 表示中は背後のデバッグメニューを操作できません。ゲーム側の入力は自動停止しません。

### 数値入力

スライダー横の数値を押すと、`AddValue` に渡したラベルがタイトルに表示されます。ラベルが空の場合は `Value` と表示します。

`OK` または Enter で確定します。数値として解釈できない文字列、NaN、無限大はその場で修正できます。範囲外の数値や整数の丸めにはスライダーと同じ処理を使います。`Cancel`、Esc、背景のクリックで変更を破棄します。フォーカスが外れただけでは確定しません。

## パネルの幅

- 自動調整では 240px を最小幅として、表示中の項目に合わせて広がります。絞り込みやグループの開閉で長い項目が隠れると、残った項目に合わせて縮みます。
- スクロールバーの外側にある右端の縦線を左右にドラッグすると、200px から画面幅までの範囲で調整できます。幅は同じ `Panel` を開き直しても維持されます。子パネルの幅は独立しています。
- 右端をダブルクリックまたはダブルタップすると、自動調整に戻ります。
- どちらの状態でも画面より広くなりません。画面を一時的に狭くした場合、元の画面サイズに戻すと手動で指定した幅に戻ります。

## メニューアイテムフィルター

パネルのタイトル直下にある **Filter items...** に検索語を入力します。一覧をスクロールしても入力欄は動きません。

- 項目名の一部を入力すると、その場で絞り込みます。英字の大文字・小文字と検索語の前後の空白は無視します。選択中の値やコンボボックスの候補は検索対象外です。
- 検索中にコードからラベルやチェックボックス、ボタン、スライダーの項目名を変更すると、同じ検索語で結果が更新されます。
- 閉じたグループの中に一致する項目があれば、その項目までグループが開きます。グループ名が一致すると中の項目をまとめて表示します。解除すると検索前の開閉状態に戻ります。
- 子パネルは開くボタンの名前で検索します。子パネルの中身は子パネルで検索してください。同じパネルに戻ると前の検索語が残っています。
- パネル内にフォーカスがあるときは **Ctrl+F**（macOS は **⌘F**）で入力欄に移れます。操作モードでは最初の項目から上に移動しても入力欄に戻れます。
- 検索語を消すか、キャンセル操作で絞り込みを解除します。入力欄を非表示にするときは `panel.FilterEnabled = false;` を指定します。絞り込みも解除されます。

## 画面の切り替え

**コンテンツメニュー** は、ゲームの画面ごとにメニューを切り替えたいときに使います。たとえば、ホーム画面では所持品、バトル画面では敵の操作を画面上部に表示できます。同じ Unity シーン内でも、画面を切り替えるときにゲーム側から `SetContentMenu` を呼ぶと、上部のメニューが入れ替わります。

どの画面でも使う操作は **グローバルメニュー** に登録します。デバッグメニューを開いている間は画面下部に常駐し、`SetContentMenu` を呼んでも変わりません。

```csharp
var home = new MenuBar();
home.AddPanel(new Panel("Inventory"));
DebugMenuSystem.SetContentMenu(home);

// バトル画面に入ったとき
var battle = new MenuBar();
battle.AddPanel(new Panel("Enemies"));
DebugMenuSystem.SetContentMenu(battle);

// バトル画面を閉じるとき
DebugMenuSystem.ClearContentMenu(battle);
```

`ClearContentMenu(battle)` は、現在の上部メニューが `battle` の場合だけ解除します。先に次の画面がメニューを登録していても、そのメニューは残ります。現在の上部メニューを無条件に外す場合は `ClearContentMenu()` を使います。

| どうしたいとき | 操作 |
| --- | --- |
| 全画面共通の操作を下部に登録する | 上部とは別の `MenuBar` を作り、`DebugMenuSystem.SetGlobalMenu(menu)` を呼びます。 |
| 上部バーを一時的に隠す | `DebugMenuSystem.SetContentMenuVisible(false)` を呼びます。項目が空のときも上部バーは表示されません。 |
| 下部の追加項目を一時的に隠す | `DebugMenuSystem.SetGlobalMenuVisible(false)` を呼びます。下部バーと左下の **×** は残ります。 |
| 隠した項目を再表示する | 同じメソッドに `true` を渡します。メニューの再登録は不要です。 |
| 下部の登録を解除する | `DebugMenuSystem.ClearGlobalMenu()` で空のグローバルメニューに戻します。 |
| 両方のバーを閉じる | `DebugMenuSystem.Close()` を呼びます。 |

登録中のメニューは `DebugMenuSystem.GlobalMenu` と `DebugMenuSystem.ContentMenu` で取得できます。初期化前や無効時はどちらも `null` です。初期化後、上部が未登録なら `ContentMenu` は `null` です。

項目が収まらないときは、マウスや指で各バーを左右にドラッグします。上下は独立して動き、左下の **×** は固定です。スクロールバーは表示されません。ドラッグしたボタンは実行されません。キーボードやゲームパッドではフォーカスに合わせて自動でスクロールします。

## Unity のシーンを切り替える

起動時に一度だけ共通操作を登録し、各シーンではそのシーンに必要な項目だけを登録します。以下は、今アクティブなシーン名をいつでも確認できるようにする例です。

1. 次のコードを `GlobalTools.cs` として保存します。この例では `DebugMenuSystem` を自動生成するので、シーンへの配置は不要です。
2. 最初のシーンの GameObject に `GlobalTools` を追加します。遷移先のシーンに同じスクリプトを追加する必要はありません。
3. 再生して下部の **Scene** を押します。別のシーンに移ってからもう一度押すと、その時点のアクティブシーン名が表示されます。

```csharp
using ggw.DebugMenu;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GlobalTools : MonoBehaviour
{
    private void Start()
    {
        if (!DebugMenuSystem.IsEnabled) return;

        var global = new MenuBar();
        global.AddButton("Scene", _ =>
            DebugMenuSystem.ShowAlert("Active scene", SceneManager.GetActiveScene().name));
        DebugMenuSystem.SetGlobalMenu(global);
    }
}
```

シーンに `DebugMenuSystem` がない場合、初回登録時に表示用の GameObject が自動生成され、`DontDestroyOnLoad` で維持されます。上の例では、ボタンを押したときにシーン名を取得するので、起動時の GameObject が破棄された後も使えます。

**シーン内の敵やカメラを操作したいとき**は、[ToolsMenu の例](../README.md#自分のシーンに追加する) のように各画面の `OnEnable` で上部メニューを登録し、`OnDisable` で `ClearContentMenu(_menu)` を呼びます。表示用の GameObject が残る場合、上部の登録も差し替えや解除まで残ります。グローバルメニューのコールバックに、破棄されるオブジェクトの参照を保持しないでください。

**シーンに自分で配置した場合**は、その `DebugMenuSystem` を使います。シーンのアンロードで破棄されると、有効な環境では下部メニューを新しい表示先に登録し直します。上部メニューは遷移先で登録してください。シーンを切り替えても自分で配置したオブジェクト自体を残すには、専用のルート GameObject に置き、起動時に `DontDestroyOnLoad(gameObject)` を呼びます。遷移先に重複して配置しないでください。

`UIDocument` と `PanelSettings` を指定しなければ自動で用意されます。既存の `PanelSettings` を使う場合は、`DebugMenuSystem` の **Style Sheet** にパッケージの `Runtime/DebugMenu.uss` を指定します。

## 呼び出し設定

**Tools → Debug Menu → Settings** で「プロジェクト設定を作成」を押すと、`Assets/Resources/ggw/DebugMenu/DebugMenuSetting.asset` が作成されます。設定は自動保存されます。再生を停止して編集し、次の起動時に確認してください。

| 設定 | 新規作成時の値 | 用途 |
| --- | --- | --- |
| 起動時に隠す | オン | オフならメニュー登録時から表示 |
| 呼び出し操作 | TripleTap | TripleTap、DoubleTap、LongPress、Disabled から選択 |
| 画面の位置と範囲 | TopLeft、64 | 四隅から選んだ正方形の一辺を UI Toolkit の座標単位で指定 |
| タップ間隔 | 0.4 秒 | 前のタップを離してから次に押すまでの上限。1回のタップの長さにも適用 |
| 長押し時間 | 0.6 秒 | LongPress のときだけ使用 |
| モバイル端末のみ | オフ | オンにすると Editor を含む非モバイル環境では画面操作を無効化 |
| フォントサイズ | 12 px（標準） | メニューの基本文字サイズを 10、12、14、16、18、20 px から選択 |
| カーソル画像 | 未設定 | 折り畳みグループの見出しにマウスを合わせたときのカーソル画像 |
| ホットスポット | (0, 0) | カーソル画像の左上を基準に、クリック位置をピクセル単位で指定 |

非表示中は指定した範囲だけがポインター入力を受け取ります。背後の UI と重ならない位置を選んでください。ゲーム側の Input System アクションは自動停止しないため、同じタップに反応する操作がある場合はゲーム側で調整してください。マウスの左ボタンでも操作できます。Disabled の場合や画面操作を使わない環境ではゲーム側から開いてください。

有効範囲以外は、シーンの `DebugMenuSystem` の Setting に割り当てた個別のアセットが優先されます。有効な環境でどちらもない場合は登録直後から表示され、閉じた後は左上のトリプルタップで開きます。

## コードで開閉する

メニュー全体を開いている間は、常に下部バーと左下の「×」ボタンが表示されます。押すと `DebugMenuSystem.Close()` が呼ばれ、メニュー全体が閉じます。パネル右上の丸い「×」は、開いているパネルだけを閉じます。ポップアップの操作中は無効です。画面操作による呼び出しを無効にしている場合は、再表示用のショートカットなどから `Open()` または `BeginNavigation()` を呼んでください。

```csharp
// ゲーム側のショートカットなどから開閉
DebugMenuSystem.Toggle();
```

- `Open()` で開き、`Close()` で閉じます。`IsOpen` は全体の表示状態です。初期化前に `Close()` を呼ぶと非表示で開始します。
- 全体を閉じると開いていたパネルと数値入力欄を閉じ、バーの登録と個別の表示設定は保持します。非表示中もコンテンツを差し替えられます。
- 明示的な開閉やジェスチャーで状態が変わると `OnOpened` または `OnClosed` が発生します。ゲーム入力の制御は利用側で行い、不要になったイベント購読は解除してください。
- `DebugMenuSystem.ConfigureTrigger(TriggerGesture.DoubleTap, TriggerCorner.BottomRight)` で呼び出し操作と位置を実行時に変更できます。第3引数の `mobileOnly` は省略時に `false` です。アセットの内容は変更しません。

## キーボードとゲームパッド

パッケージ本体は UI Toolkit のナビゲーションイベントを受け取ります。呼び出しキーはゲーム側で割り当てます。

| 状態 | IsOpen | IsNavigating | 切り替え方法 |
| --- | --- | --- | --- |
| 非表示 | false | false | `Close()` |
| 表示してゲームを操作 | true | false | 非表示から `Open()` または画面操作。操作中なら `EndNavigation()` |
| メニューを操作 | true | true | `BeginNavigation()`。非表示なら開いてから操作を開始 |

- 表示だけのときはマウスやタップで操作できます。ゲームの移動・決定でバーやパネルの項目は実行されません。ポップアップは表示中にキーボードなどで操作できます。
- 操作開始時は開いているパネル、上部バー、下部バーの順で最初の操作項目にフォーカスします。どちらのバーにも操作できる項目がない場合は、左下の「×」にフォーカスします。
- バーでは左右で項目を選び、上下でもう一方のバーに移動します。下部ではグローバルメニューの先頭項目から左に移動すると「×」ボタンを選べます。パネルでは上下で項目を選び、スライダーでは左右で値を変更します。整数は1ずつ変化します。数値欄で決定すると直接入力できます。
- キャンセルするとポップアップを閉じます。パネルでは絞り込みを先に解除し、次のキャンセルで一つ前の階層に戻ります。バーだけの状態でキャンセルすると全体を閉じます。
- `EndNavigation()` はバーとパネルの表示を保ち、進行中のポップアップをコールバックなしで閉じます。操作状態の変化は `OnNavigationChanged(bool)` で通知します。

### Input System サンプル

Unity 6000.3.31f1 で `BuildTarget.ReservedCFE` のコンパイルエラーが出る場合は、Package Manager で Input System を 1.20.2 に更新してください。

1. Input System を導入して有効にし、UI の Navigate / Submit / Cancel が使えるようにします。
2. Package Manager で **DebugMenu → Samples → Input System → Import** を選び、メニューを登録しているシーン内の GameObject 一つに `DebugMenuInput` を追加します。Basic サンプルと組み合わせて試せます。
3. **F1** またはゲームパッドの **Select / View** で操作を開始し、同じキーをもう一度押すと全体を閉じます。移動・決定・キャンセルはプロジェクトの UI 入力設定に従います。
4. 必要に応じて Inspector の **Game Actions** に移動や攻撃などを指定します。開始時に有効だったアクションだけを停止し、終了時に再び有効にします。UI 操作用や呼び出し用のアクションは指定しないでください。

ゲーム側で Action Asset の複製を使用する場合は、実際にプレイヤーが使用しているアクションを `OnNavigationChanged` から制御してください。サンプルは Inspector で指定した参照先を操作します。

## ビルドごとの有効範囲

再生を停止し、**Tools → Debug Menu → Settings** の **有効範囲** を選びます。設定がなければ「プロジェクト設定を作成」を押します。

| 有効範囲 | Editor | Development Build | 製品ビルド |
| --- | --- | --- | --- |
| Editor のみ | 有効 | 無効 | 無効 |
| Editor・Development Build（標準） | 有効 | 有効 | 無効 |
| すべてのビルド | 有効 | 有効 | 有効 |
| 完全無効 | 無効 | 無効 | 無効 |

- 設定アセットがない場合は標準設定を使います。製品ビルドでも使う場合は、明示的に「すべてのビルド」を選んでください。
- 初期化時にプロジェクトとシーンの両方に設定がある場合は、両方で許可した環境でのみ有効です。シーンにだけ設定がある場合はその設定を使います。
- 無効時はメニュー用のオブジェクトや入力領域を作成せず、バーやパネルの登録、開閉、操作モードの開始を無視します。`ShowAlert` と `ShowConfirm` は `false` を返し、コールバックを実行しません。`Setting` は `null` です。
- 「起動時に隠す」は、有効なメニューを閉じた状態で起動する設定です。無効な環境では `Open()` や画面操作でも表示できません。

`DebugMenuSystem.IsEnabled` でメニューが有効かどうかを確認できます。ゲーム側のメニュー項目やショートカットを作る前に判定してください。

```csharp
if (!DebugMenuSystem.IsEnabled) return;
var menu = new MenuBar();
menu.AddButton("Log", _ => UnityEngine.Debug.Log("Debug"));
DebugMenuSystem.SetContentMenu(menu);
```

有効範囲は実行時の動作を制御します。パッケージのコードやリソース自体はビルドから除外しません。ゲーム側のデバッグ専用コードを製品ビルドに含めたくない場合は、プロジェクト側でもコンパイル対象を分けてください。

## 配色とフォーカス表示

上下のバーとパネル内の操作項目では、フォーカス中の項目に緑の枠が付きます。ポインターが重なったときや押している間は背景色だけが切り替わり、枠は残ります。

標準の配色とサイズは `Runtime/Styles/Variables.uss` にあります。プロジェクトごとに変更する場合は、独自の USS を `DebugMenu.uss` の後に読み込み、必要な変数だけ上書きします。下部バーの高さと左下の「×」ボタンの操作領域は `--debug-menu-global-bar-height`（基本文字サイズが 12px のときは 36px）で変更できます。

```css
.debug-menu-root {
    --debug-menu-focus-ring: #92d8ff;
    --debug-menu-focus-background: #193f59;
    --debug-menu-hover-background: #28495c;
    --debug-menu-pressed-background: #13577c;
}
```

## フォントサイズ

再生を停止して **Tools → Debug Menu → Settings → フォントサイズ** で選択します。設定アセットを直接編集する場合は Inspector の **Font Size Preset** に同じ選択肢があります。次の初期化時から上下のバー、パネル、検索欄、ポップアップに反映されます。見出しと数値入力は本文より大きく表示し、操作項目の高さや数値の表示幅も合わせて調整します。

標準は **12 px** です。

## フォントの指定

メニューとパネルに項目を追加してバーを登録した後、OS のフォント名とスタイルを優先順に指定できます。

```csharp
DebugMenuSystem.TrySetSystemFont(
    ("Meiryo", "Regular"),
    ("Yu Gothic", "Medium"),
    ("Noto Sans CJK JP", "Regular"));
```

登録済みの文字をすべて読み込めた最初の候補をメニュー全体に適用します。候補が使えない場合は現在の表示設定を保ち、`false` を返します。メニューが生成したフォントと関連リソースは、フォントの切り替え時や `DebugMenuSystem` の破棄時に解放します。

フォントを指定しない場合はテーマの設定を引き継ぎます。

プロジェクトで用意した `UnityEngine.TextCore.Text.FontAsset` は `DebugMenuSystem.SetFont(fontAsset)` で指定できます。渡したアセットはプロジェクト側で管理します。`DebugMenuSystem.SetFont(null)` でスタイルシートの指定に戻ります。
