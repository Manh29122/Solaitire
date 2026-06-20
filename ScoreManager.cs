using UnityEngine;
using UnityEngine.UI;

public class ScoreManager : MonoBehaviour
{
    [Header("UI References")]
    public Text scoreText;
    public Text timerText;
    public Text cardsLeftText;

    private int _score;
    private float _elapsed;
    private bool _running;

    // Score values (classic Windows Solitaire rules)
    private const int ScoreWasteToTableau = 5;
    private const int ScoreWasteToFoundation = 10;
    private const int ScoreTableauToFoundation = 10;
    private const int ScoreFoundationToTableau = -15;
    private const int ScoreFlipCard = 5;
    private const int ScoreRecycleWaste = -100;

    public void StartGame(int stockCount)
    {
        _score = 0;
        _elapsed = 0f;
        _running = true;
        UpdateCardsLeft(stockCount);
        RefreshScore();
        RefreshTimer();
    }

    public void StopGame() => _running = false;

    private void Update()
    {
        if (!_running) return;
        _elapsed += Time.deltaTime;
        RefreshTimer();

        // -2 points every 10 seconds (classic rule)
        if (_score > 0 && Mathf.FloorToInt(_elapsed) % 10 == 0 && Time.deltaTime < 1f)
        {
            // Only deduct once per 10s boundary
            if (Mathf.FloorToInt(_elapsed) != Mathf.FloorToInt(_elapsed - Time.deltaTime))
            {
                if (Mathf.FloorToInt(_elapsed) % 10 == 0)
                    AddScore(-2);
            }
        }
    }

    public void AddScore(int delta)
    {
        _score = Mathf.Max(0, _score + delta);
        RefreshScore();
    }

    public void OnWasteToTableau()   => AddScore(ScoreWasteToTableau);
    public void OnWasteToFoundation() => AddScore(ScoreWasteToFoundation);
    public void OnTableauToFoundation() => AddScore(ScoreTableauToFoundation);
    public void OnFoundationToTableau() => AddScore(ScoreFoundationToTableau);
    public void OnFlipCard()          => AddScore(ScoreFlipCard);
    public void OnRecycleWaste()      => AddScore(ScoreRecycleWaste);

    public void UpdateCardsLeft(int count)
    {
        if (cardsLeftText != null)
            cardsLeftText.text = $"🃏  {count}";
    }

    private void RefreshScore()
    {
        if (scoreText != null)
            scoreText.text = $"★  {_score}";
    }

    private void RefreshTimer()
    {
        if (timerText != null)
        {
            int min = Mathf.FloorToInt(_elapsed / 60f);
            int sec = Mathf.FloorToInt(_elapsed % 60f);
            timerText.text = $"⏱  {min}:{sec:00}";
        }
    }
}
