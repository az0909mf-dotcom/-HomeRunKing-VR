using UnityEngine;
using UnityEngine.UI;

// ホームランキングVR Phase 1: 結果表示（落下ゾーンの点数、フライ判定、弾道表示の通知）
public class Phase1Manager : MonoBehaviour
{
    public Text resultText;   // ワールド空間のCanvas上のText
    int totalPoints;
    int pitchCount;

    static readonly string[] PitchNames = { "ストレート", "カーブ", "スライダー" };

    public void OnPitchThrown()
    {
        // 球種は投球中は伏せる（読み合いを壊さないため）。結果のときに明かす
        pitchCount++;
        Show(pitchCount + "球目（投球中）");
    }

    public void OnHit(float swingSpeed, float launchSpeed, int pitchType)
    {
        Show("打った！ " + PitchNames[pitchType] + "／スイング速度 " + swingSpeed.ToString("F1") + " m/s");
    }

    public void OnPitchMissed(Vector3 endPos, int pitchType)
    {
        Show("空振り／見送り（" + PitchNames[pitchType] + "）。弾道ラインを表示中");
    }

    public void OnBallLanded(Vector3 land, float angleDeg, float fenceDistance)
    {
        float dist = new Vector2(land.x, land.z).magnitude;
        bool fair = land.z > 0f && Mathf.Abs(land.x) < land.z; // 45度ライン内をフェアとする簡易判定

        if (!fair)
        {
            Show("ファウル（落下地点 " + dist.ToString("F0") + "m）");
            return;
        }
        if (dist >= fenceDistance)
        {
            totalPoints += 5;
            Show("ホームラン！ 5点（飛距離 " + dist.ToString("F0") + "m）合計 " + totalPoints + "点");
            return;
        }
        if (angleDeg >= 25f)
        {
            Show("フライでアウト（角度 " + angleDeg.ToString("F0") + "度、飛距離 " + dist.ToString("F0") + "m）");
            return;
        }

        int pts = dist < 25f ? 1 : dist < 45f ? 2 : dist < 65f ? 3 : 4;
        totalPoints += pts;
        Show(pts + "点！（飛距離 " + dist.ToString("F0") + "m、角度 " + angleDeg.ToString("F0") + "度）合計 " + totalPoints + "点");
    }

    void Show(string msg)
    {
        Debug.Log(msg);
        if (resultText != null) resultText.text = msg;
    }
}
