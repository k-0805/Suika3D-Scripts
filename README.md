# Suika3D-Scripts
Unity 3D落ちもの合体パズル「スイカ3D」の自作C#スクリプトです。
https://unityroom.com/games/suika3d
- **制作期間**：2026年9月〜11月（約3ヶ月）
- **使用環境**：Unity 6000.6.3f1 / C# / Blender
- **担当範囲**：個人制作（企画・プログラム・レベルデザイン・演出・3Dモデル制作）

## 主なスクリプトと役割

### フルーツの生成・合成関連（コア機能）
- `fruit.cs`：フルーツのレベル管理と同レベル衝突時の合成処理。`isMerging` フラグによる二重合成防止、中点への次段階Prefab生成、レベル別スコア加算・SE再生を実装
- `FruitQueueManager.cs`：重み付きランダム抽選と `Queue` による次出現フルーツの管理。さらに、物理・当たり判定を無効化したNEXT表示用3Dモデルを、UIアンカー座標とカメラに追従させて描画
- `fruitGenerator.cs`：フルーツの保持・投下・生成制御。抽選は `FruitQueueManager` に委譲し、`Coroutine` で生成遅延とクールタイムを管理して連続入力や干渉を防止
- `GenContllorer.cs`：フルーツ投下位置の移動制御。カメラの向きに合わせた前後移動と加減速に対応し、ボウル形状に合わせた円形範囲（中心オフセット付き）内への移動制限をローカル座標変換で実装
- `FruitDestroyZone.cs`：場外などのトリガー領域に進入したフルーツオブジェクトを破棄し、不要オブジェクトの残留を防止

### ゲーム進行・プレイ補助関連
- `GameManager.cs`：シングルトンによるゲームオーバー状態の一元管理。重複発火を防ぎつつ、ゲームオーバーSEの再生とリザルトUIの表示を制御
- `ScoreManager.cs`：シングルトンによるスコアの一元管理。スコア加算と `TextMeshProUGUI` への表示更新を担当
- `GameOverLine.cs`：`Dictionary<Collider, float>` を用いてライン内に滞留している各フルーツの滞在時間を個別に計測し、一定時間以上留まった場合にゲームオーバーを通知
- `DeadZone.cs`：場外などのトリガー領域へのフルーツ（`fruit` タグ）進入を検知し、`GameManager` にゲームオーバーを通知
- `DropPredictor.cs`：生成位置から真下への `Physics.Raycast`（`LayerMask` 指定）により落下地点を算出し、着弾予測マーカーの位置を更新
- `bowlboxcollidergenerator`：ボウルの形状に併せたコライダーの設定、生成用スクリプト。web版のbuildに合わせて作成
  
### カメラ・オーディオ関連
- `CameraRigRotate.cs`：キーボードおよびマウスドラッグによるカメラの上下左右回転制御。縦角度に応じたカメラ位置の自動補間（`InverseLerp` / `Lerp`）と視点リセット機能を搭載
- `AudioManager.cs`：シングルトンによるBGM・SEの一元管理。`Coroutine` を用いたBGMのクロスフェード切り替え・遅延再生・音量制御を実装
- `BGMVolumeSlider.cs`：UIスライダーによるBGM音量調整と、`PlayerPrefs` を用いた設定値の保存・復元
- `SEVolumeSlider.cs`：UIスライダーによるSE音量調整、`PlayerPrefs` を用いた設定値の保存・復元、および音量確認用のテストSE再生

### タイトル・UI・演出関連
- `TitleManager.cs`：同一シーン内でのタイトル〜ゲーム開始シーケンスを一元管理。`Coroutine` を連携させ、UIフェード・BGMクロスフェード・ボウルやNEXT表示のポップ出現・ジェネレーター降下・カメラ操作解禁、および遊び方パネルの開閉演出を制御
- `TitleFruitRain.cs`：タイトル待機中の背景演出。一定数のフルーツを維持しながらランダム位置・ランダム回転・トルク付きで降らせ続け、ゲーム開始時に生成を停止
- `TitleFruit.cs`：タイトル背景用フルーツの消滅演出。ゲーム開始時に `Vector3.Lerp` で滑らかに縮小してから破棄
- `ResultUI.cs`：ゲームオーバー時のリザルトパネル表示、`ScoreManager` からの最終スコア反映、および現シーン再読み込みによるリトライ処理
- `FloatingButton.cs`：`Mathf.Sin` を用いてUIボタンを上下に滑らかに浮遊させるアニメーション演出
