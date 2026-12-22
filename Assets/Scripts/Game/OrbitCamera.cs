using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCExpert
{
    /// <summary>Orbit camera around the workbench. Desktop: RMB/LMB-drag rotates, wheel zooms, R resets.
    /// Touch: one-finger drag rotates, two-finger pinch zooms, taps are raised through OnTap.</summary>
    public class OrbitCamera : MonoBehaviour
    {
        public static OrbitCamera Instance;

        public Vector3 DefaultTarget = new Vector3(-0.10f, 1.00f, 0.03f);
        public float DefaultYaw = 12f;
        public float DefaultPitch = 11f;
        public float DefaultDistance = 1.55f;

        public bool ConsumedClick { get; private set; }
        public System.Action<Vector2> OnTap;

        private class TouchState
        {
            public Vector2 start;
            public float time;
            public bool overUI;
            public bool dragging;
            public bool pinch;
        }

        private Vector3 _target, _targetT;
        private float _yaw, _pitch, _dist;
        private float _yawT, _pitchT, _distT;
        private float _minDist = 0.80f, _maxDist = 2.30f;

        private bool _leftDown;
        private bool _leftDragging;
        private bool _pressOverUI;
        private Vector2 _leftPressPos;

        private readonly Dictionary<int, TouchState> _touches = new Dictionary<int, TouchState>();
        private float _prevPinchDist;

        private void Awake()
        {
            Instance = this;
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            if (Application.isMobilePlatform)
            {
                // Shift the view so the rig sits in the free area right of the catalog panel.
                DefaultTarget = new Vector3(-0.58f, 1.00f, 0.03f);
                DefaultDistance = Mathf.Max(1.85f, 3.95f / Mathf.Max(1.3f, aspect));
                _minDist = 1.10f;
                _maxDist = 2.55f;
            }
            else if (aspect < 1.5f)
            {
                // On narrower windows (4:3-ish) pull the camera back a bit so the PC and the monitor both fit.
                DefaultDistance += 0.24f * Mathf.Clamp01((1.5f - aspect) / 0.16f);
            }
            ResetView(true);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetView(bool instant = false)
        {
            _targetT = DefaultTarget;
            _yawT = DefaultYaw;
            _pitchT = DefaultPitch;
            _distT = DefaultDistance;
            if (instant)
            {
                _target = _targetT;
                _yaw = _yawT;
                _pitch = _pitchT;
                _dist = _distT;
                ApplyTransform();
            }
        }

        /// <summary>Gentle camera lean toward the part group being edited; R returns to the overview.</summary>
        public void FocusCategory(PartCategory cat)
        {
            Vector3 off;
            float zoom;
            switch (cat)
            {
                case PartCategory.Case: off = new Vector3(-0.04f, 0.02f, 0f); zoom = 0.10f; break;
                case PartCategory.Motherboard: off = new Vector3(-0.10f, 0.05f, 0f); zoom = 0.15f; break;
                case PartCategory.Cpu: off = new Vector3(-0.13f, 0.08f, 0f); zoom = 0.17f; break;
                case PartCategory.Cooler: off = new Vector3(-0.12f, 0.10f, 0f); zoom = 0.17f; break;
                case PartCategory.Ram: off = new Vector3(-0.12f, 0.07f, 0f); zoom = 0.15f; break;
                case PartCategory.Gpu: off = new Vector3(-0.10f, 0.02f, 0f); zoom = 0.15f; break;
                case PartCategory.Storage: off = new Vector3(-0.07f, 0.02f, 0f); zoom = 0.11f; break;
                default: off = new Vector3(-0.10f, -0.03f, 0f); zoom = 0.13f; break;
            }
            _targetT = DefaultTarget + off;
            _distT = Mathf.Clamp(DefaultDistance - zoom, _minDist, _maxDist);
            _pitchT = Mathf.Clamp(DefaultPitch + 1.5f, -4f, 46f);
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();

                // Right / middle button rotate
                if (mouse.rightButton.isPressed || mouse.middleButton.isPressed)
                {
                    _yawT += delta.x * 0.16f;
                    _pitchT -= delta.y * 0.12f;
                    Clamp();
                }

                // Left-drag rotate on empty space
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _leftDown = true;
                    _leftDragging = false;
                    ConsumedClick = false;
                    _leftPressPos = mouse.position.ReadValue();
                    _pressOverUI = UiHit.IsOverUI(_leftPressPos);
                }
                if (_leftDown && mouse.leftButton.isPressed)
                {
                    if (!_leftDragging && !_pressOverUI && (mouse.position.ReadValue() - _leftPressPos).sqrMagnitude > 64f)
                        _leftDragging = true;
                    if (_leftDragging)
                    {
                        _yawT += delta.x * 0.16f;
                        _pitchT -= delta.y * 0.12f;
                        Clamp();
                    }
                }
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    if (_leftDragging) ConsumedClick = true;
                    _leftDown = false;
                    _leftDragging = false;
                }

                // Wheel zoom
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 1f) scroll /= 120f;
                if (Mathf.Abs(scroll) > 0.001f)
                {
                    _distT -= scroll * 0.16f;
                    _distT = Mathf.Clamp(_distT, _minDist, _maxDist);
                }
            }

            HandleTouch();

            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame) ResetView();
        }

        private void HandleTouch()
        {
            var ts = Touchscreen.current;
            if (ts == null)
            {
                if (_touches.Count > 0) { _touches.Clear(); _prevPinchDist = 0f; }
                return;
            }
            var arr = ts.touches;
            int activeCount = 0;
            int id0 = -1;
            Vector2 delta0 = Vector2.zero;
            for (int i = 0; i < arr.Count; i++)
            {
                var t = arr[i];
                int id = t.touchId.ReadValue();
                Vector2 pos = t.position.ReadValue();

                if (t.press.wasPressedThisFrame)
                    _touches[id] = new TouchState { start = pos, time = Time.unscaledTime, overUI = UiHit.IsOverUI(pos) };

                if (t.press.isPressed)
                {
                    activeCount++;
                    if (id0 < 0) { id0 = id; delta0 = t.delta.ReadValue(); }
                    TouchState st;
                    if (_touches.TryGetValue(id, out st))
                    {
                        if (!st.dragging && !st.pinch && !st.overUI && (pos - st.start).sqrMagnitude > 144f)
                            st.dragging = true;
                    }
                }

                if (t.press.wasReleasedThisFrame)
                {
                    TouchState st;
                    if (_touches.TryGetValue(id, out st))
                    {
                        if (!st.dragging && !st.pinch && !st.overUI && (pos - st.start).sqrMagnitude < 625f && Time.unscaledTime - st.time < 0.7f)
                        {
                            if (OnTap != null) OnTap(pos);
                        }
                        _touches.Remove(id);
                    }
                }
            }

            if (activeCount >= 2)
            {
                Vector2 pa = Vector2.zero, pb = Vector2.zero;
                int ida = -1, idb = -1, found = 0;
                for (int i = 0; i < arr.Count && found < 2; i++)
                {
                    var t = arr[i];
                    if (!t.press.isPressed) continue;
                    if (found == 0) { pa = t.position.ReadValue(); ida = t.touchId.ReadValue(); }
                    else { pb = t.position.ReadValue(); idb = t.touchId.ReadValue(); }
                    found++;
                }
                TouchState sa, sb;
                if (_touches.TryGetValue(ida, out sa)) { sa.pinch = true; sa.dragging = true; }
                if (_touches.TryGetValue(idb, out sb)) { sb.pinch = true; sb.dragging = true; }
                float d = Vector2.Distance(pa, pb);
                if (_prevPinchDist > 0f && d > 1f)
                {
                    _distT -= (d - _prevPinchDist) * 0.0042f * Mathf.Max(0.8f, _distT / 1.8f);
                    _distT = Mathf.Clamp(_distT, _minDist, _maxDist);
                }
                _prevPinchDist = d;
            }
            else
            {
                _prevPinchDist = 0f;
                if (activeCount == 1 && id0 >= 0)
                {
                    TouchState st;
                    if (_touches.TryGetValue(id0, out st) && st.dragging && !st.pinch)
                    {
                        // Phone orbit: swipe right turns the view left, swipe left turns it right.
                        _yawT -= delta0.x * 0.24f;
                        _pitchT -= delta0.y * 0.18f;
                        Clamp();
                    }
                }
            }
        }

        private void Clamp()
        {
            _pitchT = Mathf.Clamp(_pitchT, -4f, 46f);
            _yawT = Mathf.Clamp(_yawT, -62f, 62f);
        }

        private void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            _target = Vector3.Lerp(_target, _targetT, k);
            _yaw = Mathf.Lerp(_yaw, _yawT, k);
            _pitch = Mathf.Lerp(_pitch, _pitchT, k);
            _dist = Mathf.Lerp(_dist, _distT, k);
            ApplyTransform();
        }

        // Room interior the camera must stay inside so walls/ceiling never block the view.
        private static readonly Vector3 CamMin = new Vector3(-1.85f, 0.35f, -2.10f);
        private static readonly Vector3 CamMax = new Vector3(1.85f, 2.45f, 0.30f);

        private void ApplyTransform()
        {
            float yr = _yaw * Mathf.Deg2Rad;
            float pr = _pitch * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(yr) * Mathf.Cos(pr), Mathf.Sin(pr), -Mathf.Cos(yr) * Mathf.Cos(pr));
            Vector3 pos = _target + dir * _dist;
            pos.x = Mathf.Clamp(pos.x, CamMin.x, CamMax.x);
            pos.y = Mathf.Clamp(pos.y, CamMin.y, CamMax.y);
            pos.z = Mathf.Clamp(pos.z, CamMin.z, CamMax.z);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(_target - pos, Vector3.up);
        }
    }
}
