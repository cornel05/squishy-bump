using System.Collections;
using NUnit.Framework;
using SquishyBump.Presentation;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class WaterSplashTests
    {
        [UnityTest]
        public IEnumerator DryLevel_BodyCopyFallsToKillPlaneThenIsRemoved()
        {
            var body = new GameObject("Body");
            body.transform.position = Vector3.up;

            var soundsLater = WaterSplash.Spawn(body.transform, Vector3.zero, 30f, null, -5f);

            Assert.That(soundsLater, Is.False);
            var fall = GameObject.Find("Water splash");
            Assert.That(fall, Is.Not.Null);
            yield return new WaitForSeconds(0.2f);
            Assert.That(fall.transform.position.y, Is.LessThan(1f));
            yield return new WaitForSeconds(1.5f);
            Assert.That(fall == null, Is.True);
            Object.Destroy(body);
        }
    }
}
