using System;
using System.Collections.Generic;

namespace Neokteo.Core
{
    /// <summary>덱, 손패, 버림, 소멸 더미 관리</summary>
    public sealed class Deck
    {
        readonly List<CardDef> drawPile = new List<CardDef>();
        readonly List<CardDef> discardPile = new List<CardDef>();
        readonly List<CardDef> hand = new List<CardDef>();
        readonly List<CardDef> exhaustPile = new List<CardDef>();
        readonly Random rng;

        public IReadOnlyList<CardDef> Hand => hand;
        public int DrawCount => drawPile.Count;
        public int DiscardCount => discardPile.Count;
        public int ExhaustCount => exhaustPile.Count;

        /// <summary>카드를 모두 뽑을 더미에 넣고 섞는다. 받은 목록은 바꾸지 않는다.</summary>
        public Deck(IEnumerable<CardDef> cards, Random rng)
        {
            this.rng = rng;
            drawPile.AddRange(cards);
            Shuffle(drawPile, 0, rng);
        }

        /// <summary>카드를 count장 뽑는다. 뽑을 더미가 비면 버림 더미를 섞어 채운다. 손패가 maxHand장이면 더 뽑지 않는다.</summary>
        /// <returns>실제로 뽑은 장수</returns>
        public int Draw(int count, int maxHand = int.MaxValue)
        {
            int drawn = 0;
            for (int i = 0; i < count; i++)
            {
                if (hand.Count >= maxHand) break;
                if (drawPile.Count == 0)
                {
                    if (discardPile.Count == 0) break;
                    drawPile.AddRange(discardPile);
                    discardPile.Clear();
                    Shuffle(drawPile, 0, rng);
                }
                int last = drawPile.Count - 1;
                hand.Add(drawPile[last]);
                drawPile.RemoveAt(last);
                drawn++;
            }
            return drawn;
        }

        /// <summary>손패의 카드를 내서 버림(또는 소멸) 더미로 보낸다.</summary>
        public void Play(int handIndex, bool exhaust)
        {
            var card = hand[handIndex];
            hand.RemoveAt(handIndex);
            if (exhaust) exhaustPile.Add(card);
            else discardPile.Add(card);
        }

        /// <summary>카드를 손패에 바로 넣는다 (이번 전투에만 있는 카드. 전투가 끝나면 사라진다)</summary>
        public void AddToHand(CardDef card)
        {
            hand.Add(card);
        }

        /// <summary>남은 손패를 모두 버림 더미로 보낸다 (턴 끝).</summary>
        public void DiscardHand()
        {
            discardPile.AddRange(hand);
            hand.Clear();
        }

        /// <summary>from번째부터 끝까지 고르게 섞는다 (피셔-예이츠). 같은 시드의 rng면 같은 순서가 나온다. 넋이 카드를 섞을 때도 쓴다.</summary>
        internal static void Shuffle<T>(IList<T> list, int from, Random rng)
        {
            for (int i = list.Count - 1; i > from; i--)
            {
                int j = rng.Next(from, i + 1);
                var tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
