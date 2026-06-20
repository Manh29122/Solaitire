using System.Collections;
using UnityEngine;

public class AutoComplete : MonoBehaviour
{
    [Tooltip("Delay between each auto-move animation in seconds")]
    public float moveDelay = 0.08f;

    // Returns true if the board state is eligible for auto-complete
    // (all tableau cards are face-up, stockpile and waste are empty)
    public bool CanAutoComplete(Pile[] tableaux, Pile stockpile, Pile waste)
    {
        if (stockpile.CardCount > 0 || waste.CardCount > 0) return false;
        foreach (var t in tableaux)
            for (int i = 0; i < t.CardCount; i++)
                if (!t.GetCard(i).IsFaceUp) return false;
        return true;
    }

    public void Run(Pile[] tableaux, Pile waste, Pile[] foundations, UndoManager undo)
    {
        StartCoroutine(AutoCompleteRoutine(tableaux, waste, foundations, undo));
    }

    private IEnumerator AutoCompleteRoutine(Pile[] tableaux, Pile waste, Pile[] foundations, UndoManager undo)
    {
        bool moved = true;
        while (moved)
        {
            moved = false;
            // Try waste first, then each tableau
            var sources = new System.Collections.Generic.List<Pile> { waste };
            sources.AddRange(tableaux);

            foreach (var source in sources)
            {
                if (source.CardCount == 0) continue;
                Card top = source.TopCard;
                foreach (var foundation in foundations)
                {
                    if (foundation.CanAccept(top, false))
                    {
                        GameManager.Instance.MoveCards(source, source.CardCount - 1, foundation, recordUndo: false);
                        moved = true;
                        yield return new WaitForSeconds(moveDelay);
                        break;
                    }
                }
                if (moved) break;
            }
        }

        GameManager.Instance.CheckWin();
    }
}
