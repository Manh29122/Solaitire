using System.Collections;
using UnityEngine;

/// Coroutine helpers cho card animation. Gắn vào CardView.
public static class CardAnimator
{
    public const float FlipDuration = 0.25f;   // tổng thời gian flip
    public const float MoveDuration = 0.15f;   // thời gian di chuyển sang pile khác

    /// Lật lá bài: scale X 1 → 0 → 1, đổi sprite ở giữa.
    /// onMidFlip được gọi khi scale = 0 (lúc đổi sprite).
    public static IEnumerator Flip(Transform tr, System.Action onMidFlip)
    {
        float half = FlipDuration * 0.5f;
        Vector3 start = tr.localScale;
        Vector3 flat  = new Vector3(0f, start.y, start.z);

        // Co lại
        float t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            float p = t / half;
            tr.localScale = Vector3.Lerp(start, flat, p);
            yield return null;
        }
        tr.localScale = flat;

        // Đổi sprite ở giữa
        onMidFlip?.Invoke();

        // Mở ra
        t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            float p = t / half;
            tr.localScale = Vector3.Lerp(flat, start, p);
            yield return null;
        }
        tr.localScale = start;
    }

    /// Di chuyển RectTransform từ vị trí hiện tại đến anchoredPosition mới (parent-relative).
    public static IEnumerator MoveAnchored(RectTransform rect, Vector2 targetAnchored)
    {
        Vector2 start = rect.anchoredPosition;
        float t = 0f;
        while (t < MoveDuration)
        {
            t += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, t / MoveDuration);
            rect.anchoredPosition = Vector2.Lerp(start, targetAnchored, p);
            yield return null;
        }
        rect.anchoredPosition = targetAnchored;
    }

    /// Bay từ điểm trên đường tròn ngoài màn hình về anchoredPosition target.
    public const float DealFlyDuration = 2;

    public static IEnumerator FlyFromCircle(RectTransform rect, Vector2 startAnchored, Vector2 targetAnchored)
    {
        Vector2 startScale = rect.localScale;
        rect.anchoredPosition = startAnchored;
        rect.localScale = startScale * 0.5f; // bắt đầu nhỏ
        float t = 0f;
        while (t < DealFlyDuration)
        {
            t += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, t / DealFlyDuration);
            rect.anchoredPosition = Vector2.Lerp(startAnchored, targetAnchored, p);
            rect.localScale = Vector3.Lerp(startScale * 0.5f, startScale, p);
            rect.Rotate(0, 0, 360f * Time.deltaTime); // xoay khi bay
            yield return null;
        }
        rect.anchoredPosition = targetAnchored;
        rect.localScale = startScale;
        rect.rotation = Quaternion.identity;
    }

    /// Snake wave: mỗi card trong list rung lên-xuống tuần tự (delay nhỏ giữa các card).
    public const float WaveAmplitude   = 8f;    // pixel
    public const float WaveDuration    = 0.18f; // thời gian rung 1 card
    public const float WaveDelayPerCard = 0.05f; // delay giữa các card

    public static IEnumerator SnakeWave(System.Collections.Generic.IList<RectTransform> cards)
    {
        // Spawn 1 coroutine cho mỗi card với delay tăng dần
        int n = cards.Count;
        var runners = new Coroutine[n];
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            // Mỗi card cần MonoBehaviour để StartCoroutine. Dùng card[0] là chủ.
            // Nhưng card[0] có thể null nếu list rỗng → đã guard.
        }

        // Đơn giản: chạy tuần tự delay-bump cho từng card, không cần MonoBehaviour rời
        float startTime = Time.time;
        var states = new (RectTransform rect, Vector2 origin, float t0)[n];
        for (int i = 0; i < n; i++)
            states[i] = (cards[i], cards[i].anchoredPosition, startTime + i * WaveDelayPerCard);

        float endTime = startTime + (n - 1) * WaveDelayPerCard + WaveDuration;
        while (Time.time < endTime)
        {
            float now = Time.time;
            foreach (var s in states)
            {
                float local = now - s.t0;
                float offset;
                if (local < 0f || local > WaveDuration) offset = 0f;
                else
                {
                    float p = local / WaveDuration;
                    // bump up rồi xuống (sin từ 0→π)
                    offset = Mathf.Sin(p * Mathf.PI) * WaveAmplitude;
                }
                s.rect.anchoredPosition = s.origin + new Vector2(0, offset);
            }
            yield return null;
        }
        // reset
        foreach (var s in states)
            s.rect.anchoredPosition = s.origin;
    }
}
