using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TeamPaletteTests
    {
        [TestCase(ColorPalette.Standard)]
        [TestCase(ColorPalette.RedGreen)]
        [TestCase(ColorPalette.BlueYellow)]
        public void ForReturnsThePaletteOfThatKind(ColorPalette kind)
        {
            Assert.That(TeamPalette.For(kind).Kind, Is.EqualTo(kind));
        }

        [Test]
        public void ForRejectsUnknownKinds()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TeamPalette.For((ColorPalette)3));
        }

        [Test]
        public void ForWithPalettesPicksThePaletteOfThatKindFromThem()
        {
            var green = new PaletteColor(0f, 1f, 0f);
            var replaced = new TeamPalette(
                ColorPalette.Standard,
                TeamPalette.Standard.Friendly,
                green,
                TeamPalette.Standard.Neutral,
                TeamPalette.Standard.Highlight,
                TeamPalette.Standard.Objective,
                TeamPalette.Standard.Danger,
                TeamPalette.Standard.Contested,
                TeamPalette.Standard.Safe,
                false);
            var palettes = new[] { replaced, TeamPalette.RedGreen, TeamPalette.BlueYellow };

            Assert.That(TeamPalette.For(ColorPalette.Standard, palettes), Is.SameAs(replaced));
            Assert.That(TeamPalette.For(ColorPalette.Standard, palettes).Enemy, Is.EqualTo(green));
            Assert.That(TeamPalette.For(ColorPalette.RedGreen, palettes), Is.SameAs(TeamPalette.RedGreen));
            Assert.That(TeamPalette.For(ColorPalette.Standard, TeamPalette.All), Is.SameAs(TeamPalette.Standard));
        }

        [Test]
        public void ForWithPalettesRejectsAMissingKindAnUnknownKindAndNoList()
        {
            var onlyStandard = new[] { TeamPalette.Standard };

            var missing = Assert.Throws<ArgumentException>(() => TeamPalette.For(ColorPalette.BlueYellow, onlyStandard));
            Assert.That(missing.ParamName, Is.EqualTo("palettes"));
            Assert.That(missing.Message, Does.Contain("BlueYellow"));
            Assert.Throws<ArgumentOutOfRangeException>(() => TeamPalette.For((ColorPalette)3, TeamPalette.All));
            Assert.Throws<ArgumentNullException>(() => TeamPalette.For(ColorPalette.Standard, null));
        }

        [TestCase(ColorPalette.Standard, ColorVisionMode.None)]
        [TestCase(ColorPalette.Standard, ColorVisionMode.Protan)]
        [TestCase(ColorPalette.RedGreen, ColorVisionMode.Deutan)]
        [TestCase(ColorPalette.BlueYellow, ColorVisionMode.Tritan)]
        public void TheDefaultPalettesUseTheirOwnColorsForEveryMode(ColorPalette kind, ColorVisionMode vision)
        {
            var palette = TeamPalette.For(kind);

            Assert.That(palette.ForVision(vision), Is.SameAs(palette));
            Assert.That(palette.HasVision(vision), Is.False);
        }

        [Test]
        public void ForVisionPicksTheColorsOfThatModeAndFallsBackToTheNormalColors()
        {
            var protan = Recolored(TeamPalette.Standard, PaletteColor.FromBytes(230, 159, 0));
            var tritan = Recolored(TeamPalette.Standard, PaletteColor.FromBytes(235, 60, 50));
            var palette = TeamPalette.Standard
                .WithVision(ColorVisionMode.Protan, protan)
                .WithVision(ColorVisionMode.Tritan, tritan);

            Assert.That(palette.ForVision(ColorVisionMode.Protan), Is.SameAs(protan));
            Assert.That(palette.ForVision(ColorVisionMode.Tritan), Is.SameAs(tritan));
            Assert.That(palette.ForVision(ColorVisionMode.Deutan), Is.SameAs(palette), "no deutan colors, so the normal ones");
            Assert.That(palette.ForVision(ColorVisionMode.None), Is.SameAs(palette));
            Assert.That(palette.ForVision(ColorVisionMode.Protan).Enemy, Is.EqualTo(PaletteColor.FromBytes(230, 159, 0)));
            Assert.That(palette.ForVision(ColorVisionMode.Deutan).Enemy, Is.EqualTo(TeamPalette.Standard.Enemy));
            Assert.That(palette.HasVision(ColorVisionMode.Protan), Is.True);
            Assert.That(palette.HasVision(ColorVisionMode.Deutan), Is.False);
            Assert.That(palette.HasVision(ColorVisionMode.None), Is.False);
        }

        [Test]
        public void WithVisionKeepsTheNormalColorsAndLeavesTheOriginalAlone()
        {
            var protan = Recolored(TeamPalette.Standard, PaletteColor.FromBytes(230, 159, 0));

            var palette = TeamPalette.Standard.WithVision(ColorVisionMode.Protan, protan);
            var replaced = palette.WithVision(ColorVisionMode.Protan, TeamPalette.Standard);

            Assert.That(palette.Kind, Is.EqualTo(ColorPalette.Standard));
            Assert.That(palette.Friendly, Is.EqualTo(TeamPalette.Standard.Friendly));
            Assert.That(palette.Enemy, Is.EqualTo(TeamPalette.Standard.Enemy));
            Assert.That(palette.Safe, Is.EqualTo(TeamPalette.Standard.Safe));
            Assert.That(palette.UsesMarks, Is.EqualTo(TeamPalette.Standard.UsesMarks));
            Assert.That(TeamPalette.Standard.HasVision(ColorVisionMode.Protan), Is.False, "the default is not changed");
            Assert.That(replaced.ForVision(ColorVisionMode.Protan), Is.SameAs(TeamPalette.Standard));
            Assert.That(palette.ForVision(ColorVisionMode.Protan), Is.SameAs(protan), "replacing makes a new palette");
        }

        [Test]
        public void ForWithAModePicksThePaletteThenItsModeColors()
        {
            var protan = Recolored(TeamPalette.RedGreen, PaletteColor.FromBytes(213, 94, 0));
            var redGreen = TeamPalette.RedGreen.WithVision(ColorVisionMode.Protan, protan);
            var palettes = new[] { TeamPalette.Standard, redGreen, TeamPalette.BlueYellow };

            Assert.That(TeamPalette.For(ColorPalette.RedGreen, ColorVisionMode.Protan, palettes), Is.SameAs(protan));
            Assert.That(TeamPalette.For(ColorPalette.RedGreen, ColorVisionMode.Deutan, palettes), Is.SameAs(redGreen));
            Assert.That(TeamPalette.For(ColorPalette.Standard, ColorVisionMode.Protan, palettes), Is.SameAs(TeamPalette.Standard));
            Assert.Throws<ArgumentNullException>(() => TeamPalette.For(ColorPalette.Standard, ColorVisionMode.Protan, null));
        }

        [Test]
        public void WithVisionRejectsNoModeAnUnknownModeAnotherKindAndNestedModes()
        {
            var standard = TeamPalette.Standard;
            var nested = standard.WithVision(ColorVisionMode.Deutan, Recolored(standard, PaletteColor.FromBytes(0, 0, 0)));

            var none = Assert.Throws<ArgumentException>(() => standard.WithVision(ColorVisionMode.None, standard));
            var otherKind = Assert.Throws<ArgumentException>(() => standard.WithVision(ColorVisionMode.Protan, TeamPalette.RedGreen));
            var withModes = Assert.Throws<ArgumentException>(() => standard.WithVision(ColorVisionMode.Protan, nested));

            Assert.That(none.ParamName, Is.EqualTo("vision"));
            Assert.That(otherKind.ParamName, Is.EqualTo("colors"));
            Assert.That(otherKind.Message, Does.Contain("RedGreen"));
            Assert.That(withModes.ParamName, Is.EqualTo("colors"));
            Assert.Throws<ArgumentNullException>(() => standard.WithVision(ColorVisionMode.Protan, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => standard.WithVision((ColorVisionMode)9, standard));
            Assert.Throws<ArgumentOutOfRangeException>(() => standard.ForVision((ColorVisionMode)9));
            Assert.Throws<ArgumentOutOfRangeException>(() => standard.HasVision((ColorVisionMode)9));
        }

        [Test]
        public void TheConstructorRejectsAnUnknownKind()
        {
            var c = TeamPalette.Standard;

            Assert.Throws<ArgumentOutOfRangeException>(() => new TeamPalette(
                (ColorPalette)3, c.Friendly, c.Enemy, c.Neutral, c.Highlight, c.Objective, c.Danger, c.Contested, c.Safe, false));
        }

        [Test]
        public void AllListsEveryKindOnceInOrder()
        {
            // Unity の .NET Standard 2.1 には Enum.GetValues<T>() が無いため、非ジェネリック版を使う
#pragma warning disable CA2263
            var kinds = (ColorPalette[])Enum.GetValues(typeof(ColorPalette));
#pragma warning restore CA2263

            Assert.That(TeamPalette.All.Count, Is.EqualTo(kinds.Length));
            for (var i = 0; i < kinds.Length; i++)
            {
                Assert.That(TeamPalette.All[i].Kind, Is.EqualTo(kinds[i]));
            }
        }

        // 今までの見た目 (キャラクターと拠点の青・赤、拠点の中立の灰、頭への命中の赤) を変えない
        [Test]
        public void TheStandardPaletteKeepsTheColorsUsedSoFar()
        {
            var standard = TeamPalette.Standard;

            Assert.That(standard.Friendly, Is.EqualTo(new PaletteColor(0.25f, 0.5f, 1f)));
            Assert.That(standard.Enemy, Is.EqualTo(new PaletteColor(1f, 0.3f, 0.25f)));
            Assert.That(standard.Neutral, Is.EqualTo(new PaletteColor(0.85f, 0.85f, 0.85f)));
            Assert.That(standard.Highlight, Is.EqualTo(PaletteColor.FromBytes(255, 70, 60)));
        }

        // 今までの爆弾の設置場所 (橙と赤)・拠点の競合 (黄)・解除された爆弾 (緑) の色を変えない
        [Test]
        public void TheStandardPaletteKeepsTheObjectiveColorsUsedSoFar()
        {
            var standard = TeamPalette.Standard;

            Assert.That(standard.Objective, Is.EqualTo(new PaletteColor(1f, 0.65f, 0.1f)));
            Assert.That(standard.Danger, Is.EqualTo(new PaletteColor(1f, 0.15f, 0.1f)));
            Assert.That(standard.Contested, Is.EqualTo(new PaletteColor(1f, 0.82f, 0.31f)));
            Assert.That(standard.Safe, Is.EqualTo(new PaletteColor(0.2f, 0.8f, 0.3f)));
        }

        // rts のミニマップと仮の形の陣営の色 (青・赤・黄・緑・紫・橙) を変えない
        [Test]
        public void TheStandardSidesKeepTheFactionColorsUsedSoFar()
        {
            Assert.That(TeamPalette.Standard.Sides, Is.EqualTo(new[]
            {
                new PaletteColor(0.2f, 0.5f, 0.95f),
                new PaletteColor(0.9f, 0.28f, 0.22f),
                new PaletteColor(0.95f, 0.85f, 0.2f),
                new PaletteColor(0.3f, 0.85f, 0.4f),
                new PaletteColor(0.75f, 0.4f, 0.9f),
                new PaletteColor(0.95f, 0.55f, 0.15f),
            }));
        }

        [TestCase(ColorPalette.Standard)]
        [TestCase(ColorPalette.RedGreen)]
        [TestCase(ColorPalette.BlueYellow)]
        public void EverySideHasItsOwnColorAndTheListRepeats(ColorPalette kind)
        {
            var palette = TeamPalette.For(kind);

            Assert.That(palette.Sides.Count, Is.EqualTo(6));
            Assert.That(palette.Sides, Is.Unique);
            Assert.That(palette.SideColor(0), Is.EqualTo(palette.Sides[0]));
            Assert.That(palette.SideColor(6), Is.EqualTo(palette.Sides[0]));
            Assert.That(palette.SideColor(7), Is.EqualTo(palette.Sides[1]));
            Assert.Throws<ArgumentOutOfRangeException>(() => palette.SideColor(-1));
        }

        [Test]
        public void APaletteWithoutSidesUsesTheFriendlyAndEnemyColors()
        {
            var green = new PaletteColor(0f, 1f, 0f);
            var palette = Recolored(TeamPalette.Standard, green);

            Assert.That(palette.Sides, Is.EqualTo(new[] { palette.Friendly, green }));
            Assert.That(palette.SideColor(1), Is.EqualTo(green));
            Assert.That(palette.SideColor(2), Is.EqualTo(palette.Friendly));
        }

        [Test]
        public void TheSidesAreCopiedAndMustNotBeEmpty()
        {
            var c = TeamPalette.Standard;
            var sides = new[] { new PaletteColor(1f, 0f, 0f), new PaletteColor(0f, 0f, 1f) };
            var palette = new TeamPalette(c.Kind, c.Friendly, c.Enemy, c.Neutral, c.Highlight, c.Objective, c.Danger, c.Contested, c.Safe, false, sides);
            sides[0] = new PaletteColor(0f, 1f, 0f);

            Assert.That(palette.SideColor(0), Is.EqualTo(new PaletteColor(1f, 0f, 0f)));
            var e = Assert.Throws<ArgumentException>(() => new TeamPalette(
                c.Kind, c.Friendly, c.Enemy, c.Neutral, c.Highlight, c.Objective, c.Danger, c.Contested, c.Safe, false, Array.Empty<PaletteColor>()));
            Assert.That(e.ParamName, Is.EqualTo("sides"));
        }

        [Test]
        public void ColorVisionColorsKeepTheirOwnSides()
        {
            var standard = TeamPalette.Standard;
            var vision = Recolored(standard, new PaletteColor(0f, 1f, 0f));
            var withVision = standard.WithVision(ColorVisionMode.Protan, vision);

            Assert.That(withVision.Sides, Is.EqualTo(standard.Sides));
            Assert.That(withVision.ForVision(ColorVisionMode.Protan).Sides, Is.EqualTo(vision.Sides));
        }

        // 同じ画面に並ぶ色の組。爆弾と設置場所 (目的の物・危険・解除済み) と、拠点の輪 (競合とチームと中立)
        private static readonly string[][] _sideBySide =
        {
            new[] { "Objective", "Danger" },
            new[] { "Objective", "Safe" },
            new[] { "Danger", "Safe" },
            new[] { "Contested", "Friendly" },
            new[] { "Contested", "Enemy" },
            new[] { "Contested", "Neutral" },
        };

        private const float _minimumDifference = 0.15f;

        // 1 型・2 型色覚では赤と緑の差が見えないので、明るさか青と黄の軸で離れていないと区別できない
        [TestCase(ColorPalette.Standard)]
        [TestCase(ColorPalette.RedGreen)]
        [TestCase(ColorPalette.BlueYellow)]
        public void TheNewColorsAreNotToldApartByRedAndGreenAlone(ColorPalette kind)
        {
            var palette = TeamPalette.For(kind);

            foreach (var pair in _sideBySide)
            {
                var a = RoleColor(palette, pair[0]);
                var b = RoleColor(palette, pair[1]);
                var lightness = Math.Abs(Luminance(a) - Luminance(b));
                var blueYellow = Math.Abs(BlueYellowAxis(a) - BlueYellowAxis(b));

                Assert.That(
                    lightness >= _minimumDifference || blueYellow >= _minimumDifference,
                    Is.True,
                    kind + ": " + pair[0] + " and " + pair[1] + " differ only in red and green (lightness " + lightness + ", blue-yellow " + blueYellow + ")");
            }
        }

        // 3 型色覚では青と黄の差が見えないので、明るさか赤と緑の軸で離れていないと区別できない
        [Test]
        public void BlueYellowDoesNotTellTheNewColorsApartByBlueAndYellowAlone()
        {
            var palette = TeamPalette.BlueYellow;

            foreach (var pair in _sideBySide)
            {
                var a = RoleColor(palette, pair[0]);
                var b = RoleColor(palette, pair[1]);
                var lightness = Math.Abs(Luminance(a) - Luminance(b));
                var redGreen = Math.Abs(RedGreenAxis(a) - RedGreenAxis(b));

                Assert.That(
                    lightness >= _minimumDifference || redGreen >= _minimumDifference,
                    Is.True,
                    pair[0] + " and " + pair[1] + " differ only in blue and yellow (lightness " + lightness + ", red-green " + redGreen + ")");
            }
        }

        [TestCase(ColorPalette.RedGreen)]
        [TestCase(ColorPalette.BlueYellow)]
        public void AccessiblePalettesChangeTheNewColorsFromStandard(ColorPalette kind)
        {
            var palette = TeamPalette.For(kind);
            var standard = TeamPalette.Standard;

            Assert.That(palette.Objective, Is.Not.EqualTo(standard.Objective));
            Assert.That(palette.Danger, Is.Not.EqualTo(standard.Danger));
            Assert.That(palette.Contested, Is.Not.EqualTo(standard.Contested));
            Assert.That(palette.Safe, Is.Not.EqualTo(standard.Safe));
        }

        private static TeamPalette Recolored(TeamPalette palette, PaletteColor enemy)
        {
            return new TeamPalette(
                palette.Kind,
                palette.Friendly,
                enemy,
                palette.Neutral,
                palette.Highlight,
                palette.Objective,
                palette.Danger,
                palette.Contested,
                palette.Safe,
                true);
        }

        private static PaletteColor RoleColor(TeamPalette palette, string role)
        {
            switch (role)
            {
                case "Objective":
                    return palette.Objective;
                case "Danger":
                    return palette.Danger;
                case "Safe":
                    return palette.Safe;
                case "Contested":
                    return palette.Contested;
                case "Friendly":
                    return palette.Friendly;
                case "Enemy":
                    return palette.Enemy;
                case "Neutral":
                    return palette.Neutral;
                default:
                    throw new ArgumentOutOfRangeException(nameof(role), role, "unknown role");
            }
        }

        // Rec. 709 の重み。ガンマを外さずに近似する
        private static float Luminance(PaletteColor color)
        {
            return (0.2126f * color.R) + (0.7152f * color.G) + (0.0722f * color.B);
        }

        private static float BlueYellowAxis(PaletteColor color)
        {
            return color.B - ((color.R + color.G) * 0.5f);
        }

        private static float RedGreenAxis(PaletteColor color)
        {
            return color.R - color.G;
        }

        [Test]
        public void RedGreenMakesTheTeamsBlueAndOrange()
        {
            var palette = TeamPalette.RedGreen;

            Assert.That(palette.Friendly.B, Is.GreaterThan(palette.Friendly.R), "blue");
            Assert.That(palette.Enemy.R, Is.GreaterThan(palette.Enemy.G), "orange");
            Assert.That(palette.Enemy.G, Is.GreaterThan(palette.Enemy.B), "orange");
        }

        [TestCase(ColorPalette.Standard)]
        [TestCase(ColorPalette.RedGreen)]
        [TestCase(ColorPalette.BlueYellow)]
        public void EveryRoleHasItsOwnColor(ColorPalette kind)
        {
            var palette = TeamPalette.For(kind);

            Assert.That(palette.Friendly, Is.Not.EqualTo(palette.Enemy));
            Assert.That(palette.Friendly, Is.Not.EqualTo(palette.Neutral));
            Assert.That(palette.Enemy, Is.Not.EqualTo(palette.Neutral));
            Assert.That(palette.Highlight, Is.Not.EqualTo(palette.Neutral));
            Assert.That(palette.Objective, Is.Not.EqualTo(palette.Danger));
            Assert.That(palette.Objective, Is.Not.EqualTo(palette.Safe));
            Assert.That(palette.Danger, Is.Not.EqualTo(palette.Safe));
            Assert.That(palette.Contested, Is.Not.EqualTo(palette.Friendly));
            Assert.That(palette.Contested, Is.Not.EqualTo(palette.Enemy));
            Assert.That(palette.Contested, Is.Not.EqualTo(palette.Neutral));
        }

        [TestCase(Team.Alpha, Team.Alpha, TeamRelation.Friendly)]
        [TestCase(Team.Bravo, Team.Bravo, TeamRelation.Friendly)]
        [TestCase(Team.Alpha, Team.Bravo, TeamRelation.Enemy)]
        [TestCase(Team.Bravo, Team.Alpha, TeamRelation.Enemy)]
        public void RelationComparesWithTheViewersTeam(Team team, Team viewer, TeamRelation expected)
        {
            Assert.That(TeamPalette.RelationOf(team, viewer), Is.EqualTo(expected));
        }

        [Test]
        public void NoOwnerIsNeutral()
        {
            Assert.That(TeamPalette.RelationOf(null, Team.Alpha), Is.EqualTo(TeamRelation.Neutral));
            Assert.That(TeamPalette.RelationOf(null, null), Is.EqualTo(TeamRelation.Neutral));
        }

        // 観戦だけで自分のチームが無くても、2 チームの色は分ける
        [Test]
        public void WithoutAViewerAlphaIsFriendlyAndBravoIsEnemy()
        {
            Assert.That(TeamPalette.RelationOf(Team.Alpha, null), Is.EqualTo(TeamRelation.Friendly));
            Assert.That(TeamPalette.RelationOf(Team.Bravo, null), Is.EqualTo(TeamRelation.Enemy));
        }

        [Test]
        public void ColorOfPicksTheColorOfTheRelation()
        {
            var palette = TeamPalette.RedGreen;

            Assert.That(palette.ColorOf(TeamRelation.Friendly), Is.EqualTo(palette.Friendly));
            Assert.That(palette.ColorOf(TeamRelation.Enemy), Is.EqualTo(palette.Enemy));
            Assert.That(palette.ColorOf(TeamRelation.Neutral), Is.EqualTo(palette.Neutral));
            Assert.That(palette.ColorOf(Team.Bravo, Team.Bravo), Is.EqualTo(palette.Friendly));
            Assert.That(palette.ColorOf(Team.Bravo, Team.Alpha), Is.EqualTo(palette.Enemy));
            Assert.That(palette.ColorOf(null, Team.Alpha), Is.EqualTo(palette.Neutral));
            Assert.Throws<ArgumentOutOfRangeException>(() => palette.ColorOf((TeamRelation)3));
        }

        [Test]
        public void TheStandardPaletteHasNoMarks()
        {
            Assert.That(TeamPalette.Standard.UsesMarks, Is.False);
            Assert.That(TeamPalette.Standard.MarkOf(TeamRelation.Friendly), Is.Empty);
            Assert.That(TeamPalette.Standard.MarkOf(TeamRelation.Enemy), Is.Empty);
            Assert.That(TeamPalette.Standard.NameplateText(TeamRelation.Enemy, "P3"), Is.EqualTo("P3"));
        }

        // 色を見分けにくい人向けの組は、色だけに頼らず形でも敵味方を分ける
        [TestCase(ColorPalette.RedGreen)]
        [TestCase(ColorPalette.BlueYellow)]
        public void AccessiblePalettesMarkFriendsWithADiamondAndEnemiesWithATriangle(ColorPalette kind)
        {
            var palette = TeamPalette.For(kind);

            Assert.That(palette.UsesMarks, Is.True);
            Assert.That(palette.MarkOf(TeamRelation.Friendly), Is.EqualTo("◆"));
            Assert.That(palette.MarkOf(TeamRelation.Enemy), Is.EqualTo("▲"));
            Assert.That(palette.MarkOf(TeamRelation.Neutral), Is.Empty);
            Assert.That(palette.NameplateText(TeamRelation.Friendly, "P2"), Is.EqualTo("◆ P2"));
            Assert.That(palette.NameplateText(TeamRelation.Enemy, "P3"), Is.EqualTo("▲ P3"));
            Assert.That(palette.NameplateText(TeamRelation.Enemy, null), Is.EqualTo("▲ "));
        }

        [Test]
        public void ThePassedMarksAreShownOnTheNameplateAndKeptForColorVision()
        {
            var c = TeamPalette.RedGreen;
            var palette = new TeamPalette(
                c.Kind, c.Friendly, c.Enemy, c.Neutral, c.Highlight, c.Objective, c.Danger, c.Contested, c.Safe, true, null, "●", "✕");
            var withVision = palette.WithVision(ColorVisionMode.Protan, Recolored(palette, new PaletteColor(0f, 1f, 0f)));

            Assert.That(palette.MarkOf(TeamRelation.Friendly), Is.EqualTo("●"));
            Assert.That(palette.NameplateText(TeamRelation.Enemy, "P3"), Is.EqualTo("✕ P3"));
            Assert.That(withVision.EnemyMark, Is.EqualTo("✕"), "adding colors for a mode keeps the palette's own marks");
        }

        [Test]
        public void LeftOutMarksAreTheDefaultsAndEmptyOrSameMarksAreRejected()
        {
            var c = TeamPalette.RedGreen;
            var palette = new TeamPalette(c.Kind, c.Friendly, c.Enemy, c.Neutral, c.Highlight, c.Objective, c.Danger, c.Contested, c.Safe, true);

            Assert.That(palette.FriendlyMark, Is.EqualTo(TeamPalette.DefaultFriendlyMark));
            Assert.That(palette.EnemyMark, Is.EqualTo(TeamPalette.DefaultEnemyMark));
            var empty = Assert.Throws<ArgumentException>(() => new TeamPalette(
                c.Kind, c.Friendly, c.Enemy, c.Neutral, c.Highlight, c.Objective, c.Danger, c.Contested, c.Safe, true, null, string.Empty, "✕"));
            var same = Assert.Throws<ArgumentException>(() => new TeamPalette(
                c.Kind, c.Friendly, c.Enemy, c.Neutral, c.Highlight, c.Objective, c.Danger, c.Contested, c.Safe, true, null, "●", "●"));
            Assert.That(empty.ParamName, Is.EqualTo("friendlyMark"));
            Assert.That(same.ParamName, Is.EqualTo("enemyMark"));
        }

        [Test]
        public void PaletteColorRejectsComponentsOutsideZeroToOne()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PaletteColor(-0.1f, 0f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PaletteColor(0f, 1.1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PaletteColor(0f, 0f, float.NaN));
        }

        [Test]
        public void PaletteColorFromBytesScalesTo255()
        {
            var color = PaletteColor.FromBytes(255, 0, 51);

            Assert.That(color.R, Is.EqualTo(1f));
            Assert.That(color.G, Is.EqualTo(0f));
            Assert.That(color.B, Is.EqualTo(0.2f).Within(1e-6f));
        }
    }
}
