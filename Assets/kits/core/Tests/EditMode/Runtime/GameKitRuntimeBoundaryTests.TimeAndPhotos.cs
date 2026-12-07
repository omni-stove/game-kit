using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] TimeAndPhotoTypes =
        {
            typeof(TimeScaleArbiter),
            typeof(IPauseState),
            typeof(IPhotoCapture),
            typeof(ScreenshotPhotoCapture),
            typeof(SaveThumbnailCapture),
            typeof(PhotoModeCamera),
            typeof(DeathCamView),
            typeof(ICameraBorrowRig),
            typeof(StandInCameraRig),
            typeof(CameraWallCheck),
        };

        [Test]
        public void TimeScaleAndPhotosTakeNoShooterType()
        {
            foreach (var type in TimeAndPhotoTypes)
            {
                var signatures = type.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType)
                    .Concat(type.GetMethods().SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)))
                    .Concat(type.GetProperties().Select(p => p.PropertyType));

                Assert.That(signatures.Select(t => t.Namespace ?? string.Empty), Has.None.StartsWith("Shooter"), type.Name);
            }
        }

        [Test]
        public void PhotosKeepTheirPlaceAndNamesFromTheShooterKit()
        {
            Assert.That(ScreenshotPhotoCapture.FolderName, Is.EqualTo("Photos"));
            Assert.That(ScreenshotPhotoCapture.FilePrefix, Is.EqualTo("photo_"));
            Assert.That(ScreenshotPhotoCapture.FileExtension, Is.EqualTo(".png"));
        }
    }
}
