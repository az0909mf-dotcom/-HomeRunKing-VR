using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

// ホームランキングVR Phase 1: 右コントローラーに追従するバット
// スイング速度（バット先端の速度）で打球の威力が決まる
public class Bat : MonoBehaviour
{
    public Transform batTip;            // バット先端の空オブジェクト
    public Transform xrOrigin;          // XR Origin（コントローラー座標をワールド座標へ変換するため）
    public Phase1Manager manager;
    public float hitRadius = 0.15f;     // 当たり判定の太さ(m)。アシストの強さ。大きくすると当てやすい

    InputDevice rightHand;
    Vector3 prevTipPos;
    Vector3 prevBasePos;
    Vector3 tipVelocity;
    bool hasPrev;

    void Start()
    {
        if (xrOrigin == null)
        {
            GameObject origin = GameObject.Find("XR Origin");
            if (origin != null) xrOrigin = origin.transform;
        }
        var devices = new List<InputDevice>();
        InputDevices.GetDevicesAtXRNode(XRNode.RightHand, devices);
        if (devices.Count > 0) rightHand = devices[0];
        InputDevices.deviceConnected += d =>
        {
            if ((d.characteristics & InputDeviceCharacteristics.Right) != 0) rightHand = d;
        };
    }

    void Update()
    {
        if (!rightHand.isValid) return;
        // devicePosition / deviceRotation はXR Origin基準のローカル座標。
        // そのまま使うとXR Originの分だけバットが手からずれるので、ワールド座標へ変換する
        if (rightHand.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos))
            transform.position = xrOrigin != null ? xrOrigin.TransformPoint(pos) : pos;
        if (rightHand.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot))
            transform.rotation = xrOrigin != null ? xrOrigin.rotation * rot : rot;

        if (batTip == null) return;
        Vector3 tip = batTip.position;
        if (hasPrev && Time.deltaTime > 0f)
            tipVelocity = (tip - prevTipPos) / Time.deltaTime;

        // すり抜け防止：トリガー判定だけだと高速の球がバットを通り抜けることがあるため、
        // 「前フレーム→今フレームのバットの線分」と「球の移動線分」の最短距離でも判定する
        if (hasPrev)
        {
            for (int i = Ball.Active.Count - 1; i >= 0; i--)
            {
                Ball ball = Ball.Active[i];
                if (ball == null || ball.state != Ball.State.Pitch) continue;
                float dPrev = SegmentSegmentDistance(prevBasePos, prevTipPos,
                                                     ball.prevPosition, ball.transform.position);
                float dNow = SegmentSegmentDistance(transform.position, tip,
                                                    ball.prevPosition, ball.transform.position);
                if (Mathf.Min(dPrev, dNow) <= hitRadius) TryHit(ball);
            }
        }

        prevBasePos = transform.position;
        prevTipPos = tip;
        hasPrev = true;
    }

    void OnTriggerEnter(Collider other)
    {
        Ball ball = other.GetComponent<Ball>();
        if (ball != null) TryHit(ball);
    }

    void TryHit(Ball ball)
    {
        if (ball.state != Ball.State.Pitch) return;

        float swingSpeed = tipVelocity.magnitude;
        if (swingSpeed < 1.5f) return; // 触れただけでは打てない

        // 打球速度：スイング速度に比例（上限あり＝アシストモードの速度キャップ）
        float launchSpeed = Mathf.Clamp(12f + swingSpeed * 4f, 15f, 45f);

        // 方向：基本は前方(+Z)。バットの横・縦の動きで方向と角度が変わる
        Vector3 dir = new Vector3(
            Mathf.Clamp(tipVelocity.x * 0.12f, -0.7f, 0.7f),
            Mathf.Clamp(0.25f + tipVelocity.y * 0.10f, -0.2f, 0.9f),
            1f).normalized;

        ball.Hit(dir * launchSpeed);
        if (manager != null) manager.OnHit(swingSpeed, launchSpeed, ball.pitchType);
    }

    // 線分同士の最短距離（標準的な計算）
    static float SegmentSegmentDistance(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
    {
        Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
        float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r);
        float s, t;
        if (a <= Mathf.Epsilon && e <= Mathf.Epsilon) return r.magnitude;
        if (a <= Mathf.Epsilon)
        {
            s = 0f; t = Mathf.Clamp01(f / e);
        }
        else
        {
            float c = Vector3.Dot(d1, r);
            if (e <= Mathf.Epsilon)
            {
                t = 0f; s = Mathf.Clamp01(-c / a);
            }
            else
            {
                float b = Vector3.Dot(d1, d2), denom = a * e - b * b;
                s = denom > Mathf.Epsilon ? Mathf.Clamp01((b * f - c * e) / denom) : 0f;
                t = (b * s + f) / e;
                if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
            }
        }
        Vector3 c1 = p1 + d1 * s, c2 = p2 + d2 * t;
        return (c1 - c2).magnitude;
    }
}
