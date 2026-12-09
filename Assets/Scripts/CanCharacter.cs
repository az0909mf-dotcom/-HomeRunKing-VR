using UnityEngine;

// ホームランキングVR: 缶キャラクターの待機・投球モーション（2026-12-09決定デザイン）
// 足なし・腕なし。缶は少し浮いて上下に揺れ、グローブの手と投げる手が横に浮く。
// 目はサングラス状ペイント（プリミティブの黒い帯で代用）、口なし。
// チーム別の缶の種類は後で決めるため、色は SceneBuilder 側の定数で差し替え可能。
public class CanCharacter : MonoBehaviour
{
    public Transform body;        // 缶＋キャップ＋サングラスをまとめたグループ
    public Transform gloveHand;   // グローブの手（浮遊）
    public Transform throwHand;   // 投げる手（浮遊）
    public Pitcher pitcher;       // 投球タイミング参照（任意）

    Vector3 bodyBase, gloveBase, throwBase;

    void Start()
    {
        if (body != null) bodyBase = body.localPosition;
        if (gloveHand != null) gloveBase = gloveHand.localPosition;
        if (throwHand != null) throwBase = throwHand.localPosition;
    }

    void Update()
    {
        float t = Time.time;

        // 缶本体: ゆっくり上下に浮遊＋わずかな傾き
        if (body != null)
        {
            body.localPosition = bodyBase + Vector3.up * (Mathf.Sin(t * 1.6f) * 0.05f);
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.1f) * 2f);
        }

        // グローブの手: 本体と逆位相でふわふわ
        if (gloveHand != null)
            gloveHand.localPosition = gloveBase + Vector3.up * (Mathf.Sin(t * 1.6f + Mathf.PI) * 0.04f);

        // 投げる手: 普段は浮遊、投球の0.8秒前から後ろへ引いて振り下ろす予備動作
        if (throwHand != null)
        {
            Vector3 pos = throwBase + Vector3.up * (Mathf.Sin(t * 1.6f + 1f) * 0.04f);
            if (pitcher != null)
            {
                float until = pitcher.TimeUntilThrow;
                if (until < 0.8f)
                {
                    // 0.8秒前→0.25秒前で引き、0.25秒前→投球で前へ
                    float wind = until > 0.25f
                        ? Mathf.InverseLerp(0.8f, 0.25f, until)
                        : Mathf.InverseLerp(0.25f, 0f, until) * -1.6f + 1f;
                    pos += new Vector3(0f, wind * 0.35f, wind * 0.3f);
                }
            }
            throwHand.localPosition = pos;
        }
    }
}
