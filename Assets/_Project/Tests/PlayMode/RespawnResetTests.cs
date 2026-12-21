using System.Collections;
using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Physics;
using SquishyBump.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class RespawnResetTests
    {
        [UnityTest]
        public IEnumerator Respawn_WithDashAndJumpHeld_NeedsANewPress()
        {
            var go = new GameObject("fighter", typeof(Rigidbody), typeof(SphereCollider));
            var motor = go.AddComponent<PlayerMotor>();
            motor.Configure(AssetDatabase.LoadAssetAtPath<BalanceProfile>("Assets/_Project/Data/Balance/BalanceProfile.asset"),
                AssetDatabase.LoadAssetAtPath<ClassProfile>("Assets/_Project/Data/Classes/Light.asset"));
            var held = new InputCommand(1, Vector2.up, true, true, 0f);
            motor.Step(held, Time.fixedDeltaTime);
            Assert.That(motor.IsDashing, Is.True, "precondition");

            motor.ResetForRespawn(Vector3.up * 5f);
            yield return new WaitForFixedUpdate();
            motor.Step(held, Time.fixedDeltaTime);

            Assert.That(motor.IsDashing, Is.False);
            Object.Destroy(go);
        }

        [Test]
        public void Deactivate_MidDash_ForgetsDashVisuals()
        {
            var root = new GameObject("fighter");
            var view = new GameObject("visual");
            view.transform.SetParent(root.transform);
            var visual = view.AddComponent<RollVisual>();
            var dashes = 0;
            visual.DashStarted += _ => dashes++;
            visual.SetDashing(true);

            root.SetActive(false);
            root.SetActive(true);
            visual.SetDashing(true);

            Assert.That(dashes, Is.EqualTo(2));
            Object.Destroy(root);
        }
    }
}
