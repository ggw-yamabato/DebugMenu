# DebugMenu

ゲームの実行中に、ボタンで処理を呼び出したり、スライダーや一覧で設定を変えたりできます。標準では Editor と Development Build で使えます。製品ビルドで有効にするには [ビルドごとの有効範囲](Documentation~/index.md#ビルドごとの有効範囲) を変更します。

## サンプルを試す

### Basic でボタンを試す

1. Package Manager で **DebugMenu → Samples → Basic → Import** を選びます。
2. `Assets/Samples/DebugMenu/<バージョン>/Basic/Basic.unity` を開き、再生します。
3. 画面上部の **Tools** を開き、**Log message** を押すか **Show details** を切り替えると、Console に結果が表示されます。

設定アセットがなければ、メニューを登録した時点で表示されます。左下の **×** で閉じ、画面左上を素早く3回クリックまたはタップして開き直せます。

### Game Debug でゲームの状態を変える

Package Manager の **DebugMenu → Samples → Game Debug → Import** で取り込み、`Game Debug/GameDebug.unity` を開いて再生します。Input System や追加の素材は不要です。メニューを隠して起動する設定の場合は、呼び出し操作（標準は画面左上を素早く3回クリックまたはタップ）で開き、上部の **Player** を選びます。

画面下部の **Title**、**Field**、**Battle** で同じシーン内の画面を切り替えます。**Title** では上部のメニューが消えます。**Field** と **Battle** は **Player** パネルを共有するので、画面を切り替えても HP や装備はそのままです。

| 試すこと | 操作 |
| --- | --- |
| HP と無敵状態 | **Player → Take Damage** で HP を減らし、**Restore HP** で回復します。**Invincible** をオンにして同じ操作を試せます。 |
| 装備と色 | **Player → Equipment** で武器、盾、マントの色を変更します。 |
| 時刻と天候 | **Field → Environment** で **Time of Day** を動かし、**Weather** で **Rain** を選びます。 |
| 敵と難易度 | **Battle → Encounter** で **Enemy Type** を検索し、**Spawn Enemy** で最大4体まで追加します。**Difficulty** を選び、**Enemy Settings → Enemy Attack** で敵の数と難易度に応じたダメージを試します。 |
| 状態のリセット | 下部の **Reload** を押して確認すると、初期状態のフィールドに戻ります。 |

メニューの登録、画面の切り替え、終了時の解除は `GameDebug.cs` にまとまっています。

## 自分のシーンに追加する

以下を `ToolsMenu.cs` として保存し、メニューを使う画面の GameObject に追加します。独自のアセンブリ定義（`.asmdef`）を使う場合は、参照に `GGW.DebugMenu` を追加してください。

```csharp
using ggw.DebugMenu;
using UnityEngine;

public sealed class ToolsMenu : MonoBehaviour
{
    private MenuBar _menu;

    private void OnEnable()
    {
        if (!DebugMenuSystem.IsEnabled) return;

        _menu = new MenuBar();
        var panel = _menu.AddPanel(new Panel("Tools"));
        panel.AddButton("Log name", _ => Debug.Log(gameObject.name));
        panel.AddValue("Speed", 0f, 2f, Time.timeScale, speed => Time.timeScale = speed);
        DebugMenuSystem.SetContentMenu(_menu);
    }

    private void OnDisable()
    {
        if (_menu == null) return;
        DebugMenuSystem.ClearContentMenu(_menu);
        _menu = null;
    }
}
```

再生中に **Tools → Log name** を押すと、スクリプトを付けた GameObject の名前が Console に表示されます。**Speed** を動かすとゲームの進行速度が変わります。等速に戻すには数値欄を押して `1` を入力します。

## 上下のメニューを使い分ける

| 場所 | 用途 | 登録方法 |
| --- | --- | --- |
| 下部のグローバルメニュー | デバッグメニューを開いている間は常駐。どの画面でも使う操作を置きます。項目がなくても左下の **×** が残ります。 | `DebugMenuSystem.SetGlobalMenu(menu)` |
| 上部のコンテンツメニュー | ゲームの画面ごとにメニューを切り替えたいときに使います。未登録または空なら表示されません。 | `DebugMenuSystem.SetContentMenu(menu)` |

同じ Unity シーン内でも、ホーム画面からバトル画面に移るときなどに `SetContentMenu` で上部のメニューを差し替えられます。上下には別々の `MenuBar` を使います。項目が収まらないときはバーを左右にドラッグできます。

[画面ごとに操作を切り替える](Documentation~/index.md#画面の切り替え) ・ [Unity のシーンを切り替える](Documentation~/index.md#unity-のシーンを切り替える)

## 項目を追加する

上の例で `panel` を作成した後に、必要な項目を追加します。

| 操作 | コード例 |
| --- | --- |
| オン・オフを切り替える | `panel.AddCheckBox("Verbose", false, isOn => Debug.Log(isOn ? "Verbose on" : "Verbose off"));` |
| 候補から選ぶ | `panel.AddListBox("Quality", new[] { "Low", "High" }, 0, i => Debug.Log(i));` |
| 色を選ぶ | `panel.AddColorPicker("Tint", Color.white, c => Debug.Log(c));` |
| 項目を折り畳む | `panel.AddGroup("Details").AddLabel(Application.version);` |

[全項目の使い方とコード例](Documentation~/index.md#メニュー項目一覧) ・ [アラートと確認ダイアログ](Documentation~/index.md#ポップアップ)

## 表示と操作を変える

- **隠して起動する**　再生を停止し、**Tools → Debug Menu → Settings** で「プロジェクト設定を作成」を押します。「起動時に隠す」と [呼び出し操作](Documentation~/index.md#呼び出し設定) を設定します。
- **文字を大きくする**　同じ設定画面で [フォントサイズ](Documentation~/index.md#フォントサイズ) を 10〜20 px から選びます。
- **項目を探す**　パネル上部の [Filter items...](Documentation~/index.md#メニューアイテムフィルター) に名前の一部を入力します。[パネルの幅](Documentation~/index.md#パネルの幅) は右端をドラッグして調整できます。
- **F1 キーやゲームパッドで開く**　[Input System サンプル](Documentation~/index.md#input-system-サンプル) を使います。マウスやタッチだけで使う場合、Input System パッケージは不要です。

## ライセンス

[MIT License](LICENSE.md) © 2026 ggware
