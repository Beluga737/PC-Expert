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
        public Transform StockAnchor;
        public Vector3[] FloorPcSlots;
        public GameObject DecorLevel2, DecorLevel3;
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
            BuildApartmentDetails(ctx);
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
                    RenderSettings.ambientIntensity = 0.66f;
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
            _wallMat = Palette.CreateLit("WallPaint", new Color(0.235f, 0.228f, 0.22f), 0f, 14f / 100f);
            _wallDarkMat = Palette.CreateLit("WallDark", new Color(0.145f, 0.14f, 0.135f), 0f, 18f / 100f);
            _ceilingMat = Palette.CreateLit("Ceiling", new Color(0.105f, 0.102f, 0.10f), 0f, 10f / 100f);
            _trimMat = Palette.CreateLit("TrimDark", new Color(0.075f, 0.074f, 0.072f), 0.15f, 0.4f);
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
            string[] cols = { "#8c5a4a", "#4f6c8a", "#b08446", "#4d8b96" };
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

        // ------------------------------------------------------------------ apartment details
        private static GameObject CreatePrim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            var rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        private static void BuildApartmentDetails(WorkshopContext ctx)
        {
            ctx.FloorPcSlots = new[]
            {
                new Vector3(-0.62f, 0f, -0.72f),
                new Vector3(0.72f, 0f, -0.78f),
                new Vector3(0.62f, 0f, -1.82f),
                new Vector3(-0.35f, 0f, -1.70f)
            };

            var wood = Palette.CreateLit("FurnWood", new Color(0.34f, 0.24f, 0.17f), 0f, 0.34f);
            var woodDark = Palette.CreateLit("FurnWoodDark", new Color(0.16f, 0.13f, 0.10f), 0f, 0.30f);
            var metal = Palette.CreateLit("FurnMetal", new Color(0.10f, 0.11f, 0.13f), 0.55f, 0.42f);
            var fabric = Palette.CreateLit("BedFabric", new Color(0.72f, 0.69f, 0.63f), 0f, 0.18f);
            var blanket = Palette.CreateLit("BedBlanket", new Color(0.16f, 0.25f, 0.29f), 0f, 0.20f);
            var pillow = Palette.CreateLit("BedPillow", new Color(0.82f, 0.79f, 0.72f), 0f, 0.20f);
            var rugOuter = Palette.CreateLit("RugOuter", new Color(0.11f, 0.13f, 0.16f), 0f, 0.12f);
            var rugInner = Palette.CreateLit("RugInner", new Color(0.19f, 0.21f, 0.24f), 0f, 0.12f);
            var cardboard = Palette.CreateLit("Cardboard", new Color(0.45f, 0.33f, 0.22f), 0f, 0.28f);
            var cardboard2 = Palette.CreateLit("Cardboard2", new Color(0.37f, 0.28f, 0.20f), 0f, 0.28f);
            var paper = Palette.CreateLit("Paper", new Color(0.80f, 0.78f, 0.72f), 0f, 0.25f);
            var screenMat = Palette.CreateLit("MailScreen", new Color(0.09f, 0.28f, 0.40f), 0f, 0.5f, 1.1f);
            var warmLightMat = Palette.CreateLit("WarmLamp", new Color(1f, 0.82f, 0.55f), 0f, 0.3f, 2.2f);
            var leafMat = Palette.CreateLit("PlantLeaf", new Color(0.16f, 0.32f, 0.20f), 0f, 0.28f);
            var potMat = Palette.CreateLit("PlantPot", new Color(0.35f, 0.23f, 0.17f), 0f, 0.35f);
            var artTeal = Palette.CreateLit("ArtTeal", new Color(0.18f, 0.36f, 0.42f), 0f, 0.30f);
            var artOchre = Palette.CreateLit("ArtOchre", new Color(0.55f, 0.38f, 0.18f), 0f, 0.30f);
            var artPlum = Palette.CreateLit("ArtPlum", new Color(0.34f, 0.22f, 0.30f), 0f, 0.30f);
            Color[] bookCols =
            {
                new Color(0.30f, 0.34f, 0.40f), new Color(0.48f, 0.34f, 0.22f),
                new Color(0.22f, 0.34f, 0.32f), new Color(0.50f, 0.43f, 0.30f)
            };

            // rug in the middle of the room
            CreateBox("RugOuter", _roomRoot, new Vector3(0f, 0.014f, -1.18f), new Vector3(1.62f, 0.012f, 1.12f), rugOuter);
            CreateBox("RugInner", _roomRoot, new Vector3(0f, 0.021f, -1.18f), new Vector3(1.40f, 0.008f, 0.90f), rugInner);

            // bed on the right-front side
            CreateBox("BedFrame", _roomRoot, new Vector3(1.56f, 0.16f, -1.34f), new Vector3(0.94f, 0.30f, 1.76f), woodDark);
            CreateBox("BedHeadboard", _roomRoot, new Vector3(1.56f, 0.55f, -2.25f), new Vector3(0.94f, 0.82f, 0.06f), wood);
            CreateBox("BedMattress", _roomRoot, new Vector3(1.56f, 0.40f, -1.34f), new Vector3(0.88f, 0.18f, 1.68f), fabric);
            CreateBox("BedBlanket", _roomRoot, new Vector3(1.56f, 0.505f, -1.03f), new Vector3(0.90f, 0.055f, 1.04f), blanket);
            CreateBox("BedPillow", _roomRoot, new Vector3(1.56f, 0.535f, -1.96f), new Vector3(0.58f, 0.10f, 0.34f), pillow);
            CreateBox("BedShelf", _roomRoot, new Vector3(1.99f, 1.48f, -1.30f), new Vector3(0.18f, 0.04f, 1.12f), wood);
            for (int i = 0; i < 5; i++)
            {
                var bm = Palette.CreateLit("BedBook" + i, bookCols[i % bookCols.Length], 0f, 0.3f);
                CreateBox("BedBook_" + i, _roomRoot, new Vector3(1.93f, 1.585f + (i % 2) * 0.02f, -1.74f + i * 0.11f),
                    new Vector3(0.12f, 0.17f + (i % 2) * 0.035f, 0.075f), bm);
            }
            CreatePrim(PrimitiveType.Cylinder, "BedShelfPlantPot", _roomRoot, new Vector3(1.94f, 1.58f, -0.92f), new Vector3(0.11f, 0.075f, 0.11f), potMat);
            CreatePrim(PrimitiveType.Sphere, "BedShelfPlantLeaves", _roomRoot, new Vector3(1.94f, 1.74f, -0.92f), new Vector3(0.20f, 0.18f, 0.20f), leafMat);
            CreateBox("WallArtR1Frame", _roomRoot, new Vector3(2.025f, 1.98f, -1.08f), new Vector3(0.035f, 0.48f, 0.36f), woodDark);
            CreateBox("WallArtR1", _roomRoot, new Vector3(2.002f, 1.98f, -1.08f), new Vector3(0.012f, 0.40f, 0.28f), artTeal);
            CreateBox("WallArtR2Frame", _roomRoot, new Vector3(2.025f, 1.96f, -1.54f), new Vector3(0.035f, 0.36f, 0.28f), woodDark);
            CreateBox("WallArtR2", _roomRoot, new Vector3(2.002f, 1.96f, -1.54f), new Vector3(0.012f, 0.28f, 0.20f), artOchre);

            // mail desk on the left-front side
            CreateBox("MailDeskTop", _roomRoot, new Vector3(-1.60f, 0.76f, -1.18f), new Vector3(0.92f, 0.045f, 0.64f), wood);
            for (int ix = 0; ix < 2; ix++)
                for (int iz = 0; iz < 2; iz++)
                    CreateBox("MailDeskLeg_" + ix + iz, _roomRoot, new Vector3(-1.99f + ix * 0.78f, 0.37f, -1.44f + iz * 0.52f),
                        new Vector3(0.05f, 0.74f, 0.05f), metal);
            CreateBox("MailDrawer", _roomRoot, new Vector3(-1.40f, 0.58f, -1.18f), new Vector3(0.34f, 0.28f, 0.52f), woodDark);
            CreateBox("MailDrawerHandle", _roomRoot, new Vector3(-1.225f, 0.62f, -1.18f), new Vector3(0.018f, 0.02f, 0.18f), metal);
            CreateBox("MailLaptopBase", _roomRoot, new Vector3(-1.64f, 0.793f, -1.18f), new Vector3(0.26f, 0.018f, 0.38f), metal);
            var lid = CreateBox("MailLaptopLid", _roomRoot, new Vector3(-1.75f, 0.895f, -1.18f), new Vector3(0.018f, 0.24f, 0.38f), metal);
            lid.transform.rotation = Quaternion.Euler(0f, 0f, 12f);
            var screen = CreateBox("MailLaptopScreen", _roomRoot, new Vector3(-1.736f, 0.892f, -1.18f), new Vector3(0.008f, 0.195f, 0.33f), screenMat);
            screen.transform.rotation = Quaternion.Euler(0f, 0f, 12f);
            CreateBox("MailKeyboard", _roomRoot, new Vector3(-1.48f, 0.806f, -1.18f), new Vector3(0.095f, 0.012f, 0.30f), woodDark);
            CreateBox("MailNotebook", _roomRoot, new Vector3(-1.54f, 0.79f, -0.96f), new Vector3(0.20f, 0.018f, 0.15f), paper);
            CreatePrim(PrimitiveType.Cylinder, "MailMug", _roomRoot, new Vector3(-1.40f, 0.815f, -0.98f), new Vector3(0.055f, 0.045f, 0.055f), paper);
            CreateBox("MailLampArm", _roomRoot, new Vector3(-1.96f, 0.96f, -1.34f), new Vector3(0.025f, 0.38f, 0.025f), metal);
            CreateBox("MailLampHead", _roomRoot, new Vector3(-1.86f, 1.14f, -1.34f), new Vector3(0.22f, 0.035f, 0.10f), metal);
            CreateBox("MailLampBulb", _roomRoot, new Vector3(-1.78f, 1.115f, -1.34f), new Vector3(0.10f, 0.015f, 0.07f), warmLightMat);
            CreateBox("MailStoolSeat", _roomRoot, new Vector3(-0.96f, 0.45f, -1.18f), new Vector3(0.38f, 0.06f, 0.38f), wood);
            CreateBox("MailStoolBase", _roomRoot, new Vector3(-0.96f, 0.22f, -1.18f), new Vector3(0.28f, 0.44f, 0.28f), woodDark);
            CreateBox("MailWallShelf", _roomRoot, new Vector3(-2.015f, 1.50f, -1.16f), new Vector3(0.16f, 0.04f, 0.94f), wood);
            for (int i = 0; i < 4; i++)
            {
                var bm = Palette.CreateLit("MailBook" + i, bookCols[i % bookCols.Length], 0f, 0.3f);
                CreateBox("MailBook_" + i, _roomRoot, new Vector3(-1.95f, 1.60f, -1.50f + i * 0.085f),
                    new Vector3(0.11f, 0.16f + (i % 3) * 0.025f, 0.055f), bm);
            }
            CreateBox("MailPinFrame", _roomRoot, new Vector3(-2.03f, 1.96f, -1.18f), new Vector3(0.03f, 0.50f, 0.66f), woodDark);
            CreateBox("MailPinBoard", _roomRoot, new Vector3(-2.008f, 1.96f, -1.18f), new Vector3(0.012f, 0.42f, 0.58f), artOchre);

            // storage / delivery corner on the left-front
            CreateBox("StockCabinet", _roomRoot, new Vector3(-1.62f, 0.36f, -2.05f), new Vector3(0.86f, 0.72f, 0.46f), woodDark);
            CreateBox("StockTop", _roomRoot, new Vector3(-1.62f, 0.735f, -2.05f), new Vector3(0.90f, 0.035f, 0.50f), wood);
            CreateBox("StockBoxA", _roomRoot, new Vector3(-1.82f, 0.85f, -2.06f), new Vector3(0.26f, 0.20f, 0.28f), cardboard);
            CreateBox("StockBoxB", _roomRoot, new Vector3(-1.48f, 0.83f, -2.02f), new Vector3(0.24f, 0.16f, 0.24f), cardboard2);
            CreateBox("StockShelfWall", _roomRoot, new Vector3(-2.015f, 1.78f, -2.05f), new Vector3(0.16f, 0.04f, 0.66f), wood);
            CreateBox("StockShelfBox1", _roomRoot, new Vector3(-1.95f, 1.87f, -2.22f), new Vector3(0.13f, 0.14f, 0.18f), cardboard2);
            CreateBox("StockShelfBox2", _roomRoot, new Vector3(-1.95f, 1.88f, -1.96f), new Vector3(0.13f, 0.16f, 0.20f), cardboard);
            CreateBox("StockShelfBox3", _roomRoot, new Vector3(-1.95f, 1.85f, -1.72f), new Vector3(0.13f, 0.10f, 0.14f), artTeal);
            var anchor = new GameObject("StockAnchor").transform;
            anchor.SetParent(_roomRoot, false);
            anchor.localPosition = new Vector3(-1.58f, 0.76f, -1.93f);
            ctx.StockAnchor = anchor;

            // back wall clock and print
            CreatePrim(PrimitiveType.Cylinder, "WallClockRim", _roomRoot, new Vector3(1.15f, 1.98f, 0.548f), new Vector3(0.26f, 0.018f, 0.26f), metal, Quaternion.Euler(90f, 0f, 0f));
            CreatePrim(PrimitiveType.Cylinder, "WallClockFace", _roomRoot, new Vector3(1.15f, 1.98f, 0.527f), new Vector3(0.22f, 0.008f, 0.22f), paper, Quaternion.Euler(90f, 0f, 0f));
            CreateBox("WallClockHandH", _roomRoot, new Vector3(1.18f, 1.985f, 0.515f), new Vector3(0.085f, 0.014f, 0.008f), metal);
            CreateBox("WallClockHandV", _roomRoot, new Vector3(1.15f, 2.02f, 0.515f), new Vector3(0.014f, 0.10f, 0.008f), metal);
            CreateBox("BackArtFrame", _roomRoot, new Vector3(-1.48f, 1.92f, 0.548f), new Vector3(0.46f, 0.58f, 0.03f), woodDark);
            CreateBox("BackArtPanel", _roomRoot, new Vector3(-1.48f, 1.92f, 0.530f), new Vector3(0.37f, 0.49f, 0.010f), artPlum);

            // apartment upgrades decor, activated by level
            var lvl2 = new GameObject("DecorLevel2");
            lvl2.transform.SetParent(_roomRoot, false);
            CreatePrim(PrimitiveType.Cylinder, "PlantPot", lvl2.transform, new Vector3(1.84f, 0.22f, -0.16f), new Vector3(0.27f, 0.22f, 0.27f), potMat);
            CreatePrim(PrimitiveType.Sphere, "PlantBushA", lvl2.transform, new Vector3(1.84f, 0.68f, -0.16f), new Vector3(0.46f, 0.62f, 0.46f), leafMat);
            CreatePrim(PrimitiveType.Sphere, "PlantBushB", lvl2.transform, new Vector3(1.72f, 0.52f, -0.08f), new Vector3(0.32f, 0.38f, 0.32f), leafMat);
            CreatePrim(PrimitiveType.Sphere, "PlantBushC", lvl2.transform, new Vector3(1.95f, 0.56f, -0.23f), new Vector3(0.30f, 0.40f, 0.30f), leafMat);
            CreateBox("Lvl2BackShelf", lvl2.transform, new Vector3(1.52f, 1.55f, 0.50f), new Vector3(0.62f, 0.04f, 0.16f), wood);
            CreateBox("Lvl2ShelfBoxA", lvl2.transform, new Vector3(1.36f, 1.65f, 0.49f), new Vector3(0.16f, 0.16f, 0.12f), artOchre);
            CreateBox("Lvl2ShelfBoxB", lvl2.transform, new Vector3(1.56f, 1.63f, 0.49f), new Vector3(0.14f, 0.12f, 0.12f), artTeal);
            CreateBox("Lvl2ShelfBoxC", lvl2.transform, new Vector3(1.73f, 1.66f, 0.49f), new Vector3(0.12f, 0.18f, 0.12f), cardboard2);
            CreateBox("Lvl2BedRunner", lvl2.transform, new Vector3(1.56f, 0.54f, -0.68f), new Vector3(0.92f, 0.04f, 0.34f), artOchre);

            var lvl3 = new GameObject("DecorLevel3");
            lvl3.transform.SetParent(_roomRoot, false);
            CreateBox("Lvl3Cabinet", lvl3.transform, new Vector3(1.76f, 0.72f, 0.33f), new Vector3(0.42f, 1.44f, 0.34f), woodDark);
            CreateBox("Lvl3CabinetTop", lvl3.transform, new Vector3(1.76f, 1.46f, 0.33f), new Vector3(0.46f, 0.035f, 0.38f), wood);
            for (int i = 0; i < 3; i++)
            {
                var bm = Palette.CreateLit("Lvl3Box" + i, bookCols[i % bookCols.Length], 0f, 0.3f);
                CreateBox("Lvl3ShelfThing_" + i, lvl3.transform, new Vector3(1.64f, 0.46f + i * 0.42f, 0.145f), new Vector3(0.26f, 0.22f, 0.05f), bm);
            }
            for (int i = 0; i < 9; i++)
            {
                float x = -1.55f + i * 0.36f;
                float y = 2.44f - Mathf.Abs(Mathf.Sin(i * 0.9f)) * 0.10f;
                var bulb = Palette.CreateLit("StringBulb" + i, new Color(1f, 0.78f, 0.48f), 0f, 0.3f, 2.6f);
                CreatePrim(PrimitiveType.Sphere, "StringLight_" + i, lvl3.transform, new Vector3(x, y, 0.50f), Vector3.one * 0.045f, bulb);
            }
            CreateBox("Lvl3Art", lvl3.transform, new Vector3(0.12f, 2.05f, 0.546f), new Vector3(0.50f, 0.26f, 0.025f), woodDark);
            CreateBox("Lvl3ArtInner", lvl3.transform, new Vector3(0.12f, 2.05f, 0.530f), new Vector3(0.42f, 0.18f, 0.010f), artTeal);

            ctx.DecorLevel2 = lvl2;
            ctx.DecorLevel3 = lvl3;
            lvl2.SetActive(false);
            lvl3.SetActive(false);

            var mailLightGo = new GameObject("Mail Desk Light");
            mailLightGo.transform.SetParent(_roomRoot, false);
            mailLightGo.transform.position = new Vector3(-1.70f, 1.25f, -1.12f);
            var mailLight = mailLightGo.AddComponent<Light>();
            mailLight.type = LightType.Point;
            mailLight.color = new Color(1f, 0.76f, 0.5f);
            mailLight.intensity = 0.45f;
            mailLight.range = 1.7f;
            mailLight.shadows = LightShadows.None;

            var ceilLightGo = new GameObject("Room Ceiling Light");
            ceilLightGo.transform.SetParent(_roomRoot, false);
            ceilLightGo.transform.position = new Vector3(0.05f, 2.38f, -1.15f);
            var ceilLight = ceilLightGo.AddComponent<Light>();
            ceilLight.type = LightType.Point;
            ceilLight.color = new Color(1f, 0.86f, 0.72f);
            ceilLight.intensity = 1.6f;
            ceilLight.range = 6.2f;
            ceilLight.shadows = LightShadows.None;

            var bedLightGo = new GameObject("Bed Corner Light");
            bedLightGo.transform.SetParent(_roomRoot, false);
            bedLightGo.transform.position = new Vector3(1.2f, 1.82f, -1.05f);
            var bedLight = bedLightGo.AddComponent<Light>();
            bedLight.type = LightType.Point;
            bedLight.color = new Color(1f, 0.82f, 0.64f);
            bedLight.intensity = 1.0f;
            bedLight.range = 3.4f;
            bedLight.shadows = LightShadows.None;
        }

        public static void SetApartmentLevel(WorkshopContext ctx, int level)
        {
            if (ctx == null) return;
            if (ctx.DecorLevel2 != null) ctx.DecorLevel2.SetActive(level >= 1);
            if (ctx.DecorLevel3 != null) ctx.DecorLevel3.SetActive(level >= 2);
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
            fill.color = new Color(0.74f, 0.83f, 1f);
            fill.intensity = 0.66f;
            fill.range = 5f;
            fill.shadows = LightShadows.None;

            var rimGo = new GameObject("Monitor Glow Light");
            rimGo.transform.SetParent(_roomRoot, false);
            rimGo.transform.position = new Vector3(0.30f, DeskTopY + 0.36f, 0.14f);
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.56f, 0.79f, 1f);
            rim.intensity = 0.30f;
            rim.range = 0.9f;
            rim.shadows = LightShadows.None;

            // Soft cool fill from the viewer side so the open case interior stays readable
            var frontGo = new GameObject("Front Fill Light");
            frontGo.transform.SetParent(_roomRoot, false);
            frontGo.transform.position = new Vector3(-0.08f, 1.42f, -0.62f);
            var front = frontGo.AddComponent<Light>();
            front.type = LightType.Point;
            front.color = new Color(0.86f, 0.90f, 1f);
            front.intensity = 0.60f;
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
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.042f);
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
            bloom.intensity.Override(0.28f);
            bloom.scatter.Override(0.60f);
            bloom.highQualityFiltering.Override(true);

            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);

            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.0f);
            ca.contrast.Override(6f);
            ca.saturation.Override(2f);

            var vg = profile.Add<Vignette>(true);
            vg.intensity.Override(0.24f);
            vg.smoothness.Override(0.42f);
            return cam;
        }
    }
}
