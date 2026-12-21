using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PCExpert
{
    /// <summary>Shows installed parts on the PC rig, animates fans/LEDs and handles 3D slot clicks.</summary>
    public class RigView : MonoBehaviour
    {
        private class Spin
        {
            public Transform t;
            public GameObject owner;
            public Vector3 axis;
            public float speed;
            public float current;
            public float target;
        }

        private Transform _rigRoot;
        private readonly Dictionary<PartCategory, GameObject> _instances = new Dictionary<PartCategory, GameObject>();
        private readonly Dictionary<PartCategory, PartDef> _parts = new Dictionary<PartCategory, PartDef>();
        private readonly List<Spin> _spinners = new List<Spin>();
        private bool _booted;
        private const float Accel = 2400f;

        public bool AllowSlotClicks = true;
        public bool Interactive = true;
        public System.Action<PartCategory> OnSlotClicked;
        /// <summary>Optional first claim on a click (for example, the monitor screen). Return true if handled.</summary>
        public System.Func<Vector2, bool> BeforeClick;

        public void Init(Transform rigRoot)
        {
            _rigRoot = rigRoot;
        }

        public bool HasVisual(PartCategory c)
        {
            GameObject go;
            return _instances.TryGetValue(c, out go) && go != null;
        }

        public PartDef ShownPart(PartCategory c)
        {
            PartDef p;
            return _parts.TryGetValue(c, out p) ? p : null;
        }

        public GameObject ShowPart(PartDef part, bool animate)
        {
            RemovePart(part.Category, false);
            var prefab = Resources.Load<GameObject>("PCParts/" + part.Model);
            if (prefab == null)
            {
                Debug.LogError("[RigView] Missing model: PCParts/" + part.Model);
                return null;
            }
            var go = Instantiate(prefab, _rigRoot, false);
            go.name = part.Model;
            go.transform.localPosition = animate ? new Vector3(0f, 0f, -0.30f) : Vector3.zero;
            Palette.ApplyToRenderers(go);
            CollectSpinners(part, go);
            _instances[part.Category] = go;
            _parts[part.Category] = part;
            if (animate) StartCoroutine(SlideIn(go.transform));
            return go;
        }

        public void RemovePart(PartCategory cat, bool animate)
        {
            GameObject go;
            if (!_instances.TryGetValue(cat, out go)) { _parts.Remove(cat); return; }
            _instances.Remove(cat);
            _parts.Remove(cat);
            _spinners.RemoveAll(s => s.owner == go);
            if (go == null) return;
            if (animate && isActiveAndEnabled && go.activeInHierarchy) StartCoroutine(SlideOut(go));
            else Destroy(go);
        }

        public void ClearAll()
        {
            var cats = new List<PartCategory>(_instances.Keys);
            for (int i = 0; i < cats.Count; i++) RemovePart(cats[i], false);
            _spinners.Clear();
            SetBooted(false);
        }

        public void SetBooted(bool on)
        {
            _booted = on;
            for (int i = 0; i < _spinners.Count; i++)
                _spinners[i].target = on ? _spinners[i].speed : 0f;
            Palette.SetLedPower(on ? 2.2f : 0.05f);
        }

        private IEnumerator SlideIn(Transform t)
        {
            const float dur = 0.34f;
            float e = 0f;
            while (e < dur && t != null)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / dur);
                float s = 1f - Mathf.Pow(1f - k, 3f); // ease out cubic
                t.localPosition = new Vector3(0f, 0f, Mathf.Lerp(-0.30f, 0f, s));
                yield return null;
            }
            if (t != null) t.localPosition = Vector3.zero;
        }

        private IEnumerator SlideOut(GameObject go)
        {
            const float dur = 0.22f;
            Transform t = go.transform;
            Vector3 start = t.localPosition;
            float e = 0f;
            while (e < dur && go != null)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / dur);
                float s = k * k;
                t.localPosition = Vector3.Lerp(start, new Vector3(0f, 0f, -0.32f), s);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private void CollectSpinners(PartDef part, GameObject go)
        {
            foreach (Transform tr in go.GetComponentsInChildren<Transform>(true))
            {
                if (!tr.name.StartsWith("Spinner_")) continue;
                Transform axisChild = null;
                for (int i = 0; i < tr.childCount; i++)
                {
                    var ch = tr.GetChild(i);
                    if (ch.name.StartsWith("Axis")) { axisChild = ch; break; }
                }
                if (axisChild == null) continue;
                Vector3 dir = (axisChild.position - tr.position);
                if (dir.sqrMagnitude < 1e-8f) continue;
                dir.Normalize();
                float speed = 1650f;
                if (tr.name.Contains("Case")) speed = 1250f;
                else if (tr.name.Contains("Cooler")) speed = 1950f;
                else if (tr.name.Contains("GPU")) speed = 1550f;
                else if (tr.name.Contains("Power")) speed = 1050f;
                _spinners.Add(new Spin
                {
                    t = tr, owner = go, axis = dir, speed = speed,
                    current = _booted ? speed : 0f, target = _booted ? speed : 0f
                });
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _spinners.Count; i++)
            {
                var s = _spinners[i];
                if (s.t == null) continue;
                s.current = Mathf.MoveTowards(s.current, s.target, Accel * dt * (s.target > s.current ? 1f : 2.2f));
                if (s.current > 0.05f) s.t.Rotate(s.axis, s.current * dt, Space.World);
            }
            HandleClicks();
        }

        private void HandleClicks()
        {
            if (!Interactive || !AllowSlotClicks || _rigRoot == null) return;
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (!mouse.leftButton.wasReleasedThisFrame) return;
            if (OrbitCamera.Instance != null && OrbitCamera.Instance.ConsumedClick) return;
            Vector2 pos = mouse.position.ReadValue();
            if (UiHit.IsOverUI(pos)) return;
            TryClickAt(pos);
        }

        /// <summary>Raycasts installed parts at a screen position and raises OnSlotClicked when something is hit.</summary>
        public bool TryClickAt(Vector2 screenPos)
        {
            if (!Interactive) return false;
            if (BeforeClick != null && BeforeClick(screenPos)) return true;
            if (_rigRoot == null) return false;
            var cam = Camera.main;
            if (cam == null) return false;

            Ray ray = cam.ScreenPointToRay(screenPos);
            PartCategory best = PartCategory.Case;
            float bestDist = float.MaxValue;
            bool found = false;
            foreach (var kv in _instances)
            {
                PartDef part;
                if (!_parts.TryGetValue(kv.Key, out part)) continue;
                float d;
                if (HitCategory(kv.Key, part, ray, out d) && d < bestDist)
                {
                    bestDist = d;
                    best = kv.Key;
                    found = true;
                }
            }
            if (found && OnSlotClicked != null) OnSlotClicked(best);
            return found;
        }

        private bool HitCategory(PartCategory cat, PartDef part, Ray ray, out float dist)
        {
            dist = 0f;
            if (cat == PartCategory.Case)
            {
                // only front / top / bottom panels so it doesn't swallow the interior
                if (HitBox(new Vector3(0.206f, 0.22f, 0f), new Vector3(0.035f, 0.445f, 0.205f), ray, ref dist)) return true;
                if (HitBox(new Vector3(0f, 0.437f, 0f), new Vector3(0.425f, 0.022f, 0.205f), ray, ref dist)) return true;
                return false;
            }
            if (cat == PartCategory.Motherboard)
            {
                float x1 = part.IsAtx ? 0.140f : 0.079f;
                return HitBox(new Vector3((-0.165f + x1) * 0.5f, 0.277f, 0.082f), new Vector3(x1 + 0.165f, 0.244f, 0.02f), ray, ref dist);
            }
            if (cat == PartCategory.Cpu)
                return HitBox(new Vector3(-0.070f, 0.318f, 0.072f), new Vector3(0.075f, 0.075f, 0.03f), ray, ref dist);
            if (cat == PartCategory.Cooler)
            {
                if (part.Model == "Cooler_NHD15")
                    return HitBox(new Vector3(-0.030f, 0.318f, 0.000f), new Vector3(0.25f, 0.145f, 0.135f), ray, ref dist);
                if (part.Model == "Cooler_AK400")
                    return HitBox(new Vector3(-0.055f, 0.318f, 0.000f), new Vector3(0.15f, 0.125f, 0.135f), ray, ref dist);
                return HitBox(new Vector3(-0.070f, 0.318f, 0.035f), new Vector3(0.105f, 0.105f, 0.075f), ray, ref dist);
            }
            if (cat == PartCategory.Ram)
                return HitBox(new Vector3(0.055f, 0.330f, 0.068f), new Vector3(0.034f, 0.142f, 0.04f), ray, ref dist);
            if (cat == PartCategory.Gpu)
            {
                float len = part.GpuLengthMm / 1000f;
                float x1 = -0.165f + len;
                return HitBox(new Vector3((-0.168f + x1) * 0.5f, 0.202f, 0.012f), new Vector3(len + 0.006f, 0.036f, 0.126f), ray, ref dist);
            }
            if (cat == PartCategory.Storage)
            {
                if (part.StorageKind == StorageKind.M2)
                    return HitBox(new Vector3(-0.095f, 0.255f, 0.074f), new Vector3(0.088f, 0.03f, 0.016f), ray, ref dist);
                return HitBox(new Vector3(0.105f, 0.022f, 0.035f), new Vector3(0.152f, 0.034f, 0.108f), ray, ref dist);
            }
            if (cat == PartCategory.Psu)
                return HitBox(new Vector3(-0.1275f, 0.051f, 0.000f), new Vector3(0.152f, 0.094f, 0.162f), ray, ref dist);
            return false;
        }

        private bool HitBox(Vector3 localCenter, Vector3 size, Ray ray, ref float dist)
        {
            Bounds b = new Bounds(_rigRoot.TransformPoint(localCenter), size);
            float d;
            if (b.IntersectRay(ray, out d))
            {
                dist = d;
                return true;
            }
            return false;
        }
    }
}
