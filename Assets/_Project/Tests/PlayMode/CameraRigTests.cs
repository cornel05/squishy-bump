using System.Collections;
using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class CameraRigTests
    {
        [UnityTest]
        public IEnumerator LobbyStartView_OpensZoomedOut_ZoomStillWorks()
        {
            var lobby = AssetDatabase.LoadAssetAtPath<LobbyProfile>("Assets/_Project/Data/LobbyProfile.asset");
            var profile = AssetDatabase.LoadAssetAtPath<PresentationProfile>("Assets/_Project/Data/Presentation/PresentationProfile.asset");
            var root = new GameObject("Rig test");
            root.SetActive(false);
            var rig = root.AddComponent<CameraRig>();
            rig.Configure(profile, null);
            root.SetActive(true);
            rig.SetZoomMax(lobby.CameraZoomMax);
            rig.SetStartView(lobby.CameraStartZoom, lobby.CameraStartPitch, lobby.CameraStartYaw);

            var opening = profile.CameraDistance * lobby.CameraStartZoom;
            Assert.That(rig.Distance, Is.EqualTo(opening).Within(1e-3f));
            Assert.That(rig.Pitch, Is.EqualTo(lobby.CameraStartPitch));
            Assert.That(rig.Yaw, Is.EqualTo(lobby.CameraStartYaw));
            rig.Zoom(1f);
            Assert.That(rig.Distance, Is.LessThan(opening), "zoom in");
            rig.Zoom(-2f);
            Assert.That(rig.Distance, Is.GreaterThan(opening), "zoom out past the opening view");

            Object.Destroy(root);
            yield return null;
        }
    }
}
