using System.Collections.Generic;
using UnityEngine;

public class Deck
{
    private List<Card> _cards = new List<Card>();

    public Deck()
    {
        foreach (Suit suit in System.Enum.GetValues(typeof(Suit)))
            foreach (Rank rank in System.Enum.GetValues(typeof(Rank)))
                _cards.Add(new Card(suit, rank));
    }

    public void Shuffle()
    {
        for (int i = _cards.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
        }
    }

    public Card Deal()
    {
        if (_cards.Count == 0) return null;
        Card card = _cards[_cards.Count - 1];
        _cards.RemoveAt(_cards.Count - 1);
        return card;
    }

    public int Count => _cards.Count;
}
