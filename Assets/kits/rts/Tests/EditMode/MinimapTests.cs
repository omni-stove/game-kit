using GameKit.Core;
using GameKit.Navigation;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;
using FactionSpec = Rts.Core.FactionSpec;

namespace Rts.Tests
{
    public sealed class MinimapTests
    {
        [Test]
        public void TheTopRowOfTheMapIsTheTopRowOfPixels()
        {
            Assert.That(MinimapPaint.PixelIndex(16, 8, new Cell(0, 0)), Is.EqualTo(7 * 16));
            Assert.That(MinimapPaint.PixelIndex(16, 8, new Cell(15, 7)), Is.EqualTo(15));
        }

        [Test]
        public void TheMinimapIsPlacedByTheViewData()
        {
            var view = new ViewSpec(minimapSize: 0.5f, minimapMargin: 20f);
            var rect = GridMinimap.Place(view.Minimap, new Vector2(800f, 600f), new MapFrame(16, 8));

            Assert.That(rect.x, Is.EqualTo(20f));
            Assert.That(rect.y, Is.EqualTo(20f));
            Assert.That(rect.width, Is.EqualTo(300f).Within(1e-3f));
            Assert.That(rect.height, Is.EqualTo(150f).Within(1e-3f));
        }

        [Test]
        public void ThePictureShowsFactionsSitesAndFogButNoHiddenEnemies()
        {
            var match = TestMatches.NewMatch(new[] { new LandmarkSpec("mark", new Cell(10, 0), "まーく") });
            var minimap = new GridMinimap(TestMatches.Width, TestMatches.Height);
            try
            {
                MinimapPaint.Repaint(minimap, match, FactionSpec.BlueId);

                Color32 blue = Palette.FactionColors[0];
                Color32 red = Palette.FactionColors[1];
                Color32 fog = LookColors.DefaultFog;
                Assert.That(MinimapPaint.PixelAt(minimap, new Cell(1, 1)), Is.EqualTo(blue));
                Assert.That(MinimapPaint.PixelAt(minimap, new Cell(4, 2)), Is.EqualTo(blue));
                Assert.That(MinimapPaint.PixelAt(minimap, new Cell(8, 4)), Is.EqualTo(red));
                Assert.That(MinimapPaint.PixelAt(minimap, TestMatches.SiteCell), Is.EqualTo((Color32)LookColors.DefaultSite));
                Assert.That(MinimapPaint.PixelAt(minimap, new Cell(14, 1)), Is.EqualTo(fog));
                Assert.That(MinimapPaint.PixelAt(minimap, new Cell(14, 6)), Is.EqualTo(fog));
                Assert.That(MinimapPaint.PixelAt(minimap, new Cell(10, 0)), Is.EqualTo((Color32)LookColors.DefaultLandmark));
                Assert.That(minimap.Texture.width, Is.EqualTo(TestMatches.Width));
                Assert.That(minimap.Texture.GetPixels32()[MinimapPaint.PixelIndex(TestMatches.Width, TestMatches.Height, new Cell(8, 4))], Is.EqualTo(red));
            }
            finally
            {
                minimap.Dispose();
            }

            Assert.That(minimap.Texture, Is.Null);
        }

        [Test]
        public void TheMinimapTakesItsColorsFromTheLook()
        {
            var match = TestMatches.NewMatch(new[] { new LandmarkSpec("mark", new Cell(10, 0), "まーく") });
            var colors = new LookColors(
                terrain: new[] { Color.gray }, fog: Color.black, exploredShade: 0.5f, site: Color.yellow, landmark: Color.magenta);
            var minimap = new GridMinimap(TestMatches.Width, TestMatches.Height);
            try
            {
                MinimapPaint.Repaint(minimap, match, FactionSpec.BlueId, colors);

                Assert.That(MinimapPaint.PixelAt(minimap, TestMatches.SiteCell), Is.EqualTo((Color32)Color.yellow));
                Assert.That(MinimapPaint.PixelAt(minimap, new Cell(14, 6)), Is.EqualTo((Color32)Color.black));
                Assert.That(MinimapPaint.PixelAt(minimap, new Cell(10, 0)), Is.EqualTo((Color32)Color.magenta));
                Assert.That(MinimapPaint.PixelAt(minimap, new Cell(5, 2)), Is.EqualTo((Color32)Color.gray), "every terrain takes the only color");
            }
            finally
            {
                minimap.Dispose();
            }
        }

        [Test]
        public void TheFactionColorsFollowThePaletteInTheSettings()
        {
            var before = AppliedControlSettings.Current;
            var match = TestMatches.NewMatch();
            var minimap = new GridMinimap(TestMatches.Width, TestMatches.Height);
            try
            {
                AppliedControlSettings.Apply(before.WithPalette(ColorPalette.RedGreen));
                MinimapPaint.Repaint(minimap, match, FactionSpec.BlueId);

                Assert.That(Palette.Teams, Is.SameAs(TeamPalette.RedGreen));
                Assert.That(Palette.Faction(match.Game, FactionSpec.BlueId), Is.EqualTo(TeamPalette.RedGreen.Sides[0].ToUnity()));
                Assert.That(MinimapPaint.PixelAt(minimap, new Cell(1, 1)), Is.EqualTo((Color32)TeamPalette.RedGreen.Sides[0].ToUnity()));

                AppliedControlSettings.Apply(before.WithPalette(ColorPalette.Standard));

                Assert.That(Palette.Faction(match.Game, FactionSpec.BlueId), Is.EqualTo(TeamPalette.Standard.Sides[0].ToUnity()));
            }
            finally
            {
                AppliedControlSettings.Apply(before);
                minimap.Dispose();
            }
        }

        // 陣営の色は core の色の組の並びから取り、今までの青・赤などを変えない。
        [Test]
        public void TheFactionColorsComeFromTheCoreTeamPalette()
        {
            var standard = Palette.FactionColorsOf(TeamPalette.Standard);
            Assert.That(standard.Length, Is.EqualTo(TeamPalette.Standard.Sides.Count));
            Assert.That(standard[0], Is.EqualTo(new Color(0.2f, 0.5f, 0.95f)));
            Assert.That(standard[1], Is.EqualTo(new Color(0.9f, 0.28f, 0.22f)));

            var match = TestMatches.NewMatch();
            var redGreen = TeamPalette.RedGreen;
            Assert.That(Palette.Faction(redGreen, match.Game, FactionSpec.BlueId), Is.EqualTo(redGreen.Sides[0].ToUnity()));
            Assert.That(Palette.Faction(redGreen, match.Game, FactionSpec.RedId), Is.EqualTo(redGreen.Sides[1].ToUnity()));
        }

        [Test]
        public void TheViewSpecHandsTheCameraAndMinimapDataToCore()
        {
            var view = new ViewSpec(panSpeed: 3f, pitch: 70f, minimapSize: 0.1f);

            Assert.That(view.Camera.PanSpeed, Is.EqualTo(3f));
            Assert.That(view.Camera.Pitch, Is.EqualTo(70f));
            Assert.That(view.Camera.StartDistance, Is.EqualTo(OverheadCameraSpec.DefaultStartDistance));
            Assert.That(view.Minimap.Size, Is.EqualTo(0.1f));
            Assert.That(view.Minimap.Margin, Is.EqualTo(GridMinimapSpec.DefaultMargin));
            Assert.That(view.PanSpeed, Is.EqualTo(3f));
            Assert.That(view.MinimapSize, Is.EqualTo(0.1f));
        }
    }
}
