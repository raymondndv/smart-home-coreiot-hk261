using UnityEngine;
using UnityEngine.EventSystems;
using SmartHome24.Scene3D;
using SmartHome24.UI;

namespace SmartHome24.Core
{
    /// <summary>
    /// Zero-setup runtime bootstrapper: automatically spawns Camera, EventSystem,
    /// CoreIoTClient, SmartHome3DBuilder (6 rooms + 18 interactive 3D devices),
    /// and MobileHUDController as soon as Play is pressed in Unity or launched on Android!
    /// </summary>
    public class SmartHomeAppBootstrap : MonoBehaviour
    {
        private static bool _booted = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBoot()
        {
            if (_booted) return;
            if (Object.FindAnyObjectByType<SmartHomeAppBootstrap>() != null) return;
            var root = new GameObject("SmartHome24_AppRoot");
            root.AddComponent<SmartHomeAppBootstrap>();
        }

        private void Awake()
        {
            if (_booted)
            {
                Destroy(gameObject);
                return;
            }
            _booted = true;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Application.targetFrameRate = 60;

            // 1. Ensure Main Camera + TouchCameraController
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.14f);
            cam.fieldOfView = 42f;
            var touchCam = cam.GetComponent<TouchCameraController>();
            if (touchCam == null) touchCam = cam.gameObject.AddComponent<TouchCameraController>();

            // 2. Ensure EventSystem for Touch & Mouse UI
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            // 3. Spawn CoreIoT Client + 3D SmartHome Apartment + Mobile HUD
            var client = gameObject.AddComponent<CoreIoTClient>();
            var builder = gameObject.AddComponent<SmartHome3DBuilder>();
            builder.BuildApartment();

            var hud = gameObject.AddComponent<MobileHUDController>();
            hud.Initialize(client, builder, touchCam);

            builder.SyncWithState(client.State);
            touchCam.FocusRoom(-1);
        }
    }
}
