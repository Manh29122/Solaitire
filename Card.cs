using UnityEngine;

public enum Suit { Clubs, Diamonds, Hearts, Spades }
public enum Rank { Ace = 1, Two, Three, Four, Five, Six, Seven, Eight, Nine, Ten, Jack, Queen, King }

/// Luật xếp bài trên 7 cột Tableau
public enum TableauRule
{
    AlternateColor, // Chuẩn Klondike: xen kẽ đỏ/đen
    SameSuit,       // Cùng chất (giống Spider)
    AnySuit         // Bất kỳ chất (dễ nhất)
}

[System.Serializable]
public class Card
{
    public Suit Suit { get; private set; }
    public Rank Rank { get; private set; }
    public bool IsFaceUp { get; set; }

    public Card(Suit suit, Rank rank)
    {
        Suit = suit;
        Rank = rank;
        IsFaceUp = false;
    }

    public bool IsRed => Suit == Suit.Diamonds || Suit == Suit.Hearts;
    public bool IsBlack => !IsRed;

    public bool CanStackOnTableau(Card other, TableauRule rule = TableauRule.AlternateColor)
    {
        // Ô trống: bất kỳ lá nào cũng được đặt vào (cho cả 3 rule)
        if (other == null) return true;
        if ((int)other.Rank != (int)Rank + 1) return false;

        return rule switch
        {
            TableauRule.AlternateColor => other.IsRed != IsRed,
            TableauRule.SameSuit       => other.Suit == Suit,
            TableauRule.AnySuit        => true,
            _ => false
        };
    }

    public bool CanStackOnFoundation(Card top)
    {
        // Foundation trống: bất kỳ lá nào cũng được đặt vào
        if (top == null) return true;
        // Foundation đã có lá: phải cùng chất và tăng dần 1 bậc
        return top.Suit == Suit && (int)top.Rank == (int)Rank - 1;
    }

    public override string ToString() => $"{Rank} of {Suit}";
}
