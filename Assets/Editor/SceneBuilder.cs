using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// ホームランキングVR Phase 1: シーンを自動で組み立てるエディタ拡張
// メニュー「HomeRunKing > Build Phase 1 Scene」を押すと、
// 球場・ボール・バット・ピッチャー・結果表示まで全部入ったシーンができて保存されます。
// XR Origin だけは、パッケージ側のメニューから手で追加してください（README参照）。
public static class SceneBuilder
{
    [MenuItem("HomeRunKing/Build Phase 1 Scene")]
    public static void Build()
    {
        if (!EditorUtility.DisplayDialog("Phase 1 シーン作成",
            "新しいシーンを作成して Phase 1 の球場を組み立てます。\n今開いているシーンの未保存の変更は失われます。よろしいですか？",
            "作成する", "やめる"))
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ライト
        var lightObj = new GameObject("Directional Light");
        var light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // 地面
        MakePrimitive(PrimitiveType.Plane, "Ground", new Vector3(0f, 0f, 40f),
            new Vector3(20f, 1f, 20f), new Color(0.25f, 0.55f, 0.3f));
        // ホームベース
        MakePrimitive(PrimitiveType.Cube, "HomeBase", new Vector3(0f, 0.02f, 0f),
            new Vector3(0.45f, 0.04f, 0.45f), Color.white);
        // マウンド
        MakePrimitive(PrimitiveType.Cylinder, "Mound", new Vector3(0f, 0.1f, 18.44f),
            new Vector3(3f, 0.2f, 3f), new Color(0.76f, 0.6f, 0.42f));
        // フェンス（80m）
        MakePrimitive(PrimitiveType.Cube, "Fence", new Vector3(0f, 2f, 80f),
            new Vector3(60f, 4f, 0.5f), new Color(0.1f, 0.35f, 0.2f));
        // 距離の目安ライン（25m / 45m / 65m）
        MakeLine("Line25m", 25f);
        MakeLine("Line45m", 45f);
        MakeLine("Line65m", 65f);
        // ストライクゾーン枠（半透明）
        var zone = MakePrimitive(PrimitiveType.Cube, "StrikeZone", new Vector3(0f, 1.0f, 0.3f),
            new Vector3(0.9f, 1.0f, 0.02f), new Color(1f, 0.9f, 0.2f, 0.25f));
        SetTransparent(zone.GetComponent<Renderer>().material);

        BuildStadiumDecor();

        // 結果表示マネージャー
        var managerObj = new GameObject("Phase1Manager");
        var manager = managerObj.AddComponent<Phase1Manager>();

        // 結果表示Canvas（打席から見える向き）
        var canvasObj = new GameObject("ResultCanvas");
        canvasObj.transform.position = new Vector3(0f, 2.4f, 8f);
        canvasObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        canvasObj.transform.localScale = Vector3.one * 0.01f;
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 220f);
        var bg = new GameObject("Background");
        bg.transform.SetParent(canvasObj.transform, false);
        var bgImage = bg.AddComponent<Image>();
        bgImage.color = new Color(0f, 0f, 0f, 0.55f);
        bg.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 220f);
        var textObj = new GameObject("ResultText");
        textObj.transform.SetParent(canvasObj.transform, false);
        var text = textObj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = 52;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = "ホームランキングVR Phase 1";
        textObj.GetComponent<RectTransform>().sizeDelta = new Vector2(880f, 200f);
        manager.resultText = text;

        // ボールのプレハブ
        GameObject ballPrefab = MakeBallPrefab();

        // ピッチャー（自動投球）
        var pitcherObj = new GameObject("Pitcher");
        pitcherObj.transform.position = new Vector3(0f, 1.6f, 18.44f);
        var pitcher = pitcherObj.AddComponent<Pitcher>();
        pitcher.ballPrefab = ballPrefab;
        pitcher.manager = manager;
        pitcher.ballSpeed = 20f; // 最初は当てやすいよう約72km/h
        BuildCanPitcher(pitcherObj, pitcher);

        // バット（右コントローラー追従）
        var batObj = MakePrimitive(PrimitiveType.Cylinder, "Bat", new Vector3(0.4f, 1.2f, 0f),
            new Vector3(0.07f, 0.45f, 0.07f), new Color(0.85f, 0.7f, 0.45f));
        Object.DestroyImmediate(batObj.GetComponent<CapsuleCollider>());
        var batCollider = batObj.AddComponent<CapsuleCollider>();
        batCollider.isTrigger = true;
        batCollider.radius = 0.6f;   // 見た目より太め＝当てやすく（Scale換算で約4cm）
        batCollider.height = 2.2f;
        var tip = new GameObject("BatTip");
        tip.transform.SetParent(batObj.transform, false);
        tip.transform.localPosition = new Vector3(0f, 1f, 0f); // Cylinderの上端
        var bat = batObj.AddComponent<Bat>();
        bat.batTip = tip.transform;
        bat.manager = manager;
        // xrOrigin は実行時に "XR Origin" を自動で探す

        // シーンを保存
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Phase1.unity");
        EditorUtility.DisplayDialog("完了",
            "Phase 1 シーンを作成して Assets/Scenes/Phase1.unity に保存しました。\n\n" +
            "残りの作業は2つです。\n" +
            "1. Hierarchy右クリック > XR > XR Origin (VR) を追加し、位置を (0, 0, -0.5) にする\n" +
            "2. Quest 3をLink接続して再生ボタンを押す",
            "OK");
    }

    // 缶キャラクター投手（2026-12-09決定）: 足なし・腕なし・手は浮遊・目はサングラス状ペイント・口なし。
    // チーム別の缶の種類は未決定のため、色はここで差し替える（実在ブランドのロゴ・名称は使わない）。
    static void BuildCanPitcher(GameObject pitcherObj, Pitcher pitcher)
    {
        Color canColor = new Color(0.8f, 0.12f, 0.15f);   // 缶の色（チームで差し替え）
        Color capColor = new Color(0.1f, 0.2f, 0.55f);    // キャップの色

        var body = new GameObject("CanBody");
        body.transform.SetParent(pitcherObj.transform, false);

        // 缶本体（円柱）＋白い帯＋銀の上蓋
        MakePart(PrimitiveType.Cylinder, "Can", body.transform,
            new Vector3(0f, -0.1f, 0f), new Vector3(0.55f, 0.55f, 0.55f), canColor);
        MakePart(PrimitiveType.Cylinder, "CanStripe", body.transform,
            new Vector3(0f, -0.25f, 0f), new Vector3(0.56f, 0.12f, 0.56f), Color.white);
        MakePart(PrimitiveType.Cylinder, "CanTop", body.transform,
            new Vector3(0f, 0.47f, 0f), new Vector3(0.46f, 0.03f, 0.46f),
            new Color(0.75f, 0.78f, 0.82f));

        // サングラス状ペイント（打者側＝-Z面の黒い帯。口はなし）
        MakePart(PrimitiveType.Cube, "Sunglasses", body.transform,
            new Vector3(0f, 0.18f, -0.26f), new Vector3(0.42f, 0.11f, 0.06f),
            new Color(0.05f, 0.05f, 0.08f));

        // キャップ（潰した球＋つば）
        MakePart(PrimitiveType.Sphere, "Cap", body.transform,
            new Vector3(0f, 0.52f, 0f), new Vector3(0.58f, 0.28f, 0.58f), capColor);
        MakePart(PrimitiveType.Cube, "CapBrim", body.transform,
            new Vector3(0f, 0.46f, -0.38f), new Vector3(0.4f, 0.04f, 0.28f), capColor);

        // 浮いた手: 左＝グローブ（茶色の球）、右＝投げる手（肌色の球）。腕・足は付けない
        var glove = MakePart(PrimitiveType.Sphere, "GloveHand", pitcherObj.transform,
            new Vector3(-0.55f, 0f, -0.15f), new Vector3(0.34f, 0.38f, 0.2f),
            new Color(0.45f, 0.28f, 0.15f));
        var hand = MakePart(PrimitiveType.Sphere, "ThrowHand", pitcherObj.transform,
            new Vector3(0.55f, 0f, -0.1f), new Vector3(0.2f, 0.2f, 0.2f),
            new Color(0.95f, 0.8f, 0.65f));

        var can = pitcherObj.AddComponent<CanCharacter>();
        can.body = body.transform;
        can.gloveHand = glove.transform;
        can.throwHand = hand.transform;
        can.pitcher = pitcher;
    }

    static GameObject MakePart(PrimitiveType type, string name, Transform parent,
        Vector3 localPos, Vector3 scale, Color color)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().material.color = color;
        Object.DestroyImmediate(obj.GetComponent<Collider>()); // 見た目だけ。球とぶつからない
        return obj;
    }

    // 球場らしい見た目の飾り（Phase 1はプリミティブ形状＋単色マテリアルの組み合わせ）
    static void BuildStadiumDecor()
    {
        // 空と霧
        RenderSettings.ambientLight = new Color(0.55f, 0.65f, 0.8f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.75f, 0.85f, 0.95f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 220f;

        // 内野の土（ダイヤモンド型）
        var infield = MakePrimitive(PrimitiveType.Cube, "InfieldDirt", new Vector3(0f, 0.01f, 13f),
            new Vector3(19f, 0.02f, 19f), new Color(0.72f, 0.55f, 0.38f));
        infield.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
        // 芝の縞模様（外野）
        for (int i = 0; i < 5; i++)
        {
            Color stripe = i % 2 == 0 ? new Color(0.22f, 0.5f, 0.27f) : new Color(0.28f, 0.6f, 0.33f);
            MakePrimitive(PrimitiveType.Cube, "GrassStripe" + i, new Vector3(0f, 0.005f, 32f + i * 10f),
                new Vector3(90f, 0.01f, 10f), stripe);
        }
        // ファウルライン（左右45度）
        foreach (float side in new[] { -1f, 1f })
        {
            var line = MakePrimitive(PrimitiveType.Cube, side < 0 ? "FoulLineL" : "FoulLineR",
                new Vector3(side * 28f, 0.02f, 28f), new Vector3(0.25f, 0.02f, 80f), Color.white);
            line.transform.rotation = Quaternion.Euler(0f, side * 45f, 0f);
        }
        // 塁ベース
        MakePrimitive(PrimitiveType.Cube, "Base1", new Vector3(13f, 0.05f, 13f),
            new Vector3(0.4f, 0.1f, 0.4f), Color.white);
        MakePrimitive(PrimitiveType.Cube, "Base2", new Vector3(0f, 0.05f, 26f),
            new Vector3(0.4f, 0.1f, 0.4f), Color.white);
        MakePrimitive(PrimitiveType.Cube, "Base3", new Vector3(-13f, 0.05f, 13f),
            new Vector3(0.4f, 0.1f, 0.4f), Color.white);

        // 外野スタンド（段々の箱）
        for (int i = 0; i < 6; i++)
        {
            Color seat = i % 2 == 0 ? new Color(0.2f, 0.35f, 0.65f) : new Color(0.25f, 0.42f, 0.75f);
            MakePrimitive(PrimitiveType.Cube, "Stand" + i, new Vector3(0f, 2f + i * 1.6f, 86f + i * 3f),
                new Vector3(90f, 1.6f, 3f), seat);
        }
        // スコアボード
        MakePrimitive(PrimitiveType.Cube, "Scoreboard", new Vector3(0f, 16f, 104f),
            new Vector3(34f, 10f, 1f), new Color(0.08f, 0.1f, 0.16f));
        MakeText("ScoreboardText", "ホームランキングVR", new Vector3(0f, 17.5f, 103.4f), 2.2f, Color.yellow);
        MakeText("ScoreboardSub", "HOME RUN KING VR", new Vector3(0f, 14.5f, 103.4f), 1.4f, Color.white);
        // フェンスの距離表示
        MakeText("FenceText", "80m", new Vector3(0f, 2.4f, 79.6f), 1.6f, Color.yellow);

        // 照明塔
        foreach (float side in new[] { -1f, 1f })
        {
            MakePrimitive(PrimitiveType.Cylinder, "LightPole", new Vector3(side * 42f, 11f, 78f),
                new Vector3(0.6f, 11f, 0.6f), new Color(0.35f, 0.38f, 0.42f));
            MakePrimitive(PrimitiveType.Cube, "LightBank", new Vector3(side * 42f, 23f, 78f),
                new Vector3(7f, 3.5f, 0.6f), new Color(0.95f, 0.97f, 1f));
        }
        // 雲（平たい球）
        var cloudPositions = new[]
        {
            new Vector3(-35f, 42f, 120f), new Vector3(25f, 48f, 135f), new Vector3(55f, 38f, 110f)
        };
        foreach (Vector3 pos in cloudPositions)
        {
            MakePrimitive(PrimitiveType.Sphere, "Cloud", pos,
                new Vector3(22f, 4f, 8f), new Color(1f, 1f, 1f, 0.9f));
        }
    }

    static void MakeText(string name, string content, Vector3 pos, float size, Color color)
    {
        var obj = new GameObject(name);
        obj.transform.position = pos;
        obj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var text = obj.AddComponent<TextMesh>();
        text.text = content;
        text.fontSize = 64;
        text.characterSize = size * 0.1f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
    }

    static GameObject MakePrimitive(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.position = pos;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().material.color = color;
        return obj;
    }

    static void MakeLine(string name, float distance)
    {
        MakePrimitive(PrimitiveType.Cube, name, new Vector3(0f, 0.01f, distance),
            new Vector3(30f, 0.02f, 0.3f), Color.white);
    }

    static void SetTransparent(Material mat)
    {
        mat.SetFloat("_Mode", 3f); // Transparent
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.renderQueue = 3000;
    }

    static GameObject MakeBallPrefab()
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Ball";
        ball.transform.localScale = Vector3.one * 0.12f; // 実物より大きめ＝見やすく
        ball.GetComponent<Renderer>().material.color = Color.white;
        ball.GetComponent<SphereCollider>().isTrigger = true;
        var rb = ball.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        var line = ball.AddComponent<LineRenderer>();
        line.widthMultiplier = 0.02f;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = Color.cyan;
        line.endColor = Color.cyan;
        line.positionCount = 0;
        ball.AddComponent<Ball>();

        System.IO.Directory.CreateDirectory("Assets/Prefabs");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(ball, "Assets/Prefabs/Ball.prefab");
        Object.DestroyImmediate(ball);
        return prefab;
    }
}
