using UnityEngine;

// ホームランキングVR Phase 1: 自動投球（ストレート／カーブ／スライダーをランダムに投げる）
// マウンド位置 (0, 1.6, 18.44) からホームベース (0, 1.0前後, 0) へ向けて投げる想定
public class Pitcher : MonoBehaviour
{
    public GameObject ballPrefab;
    public Phase1Manager manager;
    public float pitchInterval = 4f;    // 投球間隔(秒)
    public float ballSpeed = 25f;       // 球速 m/s（約90km/h）

    float timer = 1.5f;

    // 次の投球までの残り秒数（缶キャラの予備動作など、見た目側が参照する）
    public float TimeUntilThrow => timer;

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            Throw();
            timer = pitchInterval;
        }
    }

    void Throw()
    {
        if (ballPrefab == null) return;
        Vector3 start = transform.position;
        GameObject obj = Instantiate(ballPrefab, start, Quaternion.identity);
        Ball ball = obj.GetComponent<Ball>();
        if (ball == null) return;

        int type = Random.Range(0, 3); // 0:ストレート 1:カーブ 2:スライダー
        Vector3 accel = Vector3.zero;
        float speed = ballSpeed;
        if (type == 1) { accel = new Vector3(-3.5f, -6f, 0f); speed *= 0.78f; }   // カーブ：横＋縦に落ちる
        if (type == 2) { accel = new Vector3(-7f, -1.5f, 0f); speed *= 0.9f; }    // スライダー：横に鋭く

        // 狙うコース（ストライクゾーン付近をランダムに）
        Vector3 target = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.6f, 1.4f), 0f);
        float time = (start.z - target.z) / speed;
        Vector3 vel;
        vel.z = -speed;
        vel.x = (target.x - start.x - 0.5f * accel.x * time * time) / time;
        vel.y = (target.y - start.y - 0.5f * accel.y * time * time) / time;

        ball.InitPitch(vel, accel, manager, type);
        if (manager != null) manager.OnPitchThrown();
    }
}
