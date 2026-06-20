using System.Collections.Generic;
using UnityEngine;

public abstract class SolitaireCommand
{
    public abstract void Undo();
}

public class MoveCardsCommand : SolitaireCommand
{
    private readonly Pile _from;
    private readonly Pile _to;
    private readonly int _count;
    private readonly bool _flippedCard; // whether the bottom card of _from was flipped after the move

    public MoveCardsCommand(Pile from, Pile to, int count, bool flippedCard)
    {
        _from = from;
        _to = to;
        _count = count;
        _flippedCard = flippedCard;
    }

    public override void Undo()
    {
        // Un-flip if we had flipped the top card of the source pile
        if (_flippedCard && _from.TopCard != null)
        {
            _from.TopCard.IsFaceUp = false;
            _from.TopCardView?.Refresh();
        }

        // Move cards back from _to to _from
        int startIndex = _to.CardCount - _count;
        var cards = _to.RemoveFrom(startIndex);
        foreach (var (card, view) in cards)
        {
            _from.AddCard(card, view);
            view.SetPile(_from);
        }
    }
}

public class DealFromStockCommand : SolitaireCommand
{
    private readonly Pile _stockpile;
    private readonly Pile _waste;

    public DealFromStockCommand(Pile stockpile, Pile waste)
    {
        _stockpile = stockpile;
        _waste = waste;
    }

    public override void Undo()
    {
        if (_waste.CardCount == 0) return;
        Card card = _waste.TopCard;
        CardView view = _waste.TopCardView;
        _waste.RemoveTopCard();
        card.IsFaceUp = false;
        view.Refresh();
        _stockpile.AddCard(card, view);
        view.SetPile(_stockpile);
    }
}

public class ResetStockCommand : SolitaireCommand
{
    private readonly Pile _stockpile;
    private readonly Pile _waste;
    private readonly List<(Card, CardView)> _snapshot;

    public ResetStockCommand(Pile stockpile, Pile waste, List<(Card, CardView)> snapshot)
    {
        _stockpile = stockpile;
        _waste = waste;
        _snapshot = snapshot;
    }

    public override void Undo()
    {
        // Move all cards back from stockpile to waste (reversed)
        while (_stockpile.CardCount > 0)
        {
            Card c = _stockpile.TopCard;
            CardView v = _stockpile.TopCardView;
            _stockpile.RemoveTopCard();
            c.IsFaceUp = true;
            v.Refresh();
            _waste.AddCard(c, v);
            v.SetPile(_waste);
        }
    }
}

public class UndoManager : MonoBehaviour
{
    private readonly Stack<SolitaireCommand> _history = new Stack<SolitaireCommand>();

    public bool CanUndo => _history.Count > 0;

    public void Push(SolitaireCommand cmd) => _history.Push(cmd);

    public void Undo()
    {
        if (!CanUndo) return;
        _history.Pop().Undo();
    }

    public void Clear() => _history.Clear();
}
