using System.Collections.Generic;
using UnityEngine;

// ホームランキングVR Phase 1: ボールの飛行（投球・打球）と弾道ライン、落下判定
public class Ball : MonoBehaviour
{
    public enum State { Pitch, Batted, Done }
    public State state = State.Pitch;
    public int pitchType;                 // 0:ストレート 1:カーブ 2:スライダー
    public Vector3 prevPosition;          // 前フレーム位置（すり抜け防止の判定用）
    public static readonly List<Ball> Active = new List<Ball>();

    void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    Vector3 velocity;
    Vector3 curveAccel;          // 変化球の横／縦加速度
    float lifeTime;
    readonly List<Vector3> trail = new List<Vector3>();
    LineRenderer line;
    Phase1Manager manager;
    float launchAngleDeg;

    const float Gravity = -9.8f;
    const float FenceDistance = 80f;   // フェンスまでの距離(m)

    public void InitPitch(Vector3 vel, Vector3 accel, Phase1Manager mgr, int type)
    {
        velocity = vel;
        curveAccel = accel;
        manager = mgr;
        pitchType = type;
        prevPosition = transform.position;
        state = State.Pitch;
        lifeTime = 0f;
        trail.Clear();
        line = GetComponent<LineRenderer>();
        if (line != null) line.positionCount = 0;
    }

    public void Hit(Vector3 launchVelocity)
    {
        if (state != State.Pitch) return;
        state = State.Batted;
        velocity = launchVelocity;
        lifeTime = 0f;
        float horizontal = new Vector2(velocity.x, velocity.z).magnitude;
        launchAngleDeg = Mathf.Atan2(velocity.y, horizontal) * Mathf.Rad2Deg;
        if (line != null) line.positionCount = 0;
    }

    void Update()
    {
        if (state == State.Done) return;
        lifeTime += Time.deltaTime;

        if (state == State.Pitch)
        {
            prevPosition = transform.position;
            velocity += curveAccel * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            trail.Add(transform.position);

            // ホームベース(z=0)を過ぎたら空振り／見送りとして弾道を表示
            if (transform.position.z < -1.2f)
            {
                state = State.Done;
                ShowTrail();
                if (manager != null) manager.OnPitchMissed(transform.position, pitchType);
                Destroy(gameObject, 2.5f);
            }
        }
        else if (state == State.Batted)
        {
            velocity.y += Gravity * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;

            if (transform.position.y <= 0.05f && velocity.y < 0f)
            {
                state = State.Done;
                Vector3 land = transform.position;
                land.y = 0.05f;
                transform.position = land;
                if (manager != null) manager.OnBallLanded(land, launchAngleDeg, FenceDistance);
                Destroy(gameObject, 3f);
            }
            if (lifeTime > 8f) Destroy(gameObject);
        }
    }

    void ShowTrail()
    {
        if (line == null) return;
        line.positionCount = trail.Count;
        line.SetPositions(trail.ToArray());
    }
}
