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
