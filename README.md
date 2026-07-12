# Kazeakari Ranch

Blenderで制作したローポリ牧場をUnity 6へ取り込み、指で描く風によって羊と灯りを導く短編WebGLゲームとして再構成したプロジェクトです。

![Desktop gameplay](Screenshots/windlit-desktop-final.png)

モバイルでは縦画面用HUDとタッチ操作に切り替わります。

![Mobile gameplay](Screenshots/windlit-mobile-final-drag.png)

## Game Loop

日暮れまでに6つの灯りをつなぎ、6匹の羊を谷の門まで導きます。

- 画面をなぞり、地面に風の道を描く
- 風の精霊が通った灯りが順に点灯する
- 風を受けた羊が描いた道に沿って進む
- 右下の風ボタンで、次の目的地までワンタップ誘導する
- 短い間隔で成功をつなぎ、`WIND`コンボとスコアを伸ばす

## Controls

- `WASD`: 移動
- 画面ドラッグ: 風の道を描く
- `Space`: 次の灯り・門へ風をひと吹き
- `R`: リトライ
- モバイル: 左の移動パッド、画面ドラッグ、右の風ボタン

## Unity MCP Build

ローカルUnity MCPを通してシーン生成、検証、WebGLビルドを実行します。

```bash
/Users/ts/Othre/tokiwa-valley-unity-mcp/.venv/bin/python \
  Tools/unity_mcp_driver.py unity_setup_yukaze_ranch_game \
  '{"project_path":"/Users/ts/Othre/yukaze-ranch-webgame"}'

/Users/ts/Othre/tokiwa-valley-unity-mcp/.venv/bin/python \
  Tools/unity_mcp_driver.py unity_build_yukaze_ranch_webgl \
  '{"project_path":"/Users/ts/Othre/yukaze-ranch-webgame","build_path":"/Users/ts/Othre/yukaze-ranch-webgame/public"}'
```

Unity: `6000.4.3f1`, URP: `17.4.0`, target: WebGL.

## Third-Party Asset

The Japanese UI uses `Kosugi Maru`, distributed under the Apache License 2.0.
The license text is included at `Assets/Fonts/KOSUGI_LICENSE.txt`.
