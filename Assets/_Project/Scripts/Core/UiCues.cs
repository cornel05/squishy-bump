using System;

namespace SquishyBump.Core
{
    /// <summary>Interface sounds (GDD 12.7). The order matches PresentationProfile's UI clip list.</summary>
    public enum UiCue { Hover, Click, Confirm, Back, Switch, Scroll, Open, Close, Ready, Join, Tick, Go, Error }

    /// <summary>UI says what happened, App plays it. Never game state, so a plain static event is enough.</summary>
    public static class UiCues
    {
        public static event Action<UiCue> Raised;
        public static event Action<UiCue, float> RaisedWithGain;

        public static void Raise(UiCue cue) => Raised?.Invoke(cue);
        public static void Raise(UiCue cue, float gain) => RaisedWithGain?.Invoke(cue, gain);
    }
}
