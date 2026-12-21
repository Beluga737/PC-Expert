using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PCExpert
{
    public class WorkshopContext
    {
        public Transform RigRoot;
        public Transform MonitorAnchor;
        public Vector3 MonitorScreenLocal = new Vector3(0f, 0.396f, 0.0135f);
        public Camera Cam;
    }

    /// <summary>Builds the workshop room, workbench, props, lighting and post-processing at runtime.</summary>
    public static class WorkshopBuilder
    {
        public const float DeskTopY = 0.790f;
        public static readonly Vector3 RigPosition = new Vector3(-0.26f, DeskTopY, 0.02f);
        public static readonly Vector3 MonitorPosition = new Vector3(0.36f, DeskTopY, 0.30f);
        public const float MonitorYaw = -15f;

        private static readonly Dictionary<string, Material> PropMats = new Dictionary<string, Material>();
        private static Material _woodMat, _wallMat, _wallDarkMat, _ceilingMat, _trimMat, _floorDarkMat;
        private static Transform _roomRoot;

        public static WorkshopContext Build()
        {
            PropMats.Clear();
            SetupEnvironment();
            _roomRoot = new GameObject("Workshop").transform;
            BuildRoom();
            BuildDesk();
            BuildProps();

            var ctx = new WorkshopContext();
            var rigGo = new GameObject("RigRoot");
            rigGo.transform.position = RigPosition;
            rigGo.transform.rotation = Quaternion.identity;
            ctx.RigRoot = rigGo.transform;

            BuildPeripherals(ctx);
            SetupLights();
            ctx.Cam = SetupCamera();
            return ctx;
        }

        // ------------------------------------------------------------------ environment
        private static void SetupEnvironment()
        {
            var cubemap = Resources.Load<Cubemap>("Sky/small_workshop_2k");
            if (cubemap != null)
            {
                var skyShader = Shader.Find("Skybox/Cubemap");
                if (skyShader == null)
                {
                    var coreMat = Resources.Load<Material>("Core/SkyCubemap");
                    if (coreMat != null) skyShader = coreMat.shader;
                }
                if (skyShader != null)
                {
                    var sky = new Material(skyShader);
                    sky.SetTexture("_Tex", cubemap);
                    sky.SetFloat("_Exposure", 0.65f);
                    RenderSettings.skybox = sky;
                    RenderSettings.ambientMode = AmbientMode.Skybox;
                    RenderSettings.ambientIntensity = 0.56f;
                    RenderSettings.reflectionIntensity = 0.80f;
                    DynamicGI.UpdateEnvironment();
                }
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.22f, 0.24f, 0.30f);
            }
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        private static void BuildRoom()
        {
            _wallMat = Palette.CreateLit("WallPaint", new Color(0.215f, 0.235f, 0.285f), 0f, 14f / 100f);
            _wallDarkMat = Palette.CreateLit("WallDark", new Color(0.125f, 0.14f, 0.18f), 0f, 18f / 100f);
            _ceilingMat = Palette.CreateLit("Ceiling", new Color(0.10f, 0.11f, 0.14f), 0f, 10f / 100f);
            _trimMat = Palette.CreateLit("TrimDark", new Color(0.075f, 0.085f, 0.105f), 0.15f, 0.4f);
            _floorDarkMat = Palette.CreateLit("FloorGap", new Color(0.05f, 0.04f, 0.035f), 0f, 0.1f);
            _woodMat = Palette.CreateLit("ShelfWood", new Color(0.42f, 0.30f, 0.21f), 0f, 0.32f);

            float halfW = 2.1f, backZ = 0.57f, frontZ = -2.4f, ceilY = 2.7f;

            // floor planks
            CreateBox("FloorBase", _roomRoot, new Vector3(0f, -0.04f, (backZ + frontZ) * 0.5f), new Vector3(halfW * 2f + 0.4f, 0.04f, backZ - frontZ + 0.3f), _floorDarkMat);
            int rows = 13;
            float zStart = backZ - 0.05f;
            Color[] tones = { new Color(0.36f, 0.25f, 0.17f), new Color(0.40f, 0.28f, 0.19f), new Color(0.33f, 0.235f, 0.165f) };
            for (int i = 0; i < rows; i++)
            {
                var mat = Palette.CreateLit("FloorPlank" + i, tones[i % tones.Length], 0f, 0.3f);
                float z = zStart - i * 0.165f - 0.08f;
                CreateBox("FloorPlank_" + i, _roomRoot, new Vector3(0f, -0.015f, z), new Vector3(halfW * 2f + 0.4f, 0.03f, 0.161f), mat);
            }

            // walls
            CreateBox("WallBack", _roomRoot, new Vector3(0f, ceilY * 0.5f, backZ + 0.06f), new Vector3(halfW * 2f + 0.5f, ceilY + 0.2f, 0.12f), _wallMat);
            CreateBox("WallLeft", _roomRoot, new Vector3(-halfW - 0.06f, ceilY * 0.5f, (backZ + frontZ) * 0.5f), new Vector3(0.12f, ceilY + 0.2f, backZ - frontZ + 0.5f), _wallMat);
            CreateBox("WallRight", _roomRoot, new Vector3(halfW + 0.06f, ceilY * 0.5f, (backZ + frontZ) * 0.5f), new Vector3(0.12f, ceilY + 0.2f, backZ - frontZ + 0.5f), _wallMat);
            CreateBox("WallFront", _roomRoot, new Vector3(0f, ceilY * 0.5f, frontZ - 0.06f), new Vector3(halfW * 2f + 0.5f, ceilY + 0.2f, 0.12f), _wallDarkMat);
            CreateBox("Ceiling", _roomRoot, new Vector3(0f, ceilY + 0.05f, (backZ + frontZ) * 0.5f), new Vector3(halfW * 2f + 0.5f, 0.1f, backZ - frontZ + 0.5f), _ceilingMat);

            // baseboards & wall trims
            CreateBox("BaseboardBack", _roomRoot, new Vector3(0f, 0.055f, backZ - 0.012f), new Vector3(halfW * 2f, 0.11f, 0.025f), _trimMat);
            CreateBox("BaseboardLeft", _roomRoot, new Vector3(-halfW + 0.012f, 0.055f, (backZ + frontZ) * 0.5f), new Vector3(0.025f, 0.11f, backZ - frontZ), _trimMat);
            CreateBox("BaseboardRight", _roomRoot, new Vector3(halfW - 0.012f, 0.055f, (backZ + frontZ) * 0.5f), new Vector3(0.025f, 0.11f, backZ - frontZ), _trimMat);

            // accent wall panel behind the desk (subtle inset frame)
            CreateBox("WallPanel", _roomRoot, new Vector3(-0.14f, 1.42f, backZ - 0.008f), new Vector3(1.72f, 1.26f, 0.016f), _wallDarkMat);
            CreateBox("WallPanelEdgeL", _roomRoot, new Vector3(-1.01f, 1.42f, backZ - 0.018f), new Vector3(0.018f, 1.28f, 0.022f), _trimMat);
            CreateBox("WallPanelEdgeR", _roomRoot, new Vector3(0.73f, 1.42f, backZ - 0.018f), new Vector3(0.018f, 1.28f, 0.022f), _trimMat);
            CreateBox("WallPanelEdgeT", _roomRoot, new Vector3(-0.14f, 2.06f, backZ - 0.018f), new Vector3(1.76f, 0.018f, 0.022f), _trimMat);

            // floating shelf with LED strip under it
            CreateBox("Shelf", _roomRoot, new Vector3(-0.20f, 1.66f, backZ - 0.10f), new Vector3(1.30f, 0.035f, 0.20f), _woodMat);
            var ledMat = Palette.Get("LED_Cyan");
            CreateBox("ShelfLED", _roomRoot, new Vector3(-0.20f, 1.638f, backZ - 0.185f), new Vector3(1.24f, 0.008f, 0.012f), ledMat);

            // shelf decor: small part boxes
            string[] cols = { "#ef4444", "#3b82f6", "#f59e0b", "#22d3ee" };
            for (int i = 0; i < 4; i++)
            {
                Color c;
                ColorUtility.TryParseHtmlString(cols[i], out c);
                var m = Palette.CreateLit("ShelfBox" + i, c * 0.85f, 0.05f, 0.45f);
                CreateBox("ShelfBox_" + i, _roomRoot, new Vector3(0.02f + i * 0.155f, 1.66f + 0.018f + 0.07f, backZ - 0.11f), new Vector3(0.13f, 0.14f + (i % 2) * 0.04f, 0.14f), m);
            }

            // ceiling light panel (soft glow)
            var ceilGlow = Palette.CreateLit("CeilingGlow", new Color(1f, 0.93f, 0.82f), 0f, 0.3f, 1.5f);
            CreateBox("CeilingLight", _roomRoot, new Vector3(0.1f, ceilY - 0.03f, -0.35f), new Vector3(0.9f, 0.03f, 0.22f), ceilGlow);
        }

        // ------------------------------------------------------------------ props / materials
        private static string ExtractVariant(string prop, string matName)
        {
            if (string.IsNullOrEmpty(matName)) return "";
            int idx = matName.IndexOf(" (");
            if (idx > 0) matName = matName.Substring(0, idx);
            string prefix = prop + "_";
            if (!matName.StartsWith(prefix)) return "";
            return matName.Substring(prefix.Length).ToLowerInvariant();
        }

        private static Texture2D LoadPropTex(string prop, string token, string suffix)
        {
            if (!string.IsNullOrEmpty(token))
            {
                var t = Resources.Load<Texture2D>("Props/" + prop + "/" + prop + "_" + token + "_" + suffix);
                if (t != null) return t;
            }
            return Resources.Load<Texture2D>("Props/" + prop + "/" + prop + "_" + suffix);
        }

        private static Material PropMaterial(string prop, string token)
        {
            token = token ?? "";
            string key = prop + "|" + token;
            Material cached;
            if (PropMats.TryGetValue(key, out cached)) return cached;

            float metal = 0.18f, smooth = 0.42f;
            if (prop == "metal_office_desk") { metal = 0.55f; smooth = 112f / 100f * 0.5f; }
            else if (prop == "metal_toolbox" || prop == "metal_tool_chest") { metal = 0.6f; smooth = 0.42f; }
            else if (prop == "desk_lamp_arm_01") { metal = 0.55f; smooth = 0.46f; }
            else if (prop == "retro_multimeter") { metal = 0.2f; smooth = 0.45f; }
            else if (prop == "circuit_board") { metal = 0.25f; smooth = 0.5f; }
            if (token == "legs") { metal = 0.6f; smooth = 0.5f; }
            else if (token == "pillow") { metal = 0.0f; smooth = 0.35f; }

            var diff = LoadPropTex(prop, token, "diff_1k");
            var nor = LoadPropTex(prop, token, "nor_gl_1k");
            var m = Palette.CreateLit(prop + "_" + token, diff != null ? Color.white : new Color(0.6f, 0.6f, 0.62f), metal, smooth);
            if (diff != null)
            {
                m.SetTexture("_BaseMap", diff);
                m.SetTextureScale("_BaseMap", Vector2.one);
            }
            if (nor != null)
            {
                m.SetTexture("_BumpMap", nor);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale", 1f);
            }
            PropMats[key] = m;
            return m;
        }

        private static void ApplyPropMaterials(GameObject go, string prop)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                var src = renderers[r].sharedMaterials;
                if (src == null) continue;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string nm = src[i] != null ? src[i].name : "";
                    dst[i] = PropMaterial(prop, ExtractVariant(prop, nm));
                }
                renderers[r].sharedMaterials = dst;
            }
        }

        /// <summary>Instantiates a Poly Haven prop, aligns its bounds so bottom-center sits at (x, y, z).</summary>
        private static GameObject PlaceProp(string prop, Vector3 anchor, float yaw, float scale, Quaternion? extraRot = null, float metallicOverride = -1f)
        {
            var prefab = Resources.Load<GameObject>("Props/" + prop + "/" + prop);
            if (prefab == null) { Debug.LogWarning("[Workshop] Missing prop " + prop); return null; }
            var go = Object.Instantiate(prefab, _roomRoot, false);
            go.name = prop;
            ApplyPropMaterials(go, prop);
            Quaternion rot = extraRot ?? Quaternion.Euler(0f, yaw, 0f);
            go.transform.rotation = rot;
            go.transform.localScale = Vector3.one * scale;
            go.transform.position = Vector3.zero;
            Physics.SyncTransforms();
            var b = ComputeBounds(go);
            Vector3 offset = new Vector3(anchor.x - b.center.x, anchor.y - b.min.y, anchor.z - b.center.z);
            go.transform.position += offset;
            return go;
        }

        private static Bounds ComputeBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            bool first = true;
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs)
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static void BuildDesk()
        {
            PlaceProp("metal_office_desk", new Vector3(0f, 0f, 0.03f), 0f, 1f);
        }

        public static readonly Vector3 LampBasePos = new Vector3(-0.84f, DeskTopY, 0.39f);
        public const float LampYaw = 22f;
        // Warm light source sits a bit below the shade opening so the lamp itself doesn't blow out.
        public static readonly Vector3 LampHeadWorld = new Vector3(-0.585f, DeskTopY + 0.31f, 0.245f);

        private static void BuildProps()
        {
            // procedural desk lamp (clean articulated model, base sits flat on the desk)
            InstantiatePart("DeskLamp", _roomRoot, LampBasePos, Quaternion.Euler(0f, LampYaw, 0f));
            // multimeter on desk, left-front of the PC
            PlaceProp("retro_multimeter", new Vector3(-0.66f, DeskTopY, 0.02f), 28f, 0.55f);
            // office chair to the left of the desk (mostly behind the catalog panel)
            PlaceProp("modern_arm_chair_01", new Vector3(-1.32f, 0f, -0.28f), 98f, 0.92f);
            // toolbox on floor to the right-front of the desk
            PlaceProp("metal_toolbox", new Vector3(1.18f, 0f, -0.10f), -32f, 0.9f);
            // tool chest on floor left-back
            PlaceProp("metal_tool_chest", new Vector3(-1.42f, 0f, 0.05f), 28f, 1f);
            // PCB decor leaning on the shelf
            PlaceProp("circuit_board", new Vector3(-0.62f, 1.68f, 0.50f), 0f, 0.78f, Quaternion.Euler(-10f, 0f, 0f));
        }

        // ------------------------------------------------------------------ peripherals
        private static GameObject InstantiatePart(string model, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var prefab = Resources.Load<GameObject>("PCParts/" + model);
            if (prefab == null) { Debug.LogWarning("[Workshop] Missing part model " + model); return null; }
            // Wrapper keeps the requested pose while the FBX instance keeps its
            // imported root rotation (Blender Z-up -> Unity Y-up conversion).
            var anchor = new GameObject(model + "_Anchor");
            anchor.transform.SetParent(parent, false);
            anchor.transform.localPosition = localPos;
            anchor.transform.localRotation = localRot;
            var go = Object.Instantiate(prefab, anchor.transform, false);
            go.name = model;
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = Vector3.one;
            Palette.ApplyToRenderers(go);
            return anchor;
        }

        private static void BuildPeripherals(WorkshopContext ctx)
        {
            // desk mat
            var matGo = InstantiatePart("DeskMat", _roomRoot, new Vector3(0.40f, DeskTopY, -0.02f), Quaternion.identity);
            if (matGo != null) matGo.name = "DeskMat";

            // monitor (container so the world-space UI canvas is easy to attach)
            var monitor = new GameObject("MonitorAnchor").transform;
            monitor.SetParent(_roomRoot, false);
            monitor.position = MonitorPosition;
            monitor.rotation = Quaternion.Euler(0f, MonitorYaw, 0f);
            InstantiatePart("Monitor", monitor, Vector3.zero, Quaternion.identity);

            ctx.MonitorAnchor = monitor;

            InstantiatePart("Keyboard", _roomRoot, new Vector3(0.29f, DeskTopY + 0.002f, -0.055f), Quaternion.Euler(0f, -8f, 0f));
            InstantiatePart("Mouse", _roomRoot, new Vector3(0.57f, DeskTopY + 0.002f, -0.075f), Quaternion.Euler(0f, 4f, 0f));
        }

        // ------------------------------------------------------------------ lighting / camera
        private static void SetupLights()
        {
            var keyGo = new GameObject("Key Light (Directional)");
            keyGo.transform.SetParent(_roomRoot, false);
            keyGo.transform.rotation = Quaternion.Euler(50f, -34f, 0f);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.93f, 0.84f);
            key.intensity = 0.55f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.72f;
            key.shadowBias = 0.03f;
            key.shadowNormalBias = 0.35f;
            RenderSettings.sun = key;

            var lampGo = new GameObject("Desk Lamp Light");
            lampGo.transform.SetParent(_roomRoot, false);
            lampGo.transform.position = LampHeadWorld;
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.74f, 0.48f);
            lamp.intensity = 1.0f;
            lamp.range = 2.0f;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowStrength = 0.55f;

            var fillGo = new GameObject("Fill Light (Cool)");
            fillGo.transform.SetParent(_roomRoot, false);
            fillGo.transform.position = new Vector3(0.9f, 2.25f, -0.75f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.62f, 0.76f, 1f);
            fill.intensity = 0.7f;
            fill.range = 5f;
            fill.shadows = LightShadows.None;

            var rimGo = new GameObject("Monitor Glow Light");
            rimGo.transform.SetParent(_roomRoot, false);
            rimGo.transform.position = new Vector3(0.30f, DeskTopY + 0.36f, 0.14f);
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.45f, 0.72f, 1f);
            rim.intensity = 0.35f;
            rim.range = 0.9f;
            rim.shadows = LightShadows.None;

            // Soft cool fill from the viewer side so the open case interior stays readable
            var frontGo = new GameObject("Front Fill Light");
            frontGo.transform.SetParent(_roomRoot, false);
            frontGo.transform.position = new Vector3(-0.08f, 1.42f, -0.62f);
            var front = frontGo.AddComponent<Light>();
            front.type = LightType.Point;
            front.color = new Color(0.80f, 0.88f, 1f);
            front.intensity = 0.62f;
            front.range = 3.0f;
            front.shadows = LightShadows.None;
        }

        private static Camera SetupCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.025f, 0.035f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<OrbitCamera>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderShadows = true;

            // post-processing volume
            var volGo = new GameObject("PostFX Volume");
            volGo.transform.SetParent(_roomRoot, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.sharedProfile = profile;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.60f);
            bloom.highQualityFiltering.Override(true);

            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);

            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.0f);
            ca.contrast.Override(8f);
            ca.saturation.Override(4f);

            var vg = profile.Add<Vignette>(true);
            vg.intensity.Override(0.24f);
            vg.smoothness.Override(0.42f);
            return cam;
        }
    }
}
