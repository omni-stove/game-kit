using GameKit.Core;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;

namespace Shooter.Tests.EditMode
{
    public sealed class DamageFeedbackCatalogLowHealthTests
    {
        [Test]
        public void TheHudWarningStartsAtTheCatalogsLowHealthThreshold()
        {
            var catalog = ScriptableObject.CreateInstance<DamageFeedbackCatalog>();
            try
            {
                catalog.SetSettings(new DamageFeedbackSettings(0.8f, 50f, 0.8f, 0.4f, 0.35f, 0.7f));
                var model = new HudModel();
                model.MatchHud.SetHealth(40, 100);

                DamageFeedbackCatalog.ApplyLowHealthRatio(model.MatchHud, catalog);

                Assert.That(model.MatchHud.LowHealthRatio, Is.EqualTo(0.4f));
                Assert.That(model.IsHealthLow, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void WithoutACatalogTheHudUsesTheDefaultThreshold()
        {
            var hud = new MatchHud { LowHealthRatio = 0.5f };

            DamageFeedbackCatalog.ApplyLowHealthRatio(hud, null);

            Assert.That(hud.LowHealthRatio, Is.EqualTo(DamageFeedbackSettings.Default.LowHealthThreshold));
        }
    }
}
