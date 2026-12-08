using Asteroids.Core;
using Asteroids.Core.IConfigs;
using UnityEngine;
using UnityEngine.Experimental.Rendering.Universal;
using Zenject;

namespace Asteroids.World
{
    [RequireComponent(typeof(Camera), typeof(PixelPerfectCamera))]
    public sealed class WorldCamera : MonoBehaviour
    {
        [Inject]
        private void Construct(IViewLayout view, IWorldAppearance appearance)
        {
            var pixelPerfectCamera = GetComponent<PixelPerfectCamera>();
            pixelPerfectCamera.assetsPPU = view.PixelsPerUnit;
            pixelPerfectCamera.refResolutionX = view.Resolution.x;
            pixelPerfectCamera.refResolutionY = view.Resolution.y;

            var offset = view.CameraOffset;
            var current = transform;
            current.position = new Vector3(offset.x, offset.y, current.position.z);

            var mainCamera = GetComponent<Camera>();
            mainCamera.backgroundColor = appearance.BackgroundColor;
        }
    }
}