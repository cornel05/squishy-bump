using System;
using SquishyBump.Core;
using SquishyBump.Core.Input;
using SquishyBump.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace SquishyBump.App
{
    /// <summary>
    /// The only place that reads this peer's devices for gameplay: turns the Gameplay map into
    /// <see cref="InputCommand"/>s (yaw = camera heading) and feeds mouse look to the camera.
    /// </summary>
    public sealed class LocalPlayerInput : IDisposable
    {
        private readonly SquishyControls controls = new();
        private readonly CameraRig camera;
        private uint sequence;
        private bool pendingDash;
        private IDisposable introSkipListener;

        public LocalPlayerInput(CameraRig cameraRig, string bindingOverrides = null)
        {
            camera = cameraRig;
            // Saved rebinds (GDD 10.5); empty means the asset's defaults.
            if (!string.IsNullOrEmpty(bindingOverrides)) controls.asset.LoadBindingOverridesFromJson(bindingOverrides);
            controls.Gameplay.Enable();
        }

        /// <summary>While a menu is open the fruit gets no steering or buttons and the camera stays put.</summary>
        public bool Suspended { get; set; }
        public bool LookEnabled { get; set; } = true;

        public bool IntroSkipPressed { get; private set; }
        private InputControl introSkipButton;
        /// <summary>The key or button that skipped is still down.</summary>
        public bool IntroSkipHeld => introSkipButton != null && introSkipButton.IsPressed();

        public void ListenForIntroSkip()
        {
            StopListeningForIntroSkip();
            IntroSkipPressed = false;
            introSkipListener = InputSystem.onAnyButtonPress.Call(button =>
            {
                if (button.device is Keyboard || button.device is Mouse) { introSkipButton = button; IntroSkipPressed = true; }
            });
        }

        public void StopListeningForIntroSkip()
        {
            introSkipListener?.Dispose();
            introSkipListener = null;
        }

        /// <summary>Esc this frame (GDD 3.4).</summary>
        public bool MenuPressed => controls.Gameplay.Menu.WasPressedThisFrame();

        public bool ClickPressed => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        public bool ScoreboardHeld => !Suspended && controls.Gameplay.Scoreboard.IsPressed();

        public int SpectatorCycle => Suspended || Keyboard.current == null ? 0 :
            (Keyboard.current.rightArrowKey.wasPressedThisFrame ? 1 : 0) -
            (Keyboard.current.leftArrowKey.wasPressedThisFrame ? 1 : 0);

        /// <summary>Per rendered frame: orbit the camera and latch sub-tick dash presses.</summary>
        public void UpdateLook()
        {
            if (Suspended)
            {
                pendingDash = false;
                return;
            }
            if (camera != null && LookEnabled)
            {
                camera.Orbit(controls.Gameplay.Look.ReadValue<Vector2>());
                var scroll = controls.Gameplay.Zoom.ReadValue<float>();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if (InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange)
                    scroll /= 120f; // Windows WHEEL_DELTA per physical notch.
#endif
                camera.Zoom(scroll);
            }
            if (controls.Gameplay.Dash.WasPressedThisFrame()) pendingDash = true;
        }

        /// <summary>Per host tick: the held state of every input plus any latched sub-tick dash press.</summary>
        public InputCommand Sample()
        {
            if (Suspended)
            {
                pendingDash = false;
                return new InputCommand(++sequence, Vector2.zero, false, false, camera != null ? camera.Yaw : 0f);
            }
            var dash = pendingDash || controls.Gameplay.Dash.IsPressed() || controls.Gameplay.Dash.WasPressedThisFrame();
            pendingDash = false;
            return new InputCommand(++sequence,
                controls.Gameplay.Move.ReadValue<Vector2>(),
                controls.Gameplay.Jump.IsPressed(),
                dash,
                camera != null ? camera.Yaw : 0f);
        }

        public void Dispose()
        {
            StopListeningForIntroSkip();
            controls.Gameplay.Disable();
            controls.Dispose();
        }
    }
}
