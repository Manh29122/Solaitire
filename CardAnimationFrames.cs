using UnityEngine;
using UnityEngine.UI;

/// Cycle các sprite frames để tạo hoạt ảnh (cho lá A/J/Q/K có nhiều frame).
/// Lookup theo (Suit, Rank) → mảng frames. Chỉ chạy khi card face-up.
public class CardAnimationFrames : MonoBehaviour
{
    public static CardAnimationFrames Instance { get; private set; }

    [System.Serializable]
    public class FrameSet
    {
        public Suit suit;
        public Rank rank;
        public Sprite[] frames; // 2-3 frame
    }

    [Header("Animation frames cho từng lá")]
    public FrameSet[] frameSets;

    [Header("Tốc độ animation")]
    [Tooltip("Thời gian mỗi frame (giây)")]
    public float frameDuration = 0.5f;

    private System.Collections.Generic.Dictionary<int, Sprite[]> _lookup;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildLookup();
    }

    private void BuildLookup()
    {
        _lookup = new System.Collections.Generic.Dictionary<int, Sprite[]>();
        if (frameSets == null) return;
        foreach (var fs in frameSets)
        {
            if (fs.frames == null || fs.frames.Length < 2) continue;
            _lookup[Key(fs.suit, fs.rank)] = fs.frames;
        }
    }

    public Sprite[] GetFrames(Suit suit, Rank rank)
    {
        if (_lookup == null) BuildLookup();
        return _lookup.TryGetValue(Key(suit, rank), out var arr) ? arr : null;
    }

    private static int Key(Suit s, Rank r) => (int)s * 100 + (int)r;
}
