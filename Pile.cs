using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum PileType { Tableau, Foundation, Stockpile, Waste }

[RequireComponent(typeof(RectTransform))]
public class Pile : MonoBehaviour
{
    public PileType PileType;
    public int FoundationIndex;

    private readonly List<Card> _cards = new List<Card>();
    private readonly List<CardView> _cardViews = new List<CardView>();

    [Header("Layout (pixels)")]
    public float faceDownSpacing = 20f;
    public float faceUpSpacing   = 40f;

    [Header("Waste fan")]
    public float wasteFanSpacing = 28f;  // horizontal offset between last 3 cards
    public int   wasteFanCount   = 3;    // số lá hiển thị fan

    private RectTransform _rect;
    public RectTransform Rect => _rect != null ? _rect : (_rect = GetComponent<RectTransform>());

    private UnityEngine.UI.Image _slotImage;
    private Color _slotOriginalColor;
    public void SetHighlight(Color? c)
    {
        if (_slotImage == null)
        {
            _slotImage = GetComponent<UnityEngine.UI.Image>();
            if (_slotImage != null) _slotOriginalColor = _slotImage.color;
        }
        if (_slotImage == null) return;
        _slotImage.color = c ?? _slotOriginalColor;
    }

    public int CardCount => _cards.Count;
    public Card TopCard => _cards.Count > 0 ? _cards[_cards.Count - 1] : null;
    public CardView TopCardView => _cardViews.Count > 0 ? _cardViews[_cardViews.Count - 1] : null;

    public Card GetCard(int i) => _cards[i];
    public CardView GetCardView(int i) => _cardViews[i];
    public int IndexOf(CardView v) => _cardViews.IndexOf(v);

    public void AddCard(Card card, CardView view)
    {
        Vector3 worldPosBefore = view.Rect.position;

        bool wasNonEmptyTableau = PileType == PileType.Tableau && _cards.Count > 0;
        int prevCount = _cards.Count;

        _cards.Add(card);
        _cardViews.Add(view);

        // Reparent với worldPositionStays=true để vị trí thị giác không đổi
        view.Rect.SetParent(Rect, true);

        // Sau khi đổi anchor/pivot trong RefreshLayout, anchoredPosition sẽ bị tính lại.
        // Ta phải set anchor/pivot TRƯỚC rồi gán lại worldPos để giữ vị trí cũ.
        view.Rect.anchorMin = new Vector2(0.5f, 1f);
        view.Rect.anchorMax = new Vector2(0.5f, 1f);
        view.Rect.pivot     = new Vector2(0.5f, 1f);
        view.Rect.position  = worldPosBefore;

        RefreshLayout(animate: true);

        if (wasNonEmptyTableau)
            StartCoroutine(WaveAfterDelay(prevCount));
    }

    private System.Collections.IEnumerator WaveAfterDelay(int upToIndex)
    {
        // Đợi move animation hoàn tất hẳn rồi mới wave (origin của wave phải đúng)
        yield return new UnityEngine.WaitForSeconds(CardAnimator.MoveDuration + 0.02f);

        var rects = new System.Collections.Generic.List<RectTransform>();
        for (int i = 0; i <= upToIndex && i < _cardViews.Count; i++)
            rects.Add(_cardViews[i].Rect);
        if (rects.Count > 0)
            yield return CardAnimator.SnakeWave(rects);
    }

    public void RemoveTopCard()
    {
        if (_cards.Count == 0) return;
        _cards.RemoveAt(_cards.Count - 1);
        _cardViews.RemoveAt(_cardViews.Count - 1);
        RefreshLayout();
    }

    public List<(Card, CardView)> RemoveFrom(int index)
    {
        var removed = new List<(Card, CardView)>();
        for (int i = index; i < _cards.Count; i++)
            removed.Add((_cards[i], _cardViews[i]));
        _cards.RemoveRange(index, _cards.Count - index);
        _cardViews.RemoveRange(index, _cardViews.Count - index);
        RefreshLayout();
        return removed;
    }

    public bool CanAccept(Card card, bool isStack)
    {
        TableauRule rule = GameManager.Instance != null
            ? GameManager.Instance.currentTableauRule
            : TableauRule.AlternateColor;

        return PileType switch
        {
            PileType.Tableau    => card.CanStackOnTableau(TopCard, rule),
            PileType.Foundation => !isStack && card.CanStackOnFoundation(TopCard),
            _ => false
        };
    }

    public void RefreshLayout() => RefreshLayout(animate: false);

    public void RefreshLayout(bool animate)
    {
        // Waste: fan ra theo chiều ngang, chỉ hiển thị wasteFanCount lá cuối
        if (PileType == PileType.Waste)
        {
            int last = _cardViews.Count - 1;
            int firstVisible = Mathf.Max(0, last - wasteFanCount + 1);
            for (int i = 0; i < _cardViews.Count; i++)
            {
                CardView cv = _cardViews[i];
                cv.Rect.anchorMin = new Vector2(0.5f, 1f);
                cv.Rect.anchorMax = new Vector2(0.5f, 1f);
                cv.Rect.pivot     = new Vector2(0.5f, 1f);

                if (i < firstVisible)
                {
                    cv.Rect.anchoredPosition = Vector2.zero;
                    cv.gameObject.SetActive(false);
                }
                else
                {
                    cv.gameObject.SetActive(true);
                    int fanIndex = i - firstVisible;
                    Vector2 target = new Vector2(fanIndex * wasteFanSpacing, 0);
                    SetCardPosition(cv, target, animate && i == last);
                }
                cv.transform.SetSiblingIndex(i);
            }
            return;
        }

        bool stack = PileType == PileType.Stockpile || PileType == PileType.Foundation;
        float y = 0f;
        for (int i = 0; i < _cardViews.Count; i++)
        {
            CardView cv = _cardViews[i];
            cv.gameObject.SetActive(true);
            cv.Rect.anchorMin = new Vector2(0.5f, 1f);
            cv.Rect.anchorMax = new Vector2(0.5f, 1f);
            cv.Rect.pivot     = new Vector2(0.5f, 1f);
            Vector2 target = new Vector2(0, -y);
            // chỉ animate những lá mới được thêm (i >= count-N)
            SetCardPosition(cv, target, animate && i >= _cardViews.Count - 5);
            cv.transform.SetSiblingIndex(i);

            if (!stack)
            {
                float sp = _cards[i].IsFaceUp ? faceUpSpacing : faceDownSpacing;
                y += sp;
            }
        }
    }

    private void SetCardPosition(CardView cv, Vector2 target, bool animate)
    {
        if (animate)
            cv.AnimateTo(target);
        else
            cv.Rect.anchoredPosition = target;
    }

    public void FlipTopCardFaceUp()
    {
        if (_cards.Count > 0 && !_cards[_cards.Count - 1].IsFaceUp)
        {
            _cards[_cards.Count - 1].IsFaceUp = true;
            // Refresh sẽ được gọi ở giữa flip animation
            _cardViews[_cardViews.Count - 1].PlayFlipAnimation();
        }
    }
}
