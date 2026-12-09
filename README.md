# ホームランキングVR Phase 1 Unity用データ

打席に立って飛んでくる球を打つ検証用のデータです。
スクリプト5本＋シーン自動作成ツールが入っています。

## 入れ方

1. Unity Hubで新規プロジェクトを作成する（3D、Unity 2022.3 LTS以降。名前は `HomeRunKingVR`）
2. このフォルダの `Assets` の中身（Scripts と Editor）を、プロジェクトの `Assets` フォルダにコピーする
3. Window > Package Manager で以下を入れる
   - XR Plugin Management
   - OpenXR Plugin
   - XR Interaction Toolkit
4. Edit > Project Settings > XR Plug-in Management で、PCとAndroidの両方で **OpenXR** にチェック。
   OpenXR設定の Interaction Profiles に **Oculus Touch Controller Profile** を追加
5. Unityのメニュー **HomeRunKing > Build Phase 1 Scene** を押す
   → 球場・ボール・バット・自動投球・結果表示まで入ったシーンができて保存されます
6. Hierarchy右クリック > XR > **XR Origin (VR)** を追加し、位置を (0, 0, -0.5) にする
7. Quest 3をLink接続して、再生ボタンを押す

## 遊び方（Phase 1）

- マウンドには缶キャラクターの投手（足なし・手は浮遊・サングラス状ペイント・口なし）が浮いていて、投げる前に手を引く予備動作をします
- 4秒おきにストレート／カーブ／スライダーがランダムに飛んできます（球種は結果のときに表示）
- 右コントローラーのバットで振って打ってください。強く振るほど遠くへ飛びます
- 落下地点で1〜5点。打ち上げるとフライでアウト、80m超えでホームラン5点
- 空振りすると弾道ラインが表示されます

## 調整

- 球速：Pitcherオブジェクトの `Ball Speed`（初期20 m/s＝約72km/h）
- 当てやすさ：Batオブジェクトの `Hit Radius`（大きくすると当てやすい）
- 投球間隔：Pitcherの `Pitch Interval`

## 注意

- このデータはUnity実機での検証がまだ済んでいません。エラーが出たら、Consoleの赤い文字をそのまま送ってください
- GitHub連携が済んだら、このプロジェクトをリポジトリに置いて、以降の修正はそちらでやり取りしましょう
