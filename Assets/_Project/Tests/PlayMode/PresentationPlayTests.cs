#if UNITY_EDITOR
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
    /// <summary>SB-13: RollVisual on a real fighter prefab, CameraRig with Cinemachine.</summary>
    public sealed class PresentationPlayTests
    {
        const string Root = "Assets/_Project";
        GameObject floor;
        GameObject fighter;
        GameObject cameraObject;
        GameObject rigObject;

        static PresentationProfile Profile =>
            AssetDatabase.LoadAssetAtPath<PresentationProfile>($"{Root}/Data/Presentation/PresentationProfile.asset");

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            foreach (var go in new[] { floor, fighter, cameraObject, rigObject })
                if (go != null) Object.Destroy(go);
            yield return null;
        }

        PlayerMotor SpawnFighter(Vector3 position, string fruit = "Cat")
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.localScale = new Vector3(60f, 1f, 60f);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Fighters/{fruit}.prefab");
            fighter = Object.Instantiate(prefab, position, Quaternion.identity);
            return fighter.GetComponent<PlayerMotor>();
        }

        [UnityTest]
        public IEnumerator Rolling_TurnsBodyButNotCollider()
        {
            var motor = SpawnFighter(new Vector3(0f, 0.5f, 0f));
            var roll = fighter.GetComponentInChildren<RollVisual>();
            Assert.That(roll, Is.Not.Null);
            Assert.That(Profile.Upright, Is.False);
            var start = roll.Body.rotation;

            var previous = start;
            var minAxisX = 1f;
            for (var i = 0; i < 40; i++)
            {
                yield return new WaitForFixedUpdate();
                motor.Step(new InputCommand((uint)i, Vector2.up, false, false, 0f), Time.fixedDeltaTime);
                yield return null;
                // Moving +z rolls about +x: every frame's turn has that axis.
                (roll.Body.rotation * Quaternion.Inverse(previous)).ToAngleAxis(out var angle, out var axis);
                if (angle > 0.01f && angle < 180f) minAxisX = Mathf.Min(minAxisX, axis.x);
                previous = roll.Body.rotation;
            }

            Assert.That(fighter.transform.rotation, Is.EqualTo(Quaternion.identity), "collider never rotates");
            Assert.That(Quaternion.Angle(start, roll.Body.rotation), Is.GreaterThan(10f));
            Assert.That(minAxisX, Is.GreaterThan(0.99f));
        }

        [UnityTest]
        public IEnumerator DashEnd_RollsVisualUprightWithoutMovingCollider([Values("Chick", "Cat")] string fruit)
        {
            SpawnFighter(new Vector3(0f, 1f, 0f), fruit);
            var rigidbody = fighter.GetComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            var visual = fighter.GetComponentInChildren<RollVisual>();
            var startPosition = fighter.transform.position;
            var standing = visual.Body.rotation;
            visual.SetDashing(true);
            visual.Body.rotation = Quaternion.AngleAxis(110f, Vector3.right) * standing;
            visual.SetDashing(false);

            yield return new WaitForSeconds(0.3f);

            Assert.That(Quaternion.Angle(visual.Body.rotation, standing), Is.LessThan(1f));
            Assert.That(fighter.transform.position, Is.EqualTo(startPosition));
            Assert.That(fighter.transform.rotation, Is.EqualTo(Quaternion.identity));
        }

        [UnityTest]
        public IEnumerator Landing_SquashesVisualOnly()
        {
            SpawnFighter(new Vector3(0f, 3f, 0f));
            var roll = fighter.GetComponentInChildren<RollVisual>();
            var visual = roll.transform;
            var baseScale = visual.localScale;
            var squashed = false;
            for (var t = 0f; t < 2f && !squashed; t += Time.deltaTime)
            {
                yield return null;
                squashed = visual.localScale.y < baseScale.y * 0.95f;
            }

            Assert.That(squashed, "landing squash played");
            Assert.That(visual.localScale.x, Is.GreaterThan(baseScale.x));
            Assert.That(fighter.GetComponent<SphereCollider>().radius, Is.EqualTo(0.5f), "collider unchanged");
            yield return new WaitForSeconds(Profile.SquashSeconds * 2f);
            Assert.That(visual.localScale.y, Is.EqualTo(baseScale.y).Within(1e-4f));
        }

        [UnityTest]
        public IEnumerator CameraRig_OrbitsAtDistanceWithClampedPitch()
        {
            cameraObject = new GameObject("Main Camera", typeof(Camera));
            var target = new GameObject("Target");
            rigObject = new GameObject("Rig");
            rigObject.SetActive(false);
            var rig = rigObject.AddComponent<CameraRig>();
            SetField(rig, "profile", Profile);
            SetField(rig, "outputCamera", cameraObject.GetComponent<Camera>());
            rigObject.SetActive(true);
            rig.Follow(target.transform);

            for (var i = 0; i < 5; i++) yield return null;
            Assert.That(rig.Distance, Is.EqualTo(10.35f));
            Assert.That(rig.Pitch, Is.EqualTo(45f));
            Assert.That(Vector3.Distance(cameraObject.transform.position, target.transform.position),
                Is.EqualTo(10.35f).Within(0.1f));

            rig.Orbit(new Vector2(0f, -10000f));
            Assert.That(rig.Pitch, Is.EqualTo(70f));
            rig.Orbit(new Vector2(0f, 10000f));
            Assert.That(rig.Pitch, Is.EqualTo(15f));

            Assert.That(rig.Shake(10f), Is.True);
            rig.ShakeEnabled = false;
            Assert.That(rig.Shake(10f), Is.False);
            Object.Destroy(target);
        }

        [UnityTest]
        public IEnumerator VisualScale_ShrinksVisualAndKeepsFeetOnFloor()
        {
            const float scale = 0.75f;
            var motor = SpawnFighter(new Vector3(0f, 0.5f * scale, 0f));
            var sphere = fighter.GetComponent<SphereCollider>();
            sphere.radius *= scale;
            var roll = fighter.GetComponentInChildren<RollVisual>();
            roll.SetVisualScale(scale);
            yield return null;

            var bounds = AnimalSwapBounds(roll.transform.Find("Body/Model"));
            Assert.That(bounds.min.y, Is.EqualTo(0f).Within(0.03f), "scaled animal feet stay on y = 0 floor");
            Assert.That(sphere.radius, Is.EqualTo(0.5f * scale).Within(1e-4f), "physics collider scaled to match visual");
        }

        [UnityTest]
        public IEnumerator CameraRig_LevelOverrides_ApplyDistancePitchAndFaceCenter()
        {
            cameraObject = new GameObject("Main Camera", typeof(Camera));
            var target = new GameObject("Target");
            target.transform.position = new Vector3(0f, 0.5f, 5.25f);
            rigObject = new GameObject("Rig");
            rigObject.SetActive(false);
            var rig = rigObject.AddComponent<CameraRig>();
            SetField(rig, "profile", Profile);
            SetField(rig, "outputCamera", cameraObject.GetComponent<Camera>());
            rig.ConfigureLevel(13f, 44f, 20f, 65f, true, Vector3.zero);
            rigObject.SetActive(true);
            rig.Follow(target.transform);

            for (var i = 0; i < 5; i++) yield return null;
            Assert.That(rig.Distance, Is.EqualTo(13f));
            Assert.That(rig.Pitch, Is.EqualTo(44f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(rig.Yaw, 180f)), Is.LessThan(1f), "faces arena center from +Z spawn");

            rig.SetDistanceScale(1.2f);
            Assert.That(rig.Distance, Is.EqualTo(15.6f).Within(0.01f));
            Object.Destroy(target);
        }

        [UnityTest]
        public IEnumerator Overview_StartsHighAndClosesIn()
        {
            cameraObject = new GameObject("Main Camera", typeof(Camera));
            rigObject = new GameObject("Rig");
            rigObject.SetActive(false);
            var rig = rigObject.AddComponent<CameraRig>();
            SetField(rig, "profile", Profile);
            SetField(rig, "outputCamera", cameraObject.GetComponent<Camera>());
            rigObject.SetActive(true);
            rig.PlayOverview(Vector3.zero, 12f, 9f, 0.5f);
            var overview = rigObject.transform.Find("Overview Camera");
            var startHeight = overview.position.y;
            var startDistance = overview.position.magnitude;
            Assert.That(startDistance, Is.EqualTo(30f).Within(0.5f));
            yield return new WaitForSeconds(0.7f);
            Assert.That(overview.position.y, Is.EqualTo(9f).Within(0.1f));
            Assert.That(overview.position.y, Is.LessThan(startHeight));
            Assert.That(overview.position.magnitude, Is.EqualTo(15f).Within(0.1f));
        }

        static Bounds AnimalSwapBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        static void SetField(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
