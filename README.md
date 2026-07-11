# Yukaze Ranch: Before Sunset

Blenderで制作したローポリ牧場をUnity 6へ取り込み、短編WebGLゲームとして再構成したプロジェクトです。

![Desktop gameplay](Screenshots/desktop-final.png)

モバイルでは縦画面用HUDとタッチ操作に切り替わります。

![Mobile gameplay](Screenshots/mobile-final.png)

## Game Loop

日暮れまでの3分間に、牧場の仕事を終えて小屋へ帰ります。

- 3つの干し草を集めて牛のムギに与える
- 壊れた牧場の柵を直す
- 風車ポンプで水桶を満たす
- 小屋の扉を開け、実際に室内へ入る

## Controls

- `WASD`: 移動
- `Shift`: 走る
- 右マウスドラッグ: カメラ
- `E`: 調べる、長押しで作業
- `R`: リトライ
- モバイル: 画面上の移動パッド、アクション、走るボタン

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
