using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(UndoManager))]
[RequireComponent(typeof(AutoComplete))]
[RequireComponent(typeof(ScoreManager))]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Prefab")]
    public GameObject cardPrefab;

    [Header("Piles - assign in Inspector")]
    public Pile stockpile;
    public Pile waste;
    public Pile[] foundations;
    public Pile[] tableaux;

    [Header("UI")]
    public Button undoButton;
    public Button autoCompleteButton;
    public GameObject winPanel;
    [Tooltip("Reference tới DinoGame để pause/resume khi solitaire win/new game.")]
    public DinoGame dinoGame;

    [Header("Card Sprites")]
    public Sprite[] rankSuitSprites;
    public Sprite cardBackSprite;

    [Header("Game Rules")]
    [Tooltip("Luật tableau hiện tại. Tự động random mỗi ván.")]
    public TableauRule currentTableauRule = TableauRule.AlternateColor;
    [Tooltip("Text hiển thị luật hiện tại (gán trên UI top bar). Có thể để trống.")]
    public UnityEngine.UI.Text ruleText;

    private UndoManager _undo;
    private AutoComplete _autoComplete;
    private ScoreManager _score;
    private bool _gameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        _undo = GetComponent<UndoManager>();
        _autoComplete = GetComponent<AutoComplete>();
        _score = GetComponent<ScoreManager>();
    }

    private void Start()
    {
        if (undoButton != null) undoButton.onClick.AddListener(OnUndo);
        if (autoCompleteButton != null) autoCompleteButton.onClick.AddListener(OnAutoComplete);
        NewGame();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// Wrapper được gọi từ nút GAME: hiện quảng cáo trung gian 1 lần/session, rồi mới NewGame.
    public void NewGameWithAd()
    {
        Debug.Log($"[GameManager] NewGameWithAd called. AdManager.Instance={(AdManager.Instance == null ? "null" : "OK")}");
        if (AdManager.Instance != null)
            AdManager.Instance.ShowInterstitialOnce(NewGame);
        else
            NewGame();
    }

    public void NewGame()
    {
        StopAllCoroutines(); // dừng Win Celebration nếu đang chạy
        _gameOver = false;
        if (winPanel != null) winPanel.SetActive(false);
        _undo.Clear();
        RandomizeTableauRule();
        ClearAllPiles();
        DealInitialCards();
        if (dinoGame != null) dinoGame.Resume(); // chạy lại dino nếu đang pause
    }

    private void RandomizeTableauRule()
    {
        int roll = Random.Range(0, 3); // 0,1,2 mỗi giá trị ~33%
        currentTableauRule = (TableauRule)roll;

        if (ruleText != null)
        {
            ruleText.text = currentTableauRule switch
            {
                TableauRule.AlternateColor => "Rule: ALTERNATE COLORS",
                TableauRule.SameSuit       => "Rule: SAME SUIT",
                TableauRule.AnySuit        => "Rule: ANY SUIT",
                _ => ""
            };
        }
    }

    // ---- Deal ----

    private void ClearAllPiles()
    {
        List<Pile> allPiles = new List<Pile> { stockpile, waste };
        allPiles.AddRange(foundations);
        allPiles.AddRange(tableaux);
        foreach (Pile pile in allPiles)
        {
            for (int i = pile.CardCount - 1; i >= 0; i--)
            {
                CardView cv = pile.GetCardView(i);
                if (cv != null) Destroy(cv.gameObject);
            }
            while (pile.CardCount > 0) pile.RemoveTopCard();
        }

        // Destroy bất kỳ CardView nào còn sót lại (do Win Celebration reparent ra Canvas)
        foreach (var cv in FindObjectsByType<CardView>(FindObjectsSortMode.None))
            if (cv != null) Destroy(cv.gameObject);
    }

    private void DealInitialCards()
    {
        Deck deck = new Deck();
        deck.Shuffle();

        // Tableau cards
        var dealtCards = new List<CardView>();
        for (int col = 0; col < tableaux.Length; col++)
        {
            for (int row = 0; row <= col; row++)
            {
                Card card = deck.Deal();
                card.IsFaceUp = row == col;
                CardView view = SpawnCard(card, tableaux[col]);
                tableaux[col].AddCard(card, view);
                dealtCards.Add(view);
            }
        }

        // Stockpile cards
        while (deck.Count > 0)
        {
            Card card = deck.Deal();
            card.IsFaceUp = false;
            CardView view = SpawnCard(card, stockpile);
            stockpile.AddCard(card, view);
            dealtCards.Add(view);
        }

        if (_score != null) _score.StartGame(stockpile.CardCount);

        // Animation: bài bay vòng tròn vào vị trí
        StartCoroutine(PlayDealAnimation(dealtCards));
    }

    private System.Collections.IEnumerator PlayDealAnimation(List<CardView> cards)
    {
        const float radius = 1500f;
        const float perCardDelay = 0.03f;
        const float snakeDelay = 0.08f; // delay giữa các lá trong cùng cột khi trượt xuống

        // Capture target đúng cho từng lá (vị trí cuối trong pile)
        var targets = new Vector2[cards.Count];
        for (int i = 0; i < cards.Count; i++)
            targets[i] = cards[i].Rect.anchoredPosition;

        // Ẩn tất cả
        for (int i = 0; i < cards.Count; i++)
            cards[i].gameObject.SetActive(false);

        // Giai đoạn 1: bay từ vòng tròn → vị trí (0,0) của pile cha (lá trên cùng đầu cột)
        const int soundEveryN = 7; // phát tiếng deal mỗi N lá để không bị spam
        for (int i = 0; i < cards.Count; i++)
        {
            CardView cv = cards[i];
            cv.gameObject.SetActive(true);

            float angle = (float)i / cards.Count * Mathf.PI * 2f + Random.Range(-0.5f, 0.5f);
            Vector2 startPos = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);

            cv.StartCoroutine(CardAnimator.FlyFromCircle(cv.Rect, startPos, Vector2.zero));

            // Phát tiếng deal cho mỗi N lá
            if (i % soundEveryN == 0 && SoundManager.Instance != null)
                SoundManager.Instance.PlayDeal();

            yield return new WaitForSeconds(perCardDelay);
        }

        // Đợi tất cả bài bay xong vào vị trí top pile
        yield return new WaitForSeconds(CardAnimator.DealFlyDuration);

        // Giai đoạn 2: trượt từng lá xuống vị trí stacked của nó (snake effect)
        // Mỗi cột chạy song song, trong 1 cột thì từng lá trượt với delay
        for (int col = 0; col < tableaux.Length; col++)
        {
            StartCoroutine(SnakeSlideColumn(tableaux[col], snakeDelay));
        }
        // Stockpile thì cố định ở (0,0) nên không cần trượt
    }

    private System.Collections.IEnumerator SnakeSlideColumn(Pile pile, float delayPerCard)
    {
        // Từng lá trong cột trượt xuống vị trí của nó, từ trên xuống dưới
        for (int i = 0; i < pile.CardCount; i++)
        {
            CardView cv = pile.GetCardView(i);
            // Tính lại vị trí đúng theo stacking (giống RefreshLayout)
            float y = 0f;
            for (int j = 0; j < i; j++)
                y += pile.GetCard(j).IsFaceUp ? pile.faceUpSpacing : pile.faceDownSpacing;
            Vector2 target = new Vector2(0, -y);

            cv.AnimateTo(target);
            yield return new WaitForSeconds(delayPerCard);
        }
    }

    private CardView SpawnCard(Card card, Pile pile)
    {
        GameObject go = Instantiate(cardPrefab, pile.transform);
        CardView view = go.GetComponent<CardView>();
        view.rankSuitSprites = rankSuitSprites;
        view.cardBackSprite = cardBackSprite;
        view.Init(card, pile);
        return view;
    }

    // ---- Stockpile ----

    public void DealFromStockpile()
    {
        if (_gameOver) return;

        if (stockpile.CardCount == 0)
        {
            if (waste.CardCount == 0) return;

            List<(Card, CardView)> snapshot = new List<(Card, CardView)>();
            for (int i = 0; i < waste.CardCount; i++)
                snapshot.Add((waste.GetCard(i), waste.GetCardView(i)));

            _undo.Push(new ResetStockCommand(stockpile, waste, snapshot));
            if (_score != null) _score.OnRecycleWaste();

            while (waste.CardCount > 0)
            {
                Card c = waste.TopCard;
                CardView v = waste.TopCardView;
                waste.RemoveTopCard();
                c.IsFaceUp = false;
                v.Refresh();
                stockpile.AddCard(c, v);
                v.SetPile(stockpile);
            }
            return;
        }

        Card card = stockpile.TopCard;
        CardView view = stockpile.TopCardView;
        stockpile.RemoveTopCard();
        card.IsFaceUp = true;
        waste.AddCard(card, view);
        view.SetPile(waste);
        view.PlayFlipAnimation();
        if (SoundManager.Instance != null) SoundManager.Instance.PlayDeal();

        _undo.Push(new DealFromStockCommand(stockpile, waste));
        if (_score != null) _score.UpdateCardsLeft(stockpile.CardCount);
    }

    // ---- Move ----

    public void MoveCards(Pile from, int fromIndex, Pile to, bool recordUndo = true)
    {
        if (_gameOver) return;

        int count = from.CardCount - fromIndex;
        bool willFlip = from.PileType == PileType.Tableau
                        && fromIndex > 0
                        && !from.GetCard(fromIndex - 1).IsFaceUp;

        List<(Card, CardView)> cards = from.RemoveFrom(fromIndex);
        foreach ((Card card, CardView view) in cards)
        {
            to.AddCard(card, view);
            view.SetPile(to);
        }

        if (willFlip)
        {
            from.FlipTopCardFaceUp();
            if (_score != null) _score.OnFlipCard();
            if (SoundManager.Instance != null) SoundManager.Instance.PlayFlip();
        }

        // Drop sound khi move thành công
        if (SoundManager.Instance != null) SoundManager.Instance.PlayDrop();

        // Score based on move type
        if (_score != null)
        {
            bool fromWaste = from.PileType == PileType.Waste;
            bool toFoundation = to.PileType == PileType.Foundation;
            bool fromFoundation = from.PileType == PileType.Foundation;

            if (fromWaste && toFoundation)       _score.OnWasteToFoundation();
            else if (fromWaste)                  _score.OnWasteToTableau();
            else if (toFoundation)               _score.OnTableauToFoundation();
            else if (fromFoundation)             _score.OnFoundationToTableau();
        }

        if (recordUndo)
            _undo.Push(new MoveCardsCommand(from, to, count, willFlip));

        CheckWin();
        RefreshAutoCompleteButton();
    }

    // ---- Win ----

    public void CheckWin()
    {
        if (!IsWinCondition()) return;
        _gameOver = true;
        if (_score != null) _score.StopGame();
        if (winPanel != null) winPanel.SetActive(true);
        if (SoundManager.Instance != null) SoundManager.Instance.PlayWin();
        if (dinoGame != null) dinoGame.Pause(); // dừng dino game khi solitaire win
        StartCoroutine(WinCelebration());
    }

    private bool IsWinCondition()
    {
        // Cách 1: Tất cả 4 Foundation đầy 13 lá
        bool allFoundationsFull = true;
        foreach (Pile f in foundations)
            if (f.CardCount < 13) { allFoundationsFull = false; break; }
        if (allFoundationsFull) return true;

        // Cách 2: Stockpile & Waste rỗng, mỗi cột Tableau là dãy K→A hoàn chỉnh
        if (stockpile.CardCount != 0 || waste.CardCount != 0) return false;

        int completeColumns = 0;
        foreach (Pile t in tableaux)
        {
            if (t.CardCount == 0) continue;
            if (t.CardCount != 13) return false; // cột có lá nhưng không đủ 13
            // Check K→A từ trên xuống
            for (int i = 0; i < 13; i++)
            {
                Card c = t.GetCard(i);
                if (!c.IsFaceUp) return false;
                int expectedRank = 13 - i; // 13=King, 12=Queen, ..., 1=Ace
                if ((int)c.Rank != expectedRank) return false;
            }
            completeColumns++;
        }
        // Phải có ít nhất 4 cột hoàn chỉnh (52 lá / 13 = 4)
        return completeColumns == 4;
    }

    private System.Collections.IEnumerator WinCelebration()
    {
        // Bài bay loạn từ Foundation: với mỗi lá trên foundation, cho nó "rơi" với vận tốc + gravity
        Canvas canvas = winPanel != null ? winPanel.GetComponentInParent<Canvas>() : null;
        if (canvas == null) yield break;

        // Tạm ẩn winPanel để player thấy bài bay
        if (winPanel != null) winPanel.SetActive(false);

        var rng = new System.Random();
        var flyingCards = new System.Collections.Generic.List<(RectTransform rect, Vector2 vel)>();

        foreach (var f in foundations)
        {
            for (int i = f.CardCount - 1; i >= 0; i--)
            {
                CardView cv = f.GetCardView(i);
                cv.Rect.SetParent(canvas.transform, true);
                // Random vận tốc đầu: bật lên phải/trái + chếch lên
                float vx = (float)(rng.NextDouble() * 1400 - 700);
                float vy = (float)(rng.NextDouble() * 600 + 400);
                flyingCards.Add((cv.Rect, new Vector2(vx, vy)));
            }
        }

        float duration = 4f;
        float t = 0f;
        Vector2 gravity = new Vector2(0, -2000f);
        float canvasH = ((RectTransform)canvas.transform).rect.height;
        float canvasW = ((RectTransform)canvas.transform).rect.width;

        while (t < duration)
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < flyingCards.Count; i++)
            {
                var fc = flyingCards[i];
                fc.vel += gravity * dt;
                Vector2 pos = (Vector2)fc.rect.localPosition + fc.vel * dt;
                // Bounce khỏi mép trái/phải
                if (pos.x < -canvasW * 0.5f) { pos.x = -canvasW * 0.5f; fc.vel.x = Mathf.Abs(fc.vel.x) * 0.7f; }
                if (pos.x >  canvasW * 0.5f) { pos.x =  canvasW * 0.5f; fc.vel.x = -Mathf.Abs(fc.vel.x) * 0.7f; }
                // Bounce khỏi đáy
                if (pos.y < -canvasH * 0.5f) { pos.y = -canvasH * 0.5f; fc.vel.y = Mathf.Abs(fc.vel.y) * 0.6f; }
                fc.rect.localPosition = pos;
                fc.rect.Rotate(0, 0, fc.vel.x * dt * 0.1f);
                flyingCards[i] = fc;
            }
            t += dt;
            yield return null;
        }

        // Sau khi animation xong → hiện win panel
        if (winPanel != null) winPanel.SetActive(true);
    }

    // ---- Buttons ----

    private void OnUndo()
    {
        if (!_undo.CanUndo) return;
        _undo.Undo();
        RefreshAutoCompleteButton();
    }

    private void OnAutoComplete()
    {
        if (_gameOver) return;
        if (_autoComplete.CanAutoComplete(tableaux, stockpile, waste))
            _autoComplete.Run(tableaux, waste, foundations, _undo);
    }

    private void RefreshAutoCompleteButton()
    {
        if (autoCompleteButton == null) return;
        autoCompleteButton.interactable = _autoComplete.CanAutoComplete(tableaux, stockpile, waste);
    }
}
