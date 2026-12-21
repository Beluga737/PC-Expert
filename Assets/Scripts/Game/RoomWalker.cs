using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCExpert
{
    /// <summary>First-person walking around the apartment.
    /// Desktop: WASD / arrows, hold RMB or LMB to look, Shift faster, E interact.
    /// Touch: left half virtual stick, right half drag to look, HUD action button.</summary>
    public class RoomWalker : MonoBehaviour
    {
        private class TouchInfo
        {
            public Vector2 start;
            public Vector2 last;
            public bool overUI;
            public bool joystick;
            public bool look;
        }

        private GameController _ctrl;
        private Camera _cam;
        private OrbitCamera _orbit;
        private bool _active;
        private Vector3 _feet;
        private float _yaw, _pitch;
        private Vector2 _joy;
        private bool _mouseLeftLook;
        private bool _mouseRightLook;
        private readonly Dictionary<int, TouchInfo> _touches = new Dictionary<int, TouchInfo>();

        private const float EyeHeight = 1.55f;
        private const float WalkSpeed = 1.65f;
        private const float RunSpeed = 2.55f;

        public Vector2 MoveInput { get { return _joy; } }

        public void Init(GameController ctrl)
        {
            _ctrl = ctrl;
            _cam = GetComponent<Camera>();
            _orbit = GetComponent<OrbitCamera>();
            enabled = false;
        }

        public void Enter()
        {
            _active = true;
            enabled = true;
            if (_orbit != null) _orbit.enabled = false;
            if (_cam != null) _cam.fieldOfView = 64f;
            _feet = new Vector3(0.45f, 0f, -1.98f);
            _yaw = 0f;
            _pitch = -8f;
            _joy = Vector2.zero;
            _touches.Clear();
            _mouseLeftLook = false;
            _mouseRightLook = false;
            ApplyCamera();
            if (_ctrl != null) _ctrl.UpdateWalkTarget(new Vector3(_feet.x, 0f, _feet.z), Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward);
        }

        public void Exit()
        {
            if (!_active) return;
            _active = false;
            enabled = false;
            _touches.Clear();
            _joy = Vector2.zero;
            if (_cam != null) _cam.fieldOfView = 38f;
            if (_orbit != null)
            {
                _orbit.enabled = true;
                _orbit.ResetView();
            }
        }

        private void Update()
        {
            if (!_active) return;
            if (_ctrl == null) return;
            if (_ctrl.InputBlocked)
            {
                _joy = Vector2.zero;
                _touches.Clear();
                _mouseLeftLook = false;
                _mouseRightLook = false;
                return;
            }

            float mx = 0f, mz = 0f;
            float lookX = 0f, lookY = 0f;
            bool run = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mx -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mx += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mz += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mz -= 1f;
                run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                if (kb.eKey.wasPressedThisFrame) _ctrl.WalkInteract();
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                if (mouse.rightButton.wasPressedThisFrame) _mouseRightLook = true;
                if (mouse.rightButton.wasReleasedThisFrame) _mouseRightLook = false;
                if (mouse.leftButton.wasPressedThisFrame) _mouseLeftLook = !UiHit.IsOverUI(mp);
                if (mouse.leftButton.wasReleasedThisFrame) _mouseLeftLook = false;
                if (_mouseRightLook || _mouseLeftLook)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    lookX += d.x * 0.13f;
                    lookY += d.y * 0.11f;
                }
            }

            HandleTouches(ref lookX, ref lookY);
            mx += _joy.x;
            mz += _joy.y;
            Vector2 mv = new Vector2(mx, mz);
            if (mv.sqrMagnitude > 1f) mv.Normalize();

            _yaw += lookX;
            _pitch = Mathf.Clamp(_pitch + lookY, -34f, 48f);

            Quaternion yawRot = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 fwd = yawRot * Vector3.forward;
            Vector3 right = yawRot * Vector3.right;
            if (mv.sqrMagnitude > 0.0001f)
            {
                float speed = run ? RunSpeed : WalkSpeed;
                Vector3 step = (right * mv.x + fwd * mv.y) * (speed * Time.unscaledDeltaTime);
                TryMove(step.x, 0f);
                TryMove(0f, step.z);
            }

            ApplyCamera();
            _ctrl.UpdateWalkTarget(new Vector3(_feet.x, 0f, _feet.z), fwd);
        }

        private void HandleTouches(ref float lookX, ref float lookY)
        {
            var ts = Touchscreen.current;
            if (ts == null)
            {
                if (_touches.Count > 0) { _touches.Clear(); _joy = Vector2.zero; }
                return;
            }
            _joy = Vector2.zero;
            var arr = ts.touches;
            for (int i = 0; i < arr.Count; i++)
            {
                var t = arr[i];
                int id = t.touchId.ReadValue();
                Vector2 pos = t.position.ReadValue();
                if (t.press.wasPressedThisFrame)
                {
                    bool overUI = UiHit.IsOverUI(pos);
                    bool joy = !overUI && pos.x < Screen.width * 0.42f;
                    _touches[id] = new TouchInfo { start = pos, last = pos, overUI = overUI, joystick = joy, look = !overUI && !joy };
                }
                if (t.press.isPressed)
                {
                    TouchInfo info;
                    if (!_touches.TryGetValue(id, out info)) continue;
                    if (info.joystick)
                    {
                        float radius = Mathf.Max(70f, 120f * Screen.height / 1080f);
                        Vector2 v = (pos - info.start) / radius;
                        if (v.sqrMagnitude > 1f) v.Normalize();
                        _joy = v;
                    }
                    else if (info.look)
                    {
                        Vector2 d = pos - info.last;
                        info.last = pos;
                        lookX += d.x * 0.14f;
                        lookY += d.y * 0.12f;
                    }
                }
                if (t.press.wasReleasedThisFrame) _touches.Remove(id);
            }
        }

        private static readonly Vector4[] Obstacles =
        {
            // xMin, xMax, zMin, zMax
            new Vector4(-0.96f, 0.98f, -0.34f, 0.60f),   // desk + monitor
            new Vector4(1.00f, 2.02f, -2.28f, -0.40f),   // bed
            new Vector4(-2.04f, -1.10f, -1.58f, -0.72f), // mail desk
            new Vector4(-2.04f, -1.16f, -2.32f, -1.74f), // storage corner
            new Vector4(-1.92f, -0.98f, -0.22f, 0.34f)   // tool chest / chair
        };

        private void TryMove(float dx, float dz)
        {
            float nx = Mathf.Clamp(_feet.x + dx, -1.82f, 1.82f);
            float nz = Mathf.Clamp(_feet.z + dz, -2.10f, 0.10f);
            const float r = 0.22f;
            if (!Blocked(nx, _feet.z, r)) _feet.x = nx;
            if (!Blocked(_feet.x, nz, r)) _feet.z = nz;
        }

        private static bool Blocked(float x, float z, float r)
        {
            for (int i = 0; i < Obstacles.Length; i++)
            {
                var o = Obstacles[i];
                if (x > o.x - r && x < o.y + r && z > o.z - r && z < o.w + r) return true;
            }
            return false;
        }

        private void ApplyCamera()
        {
            transform.position = new Vector3(_feet.x, EyeHeight, _feet.z);
            transform.rotation = Quaternion.Euler(-_pitch, _yaw, 0f);
        }
    }
}
