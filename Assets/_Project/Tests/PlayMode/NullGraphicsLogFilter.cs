#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;

namespace SquishyBump.Tests.PlayMode
{
    /// <summary>
    /// SB-96: tools/verify.ps1 runs Unity with -nographics (Null device). The SB-91 result portrait renders a camera
    /// into a RenderTexture; on the Null device the first render makes the engine log "RenderTexture.Create failed"
    /// and fails every test that shows it ("Unhandled log message"). On the Null device only, cameras that target a
    /// texture are switched off right before the render step of each frame (a PlayerLoop hook): nothing can be drawn
    /// there anyway. On a real GPU nothing changes, and every other error still fails its test.
    /// </summary>
    [SetUpFixture]
    public sealed class NullGraphicsLogFilter
    {
        struct SkipOffscreenCamerasStep { }

        static void SkipOffscreenCameras()
        {
            foreach (var camera in Camera.allCameras)
                if (camera.targetTexture != null) camera.enabled = false;
        }

        PlayerLoopSystem original;

        [OneTimeSetUp]
        public void Install()
        {
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) return;
            original = PlayerLoop.GetCurrentPlayerLoop();
            var loop = original;
            for (var i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(PreLateUpdate)) continue;
                var list = new List<PlayerLoopSystem>(loop.subSystemList[i].subSystemList)
                {
                    new PlayerLoopSystem { type = typeof(SkipOffscreenCamerasStep), updateDelegate = SkipOffscreenCameras },
                };
                loop.subSystemList[i].subSystemList = list.ToArray();
            }
            PlayerLoop.SetPlayerLoop(loop);
        }

        [OneTimeTearDown]
        public void Remove()
        {
            if (original.subSystemList != null) PlayerLoop.SetPlayerLoop(original);
        }
    }
}
#endif
