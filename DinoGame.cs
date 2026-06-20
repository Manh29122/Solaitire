using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Mini-game khủng long Chrome ở phần dưới màn hình.
/// Tự chạy độc lập với game Solitaire chính, không ảnh hưởng gameplay.
public class DinoGame : MonoBehaviour, IPointerDownHandler
{
    [Header("References")]
    public RectTransform playArea;   // vùng chứa mini-game (panel)
    public RectTransform dino;       // sprite khủng long
    public RectTransform groundLine; // đường line đất (decorative)
    public Text scoreText;
    public Text gameOverText;
    [Tooltip("Overlay che vùng Solitaire khi dino game over (chặn tap).")]
    public GameObject solitaireBlocker;

    [Header("Sprites (optional)")]
    public Sprite dinoRunFrame1;
    public Sprite dinoRunFrame2;
    public Sprite dinoJumpSprite;
    public Sprite cactusSprite;

    [Header("Audio (optional)")]
    public AudioClip jumpClip;
    public AudioClip gameOverClip;
    [Range(0f, 1f)] public float audioVolume = 0.6f;

    [Header("Tuning")]
    public float jumpVelocity   = 850f;
    public float gravity        = -2500f;
    public float scrollSpeed    = 320f;       // pixels/sec
    public float spawnInterval  = 1.6f;
    public float spawnIntervalMin = 0.7f;
    public float speedIncrease  = 8f;         // tốc độ tăng theo thời gian
    public float frameDuration  = 0.12f;      // tốc độ animation chân chạy
    public float dinoSize       = 50f;
    public float cactusWidth    = 30f;
    public float cactusHeight   = 50f;

    private bool _isPlaying;
    private bool _isGameOver;
    private float _dinoY;        // anchoredPosition.y so với groundY
    private float _dinoVel;
    private float _groundY;      // y của mặt đất trong play area
    private float _dinoStartX;   // anchoredPosition.x ban đầu (lấy từ Inspector)
    private float _spawnTimer;
    private int _score;
    private float _scoreTimer;
    private float _frameTimer;
    private int _currentFrame;
    private bool _initialized;

    private readonly List<RectTransform> _obstacles = new List<RectTransform>();

    private Image _dinoImage;
    private AudioSource _audio;

    private void Awake()
    {
        if (dino != null) _dinoImage = dino.GetComponent<Image>();
        _audio = GetComponent<AudioSource>();
        if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        // Lưu vị trí ban đầu của dino và ground (do bạn đặt trong Inspector)
        if (dino != null)
        {
            _dinoStartX = dino.anchoredPosition.x;
            _groundY    = dino.anchoredPosition.y; // y = ground
        }
        _initialized = true;
    }

    private void OnEnable()
    {
        if (_initialized) StartGame();
    }

    private void Start()
    {
        // Awake đã chạy → nếu OnEnable đã start trước Awake, start lại
        StartGame();
    }

    public void StartGame()
    {
        _isPlaying = true;
        _isGameOver = false;
        _score = 0;
        _scoreTimer = 0f;
        _spawnTimer = 0.5f;
        _dinoVel = 0f;
        _dinoY = 0f;

        // Đặt dino về vị trí start (giữ X bạn config, Y = ground)
        if (dino != null)
            dino.anchoredPosition = new Vector2(_dinoStartX, _groundY);

        // Bỏ chặn solitaire
        if (solitaireBlocker != null) solitaireBlocker.SetActive(false);

        // Clear obstacles cũ
        foreach (var o in _obstacles)
            if (o != null) Destroy(o.gameObject);
        _obstacles.Clear();

        if (gameOverText != null) gameOverText.gameObject.SetActive(false);
        UpdateScoreText();
    }

    private void Update()
    {
        if (!_isPlaying) return;

        float dt = Time.deltaTime;

        // Tăng tốc dần
        scrollSpeed += speedIncrease * dt;

        // Score
        _scoreTimer += dt;
        if (_scoreTimer >= 0.1f)
        {
            _scoreTimer = 0f;
            _score++;
            UpdateScoreText();
        }

        // Dino physics
        _dinoVel += gravity * dt;
        _dinoY += _dinoVel * dt;
        if (_dinoY <= 0f)
        {
            _dinoY = 0f;
            _dinoVel = 0f;
        }
        if (dino != null)
        {
            Vector2 p = dino.anchoredPosition;
            dino.anchoredPosition = new Vector2(p.x, _groundY + _dinoY);
        }

        // Animation chân chạy (chỉ khi không nhảy)
        if (_dinoImage != null)
        {
            if (_dinoY > 5f)
            {
                if (dinoJumpSprite != null) _dinoImage.sprite = dinoJumpSprite;
            }
            else if (dinoRunFrame1 != null && dinoRunFrame2 != null)
            {
                _frameTimer += dt;
                if (_frameTimer >= frameDuration)
                {
                    _frameTimer = 0f;
                    _currentFrame = 1 - _currentFrame;
                    _dinoImage.sprite = _currentFrame == 0 ? dinoRunFrame1 : dinoRunFrame2;
                }
            }
        }

        // Spawn obstacles
        _spawnTimer -= dt;
        if (_spawnTimer <= 0f)
        {
            SpawnObstacle();
            _spawnTimer = Random.Range(spawnIntervalMin, spawnInterval);
            // Giảm dần spawn interval theo điểm
            spawnInterval = Mathf.Max(0.9f, spawnInterval - 0.005f);
        }

        // Move obstacles
        float screenLeftEdge = -playArea.rect.width * 0.5f - 50f;
        for (int i = _obstacles.Count - 1; i >= 0; i--)
        {
            RectTransform o = _obstacles[i];
            if (o == null) { _obstacles.RemoveAt(i); continue; }
            Vector2 pos = o.anchoredPosition;
            pos.x -= scrollSpeed * dt;
            o.anchoredPosition = pos;

            // Off screen → destroy
            if (pos.x < screenLeftEdge)
            {
                Destroy(o.gameObject);
                _obstacles.RemoveAt(i);
                continue;
            }

            // Collision detection
            if (dino != null && IsColliding(dino, o))
            {
                GameOver();
                return;
            }
        }
    }

    private void SpawnObstacle()
    {
        if (playArea == null) return;

        GameObject go = new GameObject("Cactus");
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.SetParent(playArea, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0f); // pivot bottom-center
        rt.sizeDelta = new Vector2(cactusWidth, cactusHeight);
        rt.anchoredPosition = new Vector2(playArea.rect.width * 0.55f, _groundY);

        Image img = go.AddComponent<Image>();
        if (cactusSprite != null) img.sprite = cactusSprite;
        else img.color = new Color(0.2f, 0.6f, 0.2f); // xanh placeholder
        img.raycastTarget = false;

        _obstacles.Add(rt);
    }

    private bool IsColliding(RectTransform a, RectTransform b)
    {
        // Shrink box một chút để collision không quá strict
        Rect ra = GetWorldRect(a, 0.7f);
        Rect rb = GetWorldRect(b, 0.85f);
        return ra.Overlaps(rb);
    }

    private Rect GetWorldRect(RectTransform rt, float shrink)
    {
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        float w = (corners[2].x - corners[0].x) * shrink;
        float h = (corners[2].y - corners[0].y) * shrink;
        Vector2 center = (corners[0] + corners[2]) * 0.5f;
        return new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_isGameOver)
        {
            // Restart cả dino + solitaire (kèm quảng cáo trung gian nếu có)
            StartGame();
            if (GameManager.Instance != null)
                GameManager.Instance.NewGameWithAd();
            return;
        }
        if (_dinoY <= 1f)
        {
            _dinoVel = jumpVelocity; // chỉ nhảy khi đang ở đất
            if (jumpClip != null) _audio.PlayOneShot(jumpClip, audioVolume);
        }
    }

    private void GameOver()
    {
        _isPlaying = false;
        _isGameOver = true;
        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(true);
            gameOverText.text = $"GAME OVER\nScore: {_score}\nTap to restart";
        }
        if (gameOverClip != null) _audio.PlayOneShot(gameOverClip, audioVolume);

        // Chặn solitaire cho đến khi user restart dino game
        if (solitaireBlocker != null) solitaireBlocker.SetActive(true);
    }

    /// Tạm dừng dino game (dùng khi solitaire win).
    public void Pause()
    {
        _isPlaying = false;
    }

    /// Resume dino game (dùng khi solitaire chơi ván mới).
    public void Resume()
    {
        if (!_isGameOver) _isPlaying = true;
    }

    private void UpdateScoreText()
    {
        if (scoreText != null) scoreText.text = $"{_score:D5}";
    }
}
