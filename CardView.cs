using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
[RequireComponent(typeof(RectTransform))]
public class CardView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [Header("Sprites")]
    public Sprite[] rankSuitSprites;
    public Sprite cardBackSprite;

    private Image _image;
    private RectTransform _rect;
    private Card _card;
    private Pile _pile;

    // Drag state
    private bool _dragging;
    private bool _movedDuringDrag;
    private Vector2 _pointerDownPos;
    private Vector2 _dragOffset;
    private Vector2 _originalAnchoredPos;
    private Pile _originalPile;
    private int _originalIndex;
    private CardView[] _dragGroup;
    private Transform _dragParent;
    private Transform[] _originalParents;
    private int[] _originalSiblingIdx;

    private const float TapThreshold = 15f;
    private Pile _highlightedPile;
    private static readonly Color HighlightOK  = new Color(0.3f, 1f, 0.3f, 0.5f);
    private static readonly Color HighlightBad = new Color(1f, 0.3f, 0.3f, 0.4f);

    private static int _lastDealFrame = -1;

    public Card Card => _card;
    public Pile Pile => _pile;
    public RectTransform Rect => _rect != null ? _rect : (_rect = GetComponent<RectTransform>());

    private void Awake()
    {
        _image = GetComponent<Image>();
        _rect  = GetComponent<RectTransform>();
        _image.raycastTarget = true;
    }

    public void Init(Card card, Pile pile)
    {
        _card = card;
        _pile = pile;
        Refresh();
    }

    public void SetPile(Pile pile) => _pile = pile;

    private Coroutine _frameCoroutine;

    public void Refresh()
    {
        if (_image == null) _image = GetComponent<Image>();
        if (_card.IsFaceUp)
        {
            int idx = (int)_card.Suit * 13 + (int)_card.Rank - 1;
            if (rankSuitSprites != null && idx < rankSuitSprites.Length)
                _image.sprite = rankSuitSprites[idx];

            // Bật animation nếu lá này có nhiều frame
            TryStartFrameAnimation();
        }
        else
        {
            _image.sprite = cardBackSprite;
            StopFrameAnimation();
        }
    }

    private void TryStartFrameAnimation()
    {
        StopFrameAnimation();
        if (CardAnimationFrames.Instance == null) return;
        Sprite[] frames = CardAnimationFrames.Instance.GetFrames(_card.Suit, _card.Rank);
        if (frames == null || frames.Length < 2) return;
        _frameCoroutine = StartCoroutine(LoopFrames(frames, CardAnimationFrames.Instance.frameDuration));
    }

    private void StopFrameAnimation()
    {
        if (_frameCoroutine != null) { StopCoroutine(_frameCoroutine); _frameCoroutine = null; }
    }

    private System.Collections.IEnumerator LoopFrames(Sprite[] frames, float duration)
    {
        int i = 0;
        while (true)
        {
            _image.sprite = frames[i];
            i = (i + 1) % frames.Length;
            yield return new WaitForSeconds(duration);
        }
    }

    private void OnDisable() => StopFrameAnimation();

    /// Animation lật bài. Đổi sprite về mặt sau trước, rồi flip → mặt thật.
    public void PlayFlipAnimation()
    {
        if (_image == null) _image = GetComponent<Image>();
        _image.sprite = cardBackSprite;
        StartCoroutine(CardAnimator.Flip(transform, Refresh));
    }

    private Coroutine _moveCoroutine;

    /// Animate vị trí tới anchoredPosition mới.
    public void AnimateTo(Vector2 target)
    {
        if (!gameObject.activeInHierarchy)
        {
            Rect.anchoredPosition = target;
            return;
        }
        if (_moveCoroutine != null) StopCoroutine(_moveCoroutine);
        _moveCoroutine = StartCoroutine(CardAnimator.MoveAnchored(Rect, target));
    }

    // ────── Touch / Mouse ──────

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_pile == null) return;

        if (_pile.PileType == PileType.Stockpile)
        {
            if (_lastDealFrame == Time.frameCount) return;
            _lastDealFrame = Time.frameCount;
            GameManager.Instance.DealFromStockpile();
            return;
        }

        if (!_card.IsFaceUp) return;

        int idx = _pile.IndexOf(this);
        if (idx < 0) return;

        // Waste: chỉ được kéo lá trên cùng
        if (_pile.PileType == PileType.Waste && idx != _pile.CardCount - 1)
            return;

        _originalPile = _pile;
        _originalIndex = idx;
        _originalAnchoredPos = Rect.anchoredPosition;

        // Collect drag group:
        //  - Waste: chỉ 1 lá (lá đang chọn)
        //  - Tableau: lá này + tất cả lá phía trên
        var group = new System.Collections.Generic.List<CardView>();
        if (_pile.PileType == PileType.Waste)
        {
            group.Add(this);
        }
        else
        {
            for (int i = idx; i < _pile.CardCount; i++) group.Add(_pile.GetCardView(i));
        }
        _dragGroup = group.ToArray();
        _originalParents    = new Transform[_dragGroup.Length];
        _originalSiblingIdx = new int[_dragGroup.Length];

        // Reparent to canvas root so cards render above everything
        Canvas canvas = GetComponentInParent<Canvas>();
        _dragParent = canvas != null ? canvas.transform : transform.parent;

        // Save world positions before reparenting
        Vector3[] worldPositions = new Vector3[_dragGroup.Length];
        for (int i = 0; i < _dragGroup.Length; i++)
            worldPositions[i] = _dragGroup[i].Rect.position;

        for (int i = 0; i < _dragGroup.Length; i++)
        {
            _originalParents[i]    = _dragGroup[i].Rect.parent;
            _originalSiblingIdx[i] = _dragGroup[i].Rect.GetSiblingIndex();
            _dragGroup[i].Rect.SetParent(_dragParent, true);
            _dragGroup[i].Rect.position = worldPositions[i];
            _dragGroup[i].Rect.SetAsLastSibling();
            _dragGroup[i]._image.raycastTarget = false; // pointer should hit piles below
        }

        _dragOffset = (Vector2)Rect.position - eventData.position;
        _pointerDownPos = eventData.position;
        _movedDuringDrag = false;
        _dragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_dragging) return;

        if (Vector2.Distance(eventData.position, _pointerDownPos) > TapThreshold)
            _movedDuringDrag = true;

        Vector2 newPos = eventData.position + _dragOffset;
        Vector2 delta  = newPos - (Vector2)Rect.position;
        foreach (var cv in _dragGroup)
            cv.Rect.position = (Vector2)cv.Rect.position + delta;

        // Highlight pile dưới pointer
        Pile hovered = FindTargetPile(eventData);
        if (hovered != _highlightedPile)
        {
            if (_highlightedPile != null) _highlightedPile.SetHighlight(null);
            _highlightedPile = hovered;
            if (hovered != null)
            {
                bool ok = hovered.CanAccept(_card, _dragGroup.Length > 1);
                hovered.SetHighlight(ok ? HighlightOK : HighlightBad);
            }
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_dragging) return;
        _dragging = false;

        // Clear highlight
        if (_highlightedPile != null)
        {
            _highlightedPile.SetHighlight(null);
            _highlightedPile = null;
        }

        foreach (var cv in _dragGroup)
            cv._image.raycastTarget = true;

        // Nếu chưa kéo đủ xa (tap) → trả về vị trí cũ, không làm gì
        if (!_movedDuringDrag)
        {
            SnapBack();
            return;
        }

        Pile target = FindTargetPile(eventData);
        bool moved = false;

        if (target != null && target != _originalPile)
        {
            bool isStack = _dragGroup.Length > 1;
            if (target.CanAccept(_card, isStack))
            {
                for (int i = 0; i < _dragGroup.Length; i++)
                {
                    _dragGroup[i].Rect.SetParent(_originalParents[i], false);
                    _dragGroup[i].Rect.SetSiblingIndex(_originalSiblingIdx[i]);
                }
                GameManager.Instance.MoveCards(_originalPile, _originalIndex, target);
                moved = true;
            }
        }

        if (!moved)
        {
            SnapBack();
            if (SoundManager.Instance != null) SoundManager.Instance.PlayInvalid();
        }
    }

    private void SnapBack()
    {
        for (int i = 0; i < _dragGroup.Length; i++)
        {
            _dragGroup[i].Rect.SetParent(_originalParents[i], false);
            _dragGroup[i].Rect.SetSiblingIndex(_originalSiblingIdx[i]);
        }
        _originalPile.RefreshLayout();
    }

    private Pile FindTargetPile(PointerEventData eventData)
    {
        // 1) Ưu tiên: pointer nằm trong pile rect HOẶC trong rect của lá top của pile đó
        Pile bestPile = null;
        float bestDist = float.MaxValue;
        Vector2 pointer = eventData.position;

        foreach (var pile in FindObjectsByType<Pile>(FindObjectsSortMode.None))
        {
            if (pile == _originalPile) continue;

            bool hit = false;
            // Check rect của pile (slot trống)
            if (RectTransformUtility.RectangleContainsScreenPoint(pile.Rect, pointer, eventData.pressEventCamera))
                hit = true;

            // Check rect của TopCardView (vị trí thực tế lá trên cùng — có thể nằm xa dưới do stack fan)
            if (!hit && pile.TopCardView != null)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(
                        pile.TopCardView.Rect, pointer, eventData.pressEventCamera))
                    hit = true;
            }

            if (!hit) continue;

            // Đo khoảng cách đến top card (hoặc pile nếu trống) để break tie
            Vector3 refPos = pile.TopCardView != null
                ? pile.TopCardView.Rect.position
                : pile.Rect.position;
            Vector3 centerScreen = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, refPos);
            float d = Vector2.Distance(pointer, centerScreen);
            if (d < bestDist) { bestDist = d; bestPile = pile; }
        }
        return bestPile;
    }
}
