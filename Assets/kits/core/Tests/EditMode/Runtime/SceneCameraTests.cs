using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class SceneCameraTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var made in _made)
            {
                UnityObjects.DestroySafely(made);
            }

            _made.Clear();
        }

        [Test]
        public void AWiredCameraIsUsedAsItIs()
        {
            var wired = Keep(new GameObject("SceneCameraTests.Wired").AddComponent<Camera>());

            var camera = SceneCamera.Ensure(wired, withListener: true);

            Assert.That(camera, Is.SameAs(wired));
            Assert.That(wired.GetComponent<AudioListener>(), Is.Null, "a wired camera keeps whatever listener the scene gave it");
        }

        [Test]
        public void TheMainCameraIsUsedWhenNothingIsWired()
        {
            var main = Keep(new GameObject("SceneCameraTests.Main").AddComponent<Camera>());
            main.tag = "MainCamera";

            var camera = SceneCamera.Ensure(null);

            Assert.That(camera, Is.SameAs(Camera.main));
            Assert.That(camera.GetComponent<AudioListener>(), Is.Null);
        }

        [Test]
        public void ACameraIsMadeWithAListenerWhenTheSceneHasNone()
        {
            var main = Camera.main;
            if (main != null)
            {
                // テストを流すシーンにカメラがあると作らないので、その間だけタグを外す。
                main.tag = "Untagged";
            }

            try
            {
                var camera = Keep(SceneCamera.Ensure(null, withListener: true, objectName: "SceneCameraTests.Made"));

                Assert.That(camera, Is.Not.Null);
                Assert.That(camera.gameObject.name, Is.EqualTo("SceneCameraTests.Made"));
                Assert.That(camera.GetComponent<AudioListener>(), Is.Not.Null);
                Assert.That(SceneCamera.Ensure(camera, withListener: true).GetComponents<AudioListener>(), Has.Length.EqualTo(1));

                var plain = Keep(SceneCamera.Ensure(null, objectName: string.Empty));
                Assert.That(plain.gameObject.name, Is.EqualTo(SceneCamera.DefaultObjectName));
                Assert.That(plain.GetComponent<AudioListener>(), Is.Null);
            }
            finally
            {
                if (main != null)
                {
                    main.tag = "MainCamera";
                }
            }
        }

        private Camera Keep(Camera camera)
        {
            _made.Add(camera.gameObject);
            return camera;
        }
    }
}
