using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SmartHome24.Scene3D
{
    /// <summary>
    /// Mobile Touch + Desktop Mouse Orbit / Pinch-Zoom / Room Fly-To / 3D Raycast Tap Camera.
    /// Supports 1-finger orbit, 2-finger pinch zoom, and direct tap on any of the 18 3D devices.
    /// </summary>
    public class TouchCameraController : MonoBehaviour
    {
        public event Action<Device3DItem> OnDeviceTapped;

        private Vector3 _targetFocus = new Vector3(0f, 0.45f, 0f);
        private Vector3 _currentFocus = new Vector3(0f, 0.45f, 0f);
        private float _yaw = -34f;
        private float _pitch = 46f;
        private float _targetDistance = 13.8f;
        private float _currentDistance = 13.8f;

        private bool _pointerDownValid;
        private Vector2 _pointerDownPos;
        private float _pointerDownTime;
        private Vector2 _lastPointerPos;

        // Room camera presets matching exact 9m x 10m floor plan (-1 = Overview, 0..5 = living, bed1, bed2, kitchen, wc1, wc2)
        public void FocusRoom(int room)
        {
            switch (room)
            {
                case 0: _targetFocus = new Vector3(-2.1f, 0.65f, -2.5f); _targetDistance = 7.8f; _yaw = -32f; _pitch = 42f; break; // Phòng Khách (Front-Left)
                case 1: _targetFocus = new Vector3( 2.5f, 0.65f, -3.0f); _targetDistance = 7.4f; _yaw = -24f; _pitch = 45f; break; // Phòng Ngủ 1 (Front-Right)
                case 2: _targetFocus = new Vector3( 2.5f, 0.65f,  3.0f); _targetDistance = 7.4f; _yaw = -35f; _pitch = 46f; break; // Phòng Ngủ 2 (Back-Right)
                case 3: _targetFocus = new Vector3(-2.7f, 0.65f,  1.5f); _targetDistance = 6.8f; _yaw = -38f; _pitch = 44f; break; // Phòng Bếp-Ăn (Mid-Left)
                case 4: _targetFocus = new Vector3(-2.7f, 0.65f,  4.0f); _targetDistance = 5.8f; _yaw = -28f; _pitch = 50f; break; // WC 1 (Back-Left)
                case 5: _targetFocus = new Vector3( 3.2f, 0.65f,  0.0f); _targetDistance = 5.8f; _yaw = -35f; _pitch = 50f; break; // WC 2 (Mid-Right)
                default: _targetFocus = new Vector3(0f,   0.45f,  0.0f); _targetDistance = 13.8f; _yaw = -34f; _pitch = 46f; break; // Toàn cảnh 9m x 10m
            }
        }

        private void LateUpdate()
        {
            HandleTouchInput();
            HandleMouseInput();

            _pitch = Mathf.Clamp(_pitch, 22f, 78f);
            _targetDistance = Mathf.Clamp(_targetDistance, 4.8f, 22f);

            _currentFocus = Vector3.Lerp(_currentFocus, _targetFocus, Time.deltaTime * 7f);
            _currentDistance = Mathf.Lerp(_currentDistance, _targetDistance, Time.deltaTime * 8f);

            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            transform.position = _currentFocus + rot * (Vector3.back * _currentDistance);
            transform.LookAt(_currentFocus);
        }

        private void HandleTouchInput()
        {
            if (Input.touchCount == 2)
            {
                _pointerDownValid = false;
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);
                if (IsOverUI(t0.fingerId) || IsOverUI(t1.fingerId)) return;

                Vector2 prev0 = t0.position - t0.deltaPosition;
                Vector2 prev1 = t1.position - t1.deltaPosition;
                float prevDist = Vector2.Distance(prev0, prev1);
                float curDist = Vector2.Distance(t0.position, t1.position);
                _targetDistance -= (curDist - prevDist) * 0.018f;
                return;
            }

            if (Input.touchCount == 1)
            {
                Touch t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began)
                {
                    _pointerDownValid = !IsOverUI(t.fingerId);
                    _pointerDownPos = t.position;
                    _pointerDownTime = Time.unscaledTime;
                }
                else if (t.phase == TouchPhase.Moved && _pointerDownValid)
                {
                    _yaw += t.deltaPosition.x * 0.25f;
                    _pitch -= t.deltaPosition.y * 0.22f;
                }
                else if (t.phase == TouchPhase.Ended && _pointerDownValid)
                {
                    float dist = Vector2.Distance(t.position, _pointerDownPos);
                    if (dist < 18f && (Time.unscaledTime - _pointerDownTime) < 0.35f)
                    {
                        TryTapRaycast(t.position);
                    }
                    _pointerDownValid = false;
                }
            }
        }

        private void HandleMouseInput()
        {
            if (Input.touchCount > 0) return;

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f && !IsOverUI(-1))
            {
                _targetDistance -= scroll * 1.1f;
            }

            if (Input.GetMouseButtonDown(0))
            {
                _pointerDownValid = !IsOverUI(-1);
                _pointerDownPos = Input.mousePosition;
                _lastPointerPos = Input.mousePosition;
                _pointerDownTime = Time.unscaledTime;
            }
            else if (Input.GetMouseButton(0) && _pointerDownValid)
            {
                Vector2 cur = Input.mousePosition;
                Vector2 delta = cur - _lastPointerPos;
                _lastPointerPos = cur;
                _yaw += delta.x * 0.32f;
                _pitch -= delta.y * 0.28f;
            }
            else if (Input.GetMouseButtonUp(0) && _pointerDownValid)
            {
                float dist = Vector2.Distance((Vector2)Input.mousePosition, _pointerDownPos);
                if (dist < 12f && (Time.unscaledTime - _pointerDownTime) < 0.35f)
                {
                    TryTapRaycast(Input.mousePosition);
                }
                _pointerDownValid = false;
            }
        }

        private void TryTapRaycast(Vector2 screenPos)
        {
            var cam = GetComponent<Camera>();
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 50f))
            {
                var item = hit.collider.GetComponentInParent<Device3DItem>();
                if (item != null)
                {
                    item.TriggerTapPulse();
                    OnDeviceTapped?.Invoke(item);
                }
            }
        }

        private static bool IsOverUI(int fingerId)
        {
            if (EventSystem.current == null) return false;
            return fingerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(fingerId)
                : EventSystem.current.IsPointerOverGameObject();
        }
    }
}
