using System;
using NUnit.Framework;
using SquishyBump.App;
using SquishyBump.Core;
using SquishyBump.UI.Menus;
using SquishyBump.Hazards;
using SquishyBump.Presentation;
using UnityEditor;
using UnityEngine;

namespace SquishyBump.Tests.EditMode
{
    /// <summary>SB-49: the twelve SFX placeholders, bump feedback numbers and the telegraph palette (GDD 12.5, 12.7, 3.4).</summary>
    public sealed class AudioFeedbackTests
    {
        static PresentationProfile P =>
            AssetDatabase.LoadAssetAtPath<PresentationProfile>("Assets/_Project/Data/Presentation/PresentationProfile.asset");

        [Test]
        public void Profile_HasEveryMonoEffect()
        {
            var ids = (Sfx[])Enum.GetValues(typeof(Sfx));
            Assert.That(ids, Has.Length.EqualTo(16));
            foreach (var id in ids)
            {
                var clip = P.Clip(id);
                Assert.That(clip, Is.Not.Null, id.ToString());
                Assert.That((clip.channels, clip.frequency), Is.EqualTo((1, 44100)), id.ToString());
            }
            // The cannon charge fills the 1.0 s telegraph; the ring creak the 3 s warning.
            Assert.That(P.Clip(Sfx.Cannon).length, Is.GreaterThanOrEqualTo(1f));
            Assert.That(P.Clip(Sfx.RingDrop).length, Is.GreaterThanOrEqualTo(3f));
        }

        [Test]
        public void HitFeedback_HitStopFortyMillisecondsAndPitchRisesWithImpulse()
        {
            Assert.That(P.HitStopSeconds, Is.EqualTo(0.04f));
            Assert.That(P.WhooshDistance, Is.EqualTo(2f));
            var low = AudioDirector.SquishPitch(P.StrongHitImpulse, P);
            var mid = AudioDirector.SquishPitch((P.StrongHitImpulse + P.SquishTopImpulse) / 2f, P);
            var high = AudioDirector.SquishPitch(P.SquishTopImpulse * 2f, P);
            Assert.That(low, Is.LessThan(mid));
            Assert.That(mid, Is.LessThan(high));
            Assert.That(high, Is.EqualTo(P.SquishPitch.y), "capped");
        }

        [Test]
        public void Profile_HasEveryUiCueAndMusicTrack()
        {
            foreach (UiCue cue in Enum.GetValues(typeof(UiCue))) Assert.That(P.Clip(cue), Is.Not.Null, cue.ToString());
            foreach (Music track in Enum.GetValues(typeof(Music))) Assert.That(P.Clip(track), Is.Not.Null, track.ToString());
        }

        [TestCase("Leave Room", UiCue.Back)]
        [TestCase("Rule next", UiCue.Switch)]
        [TestCase("Start arrow", UiCue.Confirm)]
        [TestCase("Settings", UiCue.Click)]
        public void ClickCue_FollowsWhatTheButtonDoes(string name, UiCue expected) =>
            Assert.That(UiSound.ClickCue(name), Is.EqualTo(expected));

        [Test]
        public void LobbyChanges_GiveJoinReadyPickAndCountdownCues()
        {
            LobbyState State(int ticks, bool started, params LobbyPlayer[] players) =>
                new(1, MatchRule.Survival, 5, ticks, started, players);
            var alone = State(0, false, new LobbyPlayer(0, -1, false));
            var joined = State(0, false, new LobbyPlayer(0, 2, false), new LobbyPlayer(1, -1, false));
            var counting = State(180, false, new LobbyPlayer(0, 2, true), new LobbyPlayer(1, -1, false));

            Assert.That(AudioCues.Lobby(alone, joined, 0, 60, out var picked), Is.EqualTo(new[] { UiCue.Join }));
            Assert.That(picked, Is.True);
            Assert.That(AudioCues.Lobby(joined, counting, 0, 60, out picked), Is.EqualTo(new[] { UiCue.Ready, UiCue.Tick }));
            Assert.That(picked, Is.False);
        }

        [Test]
        public void ClientBump_NeedsContactAndAVelocityJump()
        {
            var push = new Vector3(4f, 0f, 0f);
            float Impulse(Vector3 other, Vector3 after) =>
                AudioCues.BumpImpulse(Vector3.zero, Vector3.zero, after, 10f, other, 1.4f, 20f);

            Assert.That(Impulse(Vector3.right, push), Is.EqualTo(40f));
            Assert.That(Impulse(Vector3.right * 3f, push), Is.Zero, "apart");
            Assert.That(Impulse(Vector3.right, Vector3.right), Is.Zero, "just walking");
        }

        [Test]
        public void OldSave_WithoutTheNewSliders_KeepsFullVolume()
        {
            var data = JsonUtility.FromJson<SaveData>("{\"Settings\":{\"MasterVolume\":0.5}}");

            Assert.That((data.Settings.MasterVolume, data.Settings.MusicVolume, data.Settings.SfxVolume),
                Is.EqualTo((0.5f, 1f, 1f)));
        }

        [Test]
        public void TelegraphColors_AreTheGddHexValues()
        {
            Assert.That(ColorUtility.ToHtmlStringRGB(TelegraphColors.Amber), Is.EqualTo("FFB703"));
            Assert.That(ColorUtility.ToHtmlStringRGB(TelegraphColors.Red), Is.EqualTo("E63946"));
        }
    }
}
