using System;
using System.Collections.Generic;
using System.Linq;
using SquishyBump.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SquishyBump.UI.Menus
{
    /// <summary>
    /// SB-91: the end-of-game WINNER page (design "[Demo]"): lobby photo and podiums behind the WINNER frame, and on each
    /// podium the ranked fighter's 3D model, medal and score card. All boxes are pixels of the 1920x1080 design.
    /// </summary>
    public sealed partial class MatchOverlay
    {
        /// <summary>Fighter prefabs by roster slot; only their visual model is copied. Without them the podiums have no model.</summary>
        public GameObject[] FighterPrefabs { get; set; }
        private RectTransform nextSlot;

        private static readonly Vector2 Sheet = new(1920, 1080);
        private static readonly Color Lilac = new(0.655f, 0.545f, 0.937f);
        private static readonly Color CardText = new(0.02f, 0.72f, 0.62f), CardShadow = new(0.06f, 0.37f, 0.36f);

        // Podium order 1st, 2nd, 3rd (on screen: 2 - 1 - 3). Model = feet point and height.
        private static readonly (Vector2 feet, float height, Rect medal, Rect card)[] Podiums =
        {
            (new(963, 497), 245, Rect.MinMaxRect(730, 405, 868, 590), Rect.MinMaxRect(788, 585, 1145, 712)),
            (new(478, 537), 225, Rect.MinMaxRect(250, 478, 382, 612), Rect.MinMaxRect(320, 606, 641, 718)),
            (new(1442, 540), 210, Rect.MinMaxRect(1226, 470, 1354, 600), Rect.MinMaxRect(1273, 608, 1612, 723)),
        };

        private void BuildWinnerPage(IReadOnlyList<MatchStanding> standings, Func<ulong, string> label, Func<ulong, int> fruit, bool showScore)
        {
            winnerLayout = true;
            var page = NewResultPage();
            var backdrop = page.gameObject.AddComponent<Image>();
            backdrop.color = Lilac;
            backdrop.raycastTarget = false;
            var stage = UiFactory.Layer(page, "Winner stage");
            var fit = stage.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = Sheet.x / Sheet.y;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            UiFactory.FullScreen(stage, "winner_bg");
            UiFactory.FullScreen(stage, "frame_winner");

            var top = standings.Where(s => s.Rank <= 3).OrderBy(s => s.Rank).Take(3).ToArray();
            if (FighterPrefabs is { Length: > 0 })
            {
                var models = UiFactory.Layer(stage, "Models").gameObject.AddComponent<WinnerModels>();
                for (var i = 0; i < top.Length; i++)
                    models.Add(FighterPrefabs[Mathf.Abs(fruit(top[i].FighterId)) % FighterPrefabs.Length], i,
                        Podiums[i].feet, Podiums[i].height);
            }

            for (var i = 0; i < top.Length; i++)
            {
                var s = top[i];
                var (_, _, medalBox, box) = Podiums[i];
                var medal = Box(stage, "medal_" + s.Rank, medalBox);
                medal.preserveAspect = true;
                var card = Box(stage, "plate", box);
                card.name = $"Podium {s.Rank}";
                UiFactory.Slice(card, "plate", 1f);
                var avatar = UiFactory.Place(card.transform, Avatar(fruit(s.FighterId)), new Vector2(0, 0.5f),
                    new Vector2(26, 5), new Vector2(82, 82));
                avatar.name = "Avatar";
                CardLabel(card.transform, label(s.FighterId).ToUpperInvariant(), 30, showScore ? 0.52f : 0.3f, showScore ? 0.9f : 0.7f);
                if (showScore) CardLabel(card.transform, $"SCORE: {s.Points}", 38, 0.1f, 0.54f);
            }
            nextSlot = UiFactory.PxRect(stage, "Next slot", Sheet, 827, 725, 1066, 930);
        }

        private static Image Box(Transform stage, string sprite, Rect px)
        {
            var image = UiFactory.PxRect(stage, sprite, Sheet, px.xMin, px.yMin, px.xMax, px.yMax).gameObject.AddComponent<Image>();
            image.sprite = UiFactory.Kit(sprite);
            image.raycastTarget = false;
            return image;
        }

        // Right of the avatar; y0..y1 are fractions of the card height.
        private static Text CardLabel(Transform card, string caption, int size, float y0, float y1)
        {
            var text = UiFactory.Label(card, caption, size);
            text.color = CardText;
            text.resizeTextForBestFit = true; // long names and scores shrink instead of leaving the card
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = size;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = CardShadow;
            shadow.effectDistance = new Vector2(2, -3);
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0, y0);
            rect.anchorMax = new Vector2(1, y1);
            rect.offsetMin = new Vector2(116, 0);
            rect.offsetMax = new Vector2(-20, 0);
            return text;
        }
    }
}
