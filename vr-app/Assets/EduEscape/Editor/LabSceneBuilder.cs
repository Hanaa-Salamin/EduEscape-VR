using System.Collections.Generic;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace EduEscape.EditorTools
{
    /// <summary>
    /// Builds the complete lab in EduEscapeRoom.unity. Safe to run again: it replaces only the
    /// "EduEscapeLab" object and its own generated assets, and keeps the XR rig.
    /// </summary>
    public static class LabSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/EduEscapeRoom.unity";
        private const string LabName = "EduEscapeLab";
        private const float HalfX = 4.5f, HalfZ = 3.5f, Height = 3f, Wall = 0.16f, DoorHalf = 0.6f, DoorHeight = 2.2f, CorridorEnd = 6.2f;

        // Objects of the Unity VR template and the first prototype that the finished lab replaces.
        private static readonly string[] Replaced =
            { LabName, "Interactables", "UI", "Environment", "Teleport Area Setup", "Lighting", "NetworkingStations" };

        private static readonly (string component, string asset, System.Func<MeshBuilder> model, float tilt, float mass)[] Devices =
        {
            ("Router", "Router", DeviceModels.Router, -14, 0.5f),
            ("Switch", "Switch", DeviceModels.Switch, -22, 0.9f),
            ("Wireless Access Point", "AccessPoint", DeviceModels.AccessPoint, -58, 0.4f),
            ("Network Interface Card", "NetworkInterfaceCard", DeviceModels.NetworkCard, -52, 0.2f),
            ("Ethernet Cable", "EthernetCable", DeviceModels.EthernetCable, -40, 0.2f),
        };

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        [MenuItem("EduEscape/1. Build Lab Scene")]
        public static void Build()
        {
            LabAssets.Create();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects().Where(g => Replaced.Contains(g.name)).ToArray()) Object.DestroyImmediate(go);

            var lab = new GameObject(LabName).transform;
            var environment = Child("Environment", lab);
            var managers = Child("Managers", lab);
            var ui = Child("UI", lab);

            var content = managers.gameObject.AddComponent<ContentService>();
            var quiz = managers.gameObject.AddComponent<QuizController>();

            Room(environment);
            Corridor(environment);
            Decoration(environment);
            Teleport(environment, "RoomFloor", V(0, 0, 0), V(HalfX * 2 - 0.5f, 0.02f, HalfZ * 2 - 0.5f));

            var devices = Stations(lab, content);
            var door = Door(lab, quiz, out var exitZone);

            Mount(UiBuilder.Quiz(ui, quiz).transform, V(2.05f, 1.55f, HalfZ - 0.03f));
            UiBuilder.WelcomeBoard(ui);
            Mount(ui.Find("WelcomeBoard"), V(-2.05f, 1.55f, HalfZ - 0.03f));
            var message = UiBuilder.Message(ui);
            var info = managers.gameObject.AddComponent<DeviceInfoController>();
            UiBuilder.Assign(info, ("content", content), ("devices", devices.Cast<Object>().ToArray()), ("button", UiBuilder.InfoButton(ui)), ("panel", UiBuilder.Info(ui)));
            var game = managers.gameObject.AddComponent<GameManager>();
            UiBuilder.Assign(game, ("content", content), ("quiz", quiz), ("exitZone", exitZone), ("message", message));

            Rig();
            Lighting(lab);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("EduEscape: lab scene built");
        }

        // ---------------------------------------------------------------- room

        private static void Room(Transform parent)
        {
            var m = new MeshBuilder();
            for (var x = 0; x < 9; x++)
                for (var z = 0; z < 7; z++)
                {
                    float x0 = -HalfX + x, z0 = -HalfZ + z;
                    m.Paint((x + z) % 2 == 0 ? Swatch.Floor : Swatch.FloorAlt);
                    m.Polygon(Vector3.up, V(x0, 0, z0), V(x0 + 1, 0, z0), V(x0 + 1, 0, z0 + 1), V(x0, 0, z0 + 1));
                }
            m.Paint(Swatch.Ceiling).Polygon(Vector3.down, V(-HalfX, Height, -HalfZ), V(HalfX, Height, -HalfZ), V(HalfX, Height, HalfZ), V(-HalfX, Height, HalfZ));

            WallPiece(m, V(-HalfX, 0, 0), HalfZ * 2, 90);
            WallPiece(m, V(HalfX, 0, 0), HalfZ * 2, -90);
            WallPiece(m, V(0, 0, -HalfZ), HalfX * 2, 0);
            var side = HalfX - DoorHalf;                                      // front wall: two parts and the piece above the door
            WallPiece(m, V(-DoorHalf - side / 2, 0, HalfZ), side, 180);
            WallPiece(m, V(DoorHalf + side / 2, 0, HalfZ), side, 180);
            m.Origin().Paint(Swatch.Wall).Box(V(0, (DoorHeight + Height) / 2, HalfZ + Wall / 2), V(DoorHalf * 2, Height - DoorHeight, Wall));
            m.Paint(Swatch.LightGrey).Box(V(0, Height - 0.05f, HalfZ - 0.014f), V(DoorHalf * 2, 0.1f, 0.028f));

            foreach (var x in new[] { -2.7f, 0f, 2.7f })                      // ceiling light panels
                foreach (var z in new[] { -1.7f, 1.7f })
                {
                    m.Paint(Swatch.LightGrey).Box(V(x, Height - 0.015f, z), V(1.3f, 0.03f, 0.7f));
                    m.Paint(Swatch.White, Surface.Glow).Box(V(x, Height - 0.025f, z), V(1.2f, 0.03f, 0.6f));
                }
            var room = m.Create("Room", parent, true);
            Solid(room, V(0, -0.1f, 0), V(HalfX * 2, 0.2f, HalfZ * 2));
            Solid(room, V(0, Height + 0.1f, 0), V(HalfX * 2, 0.2f, HalfZ * 2));
            Solid(room, V(-HalfX - 0.25f, Height / 2, 0), V(0.5f, Height, HalfZ * 2 + 1));
            Solid(room, V(HalfX + 0.25f, Height / 2, 0), V(0.5f, Height, HalfZ * 2 + 1));
            Solid(room, V(0, Height / 2, -HalfZ - 0.25f), V(HalfX * 2, Height, 0.5f));
            Solid(room, V(-DoorHalf - side / 2, Height / 2, HalfZ + Wall / 2), V(side, Height, Wall));
            Solid(room, V(DoorHalf + side / 2, Height / 2, HalfZ + Wall / 2), V(side, Height, Wall));
            Solid(room, V(0, (DoorHeight + Height) / 2, HalfZ + Wall / 2), V(DoorHalf * 2, Height - DoorHeight, Wall));
        }

        /// <summary>A wall that looks to local +Z: light upper part, dark lower part and a light strip.</summary>
        private static void WallPiece(MeshBuilder m, Vector3 position, float width, float yaw)
        {
            m.At(position, V(0, yaw, 0));
            m.Paint(Swatch.Wall).Box(V(0, Height / 2, -Wall / 2), V(width, Height, Wall));
            m.Paint(Swatch.WallLow).Box(V(0, 0.45f, 0.008f), V(width, 0.9f, 0.016f));
            m.Paint(Swatch.Cyan, Surface.Glow).Box(V(0, 0.915f, 0.009f), V(width, 0.018f, 0.014f));
            m.Paint(Swatch.Navy).Box(V(0, 0.05f, 0.014f), V(width, 0.1f, 0.028f));
            m.Paint(Swatch.LightGrey).Box(V(0, Height - 0.05f, 0.014f), V(width, 0.1f, 0.028f));
            m.Origin();
        }

        private static void Corridor(Transform parent)
        {
            const float w = 0.9f;
            var m = new MeshBuilder();
            float z0 = HalfZ, z1 = CorridorEnd, zc = (z0 + z1) / 2, len = z1 - z0;
            m.Paint(Swatch.FloorAlt).Box(V(0, -0.05f, zc), V(w * 2, 0.1f, len));
            m.Paint(Swatch.Wall).Box(V(-w - 0.05f, 1.3f, zc + 0.08f), V(0.1f, 2.6f, len - 0.16f)).Box(V(w + 0.05f, 1.3f, zc + 0.08f), V(0.1f, 2.6f, len - 0.16f));
            m.Paint(Swatch.Ceiling).Box(V(0, 2.65f, zc + 0.08f), V(w * 2 + 0.2f, 0.1f, len - 0.16f));
            m.Paint(Swatch.Navy).Box(V(0, 1.3f, z1 + 0.05f), V(w * 2 + 0.2f, 2.7f, 0.1f));
            m.Paint(Swatch.Green, Surface.Glow).Box(V(0, 1.45f, z1 - 0.01f), V(1.2f, 0.03f, 0.02f)).Box(V(0, 0.95f, z1 - 0.01f), V(1.2f, 0.03f, 0.02f));
            m.Paint(Swatch.White, Surface.Glow).Box(V(0, 2.59f, zc), V(0.5f, 0.02f, 1.6f));
            var corridor = m.Create("Corridor", parent, true);
            Solid(corridor, V(0, -0.1f, zc), V(w * 2 + 1, 0.2f, len));
            Solid(corridor, V(-w - 0.25f, 1.3f, zc), V(0.5f, 2.6f, len));
            Solid(corridor, V(w + 0.25f, 1.3f, zc), V(0.5f, 2.6f, len));
            Solid(corridor, V(0, 1.3f, z1 + 0.25f), V(w * 2 + 1, 2.6f, 0.5f));
            UiBuilder.Sign("ExitText", parent, V(0, 1.2f, z1 - 0.02f), Vector3.zero, new Vector2(1.5f, 0.4f), 2.2f, Color.white, "WAY OUT");
        }

        // ---------------------------------------------------------------- stations and devices

        private static NetworkDevice[] Stations(Transform lab, ContentService content)
        {
            var parent = Child("NetworkingStations", lab);
            var places = new[]
            {
                (V(0, 0, 0.35f), 0f, false),                                   // router: island in the middle
                (V(-HalfX + 0.42f, 0, -1.35f), -90f, true), (V(-HalfX + 0.42f, 0, 1.35f), -90f, true),
                (V(HalfX - 0.42f, 0, 1.35f), 90f, true), (V(HalfX - 0.42f, 0, -1.35f), 90f, true),
            };
            var result = new List<NetworkDevice>();
            for (var i = 0; i < Devices.Length; i++)
            {
                var (component, asset, model, tilt, mass) = Devices[i];
                var (position, yaw, wall) = places[i];
                var station = Child(asset + "Station", parent);
                station.localPosition = position;
                station.localEulerAngles = V(0, yaw, 0);

                var prefab = DevicePrefab(component, asset, model(), mass);
                var size = prefab.GetComponent<MeshFilter>().sharedMesh.bounds.size;
                var rotation = Quaternion.Euler(tilt, 0, 0);
                var lift = Mathf.Abs(Mathf.Sin(tilt * Mathf.Deg2Rad)) * size.z / 2 + Mathf.Cos(tilt * Mathf.Deg2Rad) * size.y / 2;
                var home = V(0, 0.965f + lift, -0.06f);

                Desk(station, asset, wall, size, home, rotation);
                var device = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station);
                device.name = asset;
                device.transform.SetLocalPositionAndRotation(home, rotation);
                var networkDevice = device.GetComponent<NetworkDevice>();
                result.Add(networkDevice);

                var sign = wall
                    ? UiBuilder.Sign("Label", station, V(0, 1.86f, 0.345f), Vector3.zero, new Vector2(1.1f, 0.22f), 1.9f, Color.white, component)
                    : UiBuilder.Sign("Label", station, V(0, 0.70f, -0.392f), Vector3.zero, new Vector2(0.95f, 0.2f), 1.6f, Color.white, component);
                UiBuilder.Assign(sign.gameObject.AddComponent<StationLabel>(), ("content", content), ("device", networkDevice), ("label", sign));
            }
            return result.ToArray();
        }

        private static GameObject DevicePrefab(string component, string asset, MeshBuilder model, float mass)
        {
            var go = model.Create(asset, null, false, true);
            var bounds = go.GetComponent<MeshFilter>().sharedMesh.bounds;
            var box = go.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = Vector3.Max(bounds.size, Vector3.one * 0.03f);

            var body = go.AddComponent<Rigidbody>();
            body.mass = mass;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;   // does not pass through walls while held
            grab.useDynamicAttach = true;
            grab.trackRotation = true;
            grab.throwOnDetach = false;
            grab.selectMode = InteractableSelectMode.Multiple;

            UiBuilder.Assign(go.AddComponent<NetworkDevice>(), ("componentName", component),
                ("roomBounds", new Bounds(V(0, 1.45f, 0), V(HalfX * 2, 3.1f, HalfZ * 2))));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"Assets/EduEscape/Prefabs/Devices/{asset}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void Desk(Transform station, string name, bool wall, Vector3 device, Vector3 home, Quaternion tilt)
        {
            var m = new MeshBuilder();
            const float w = 1.3f, d = 0.7f;
            m.Paint(Swatch.White).Box(V(0, 0.885f, 0), V(w, 0.05f, d), 0.012f);
            if (wall)
            {
                foreach (var x in new[] { -0.58f, 0.58f }) m.Paint(Swatch.DarkGrey).Box(V(x, 0.43f, 0), V(0.05f, 0.86f, d - 0.1f), 0.01f);
                m.Paint(Swatch.Grey).Box(V(0, 0.55f, d / 2 - 0.08f), V(1.12f, 0.45f, 0.02f));
                m.Paint(Swatch.Navy).Box(V(0, 1.84f, d / 2 + 0.03f), V(w, 0.40f, 0.04f), 0.012f);                   // sign with the name
                m.Paint(Swatch.Cyan, Surface.Glow).Box(V(0, 1.705f, d / 2 + 0.008f), V(1.1f, 0.012f, 0.006f));
                m.Paint(Swatch.White, Surface.Glow).Box(V(0, 2.07f, d / 2 - 0.02f), V(1.1f, 0.02f, 0.05f));
            }
            else
            {
                m.Paint(Swatch.Navy).Box(V(0, 0.45f, 0), V(w - 0.2f, 0.82f, d - 0.14f), 0.02f);
                m.Paint(Swatch.WallLow).Box(V(0, 0.70f, -d / 2 + 0.01f), V(1.04f, 0.24f, 0.09f), 0.01f);
                m.Paint(Swatch.Cyan, Surface.Glow).Box(V(0, 0.06f, 0), V(w - 0.16f, 0.02f, d - 0.10f));
            }
            // Display plate and a stand with the same tilt as the device
            var plate = Mathf.Clamp(device.x + 0.14f, 0.4f, 0.75f);
            m.Paint(Swatch.Cyan, Surface.Glow).Box(V(0, 0.916f, -0.06f), V(plate + 0.02f, 0.012f, 0.42f));
            m.Paint(Swatch.DarkGrey).Box(V(0, 0.925f, -0.06f), V(plate, 0.03f, 0.40f), 0.006f);
            m.Matrix = Matrix4x4.TRS(home + tilt * V(0, -device.y / 2 - 0.007f, 0), tilt, Vector3.one);
            m.Paint(Swatch.Black).Box(Vector3.zero, V(Mathf.Min(device.x * 0.5f, 0.2f), 0.012f, device.z * 0.7f), 0.003f);
            m.Matrix = Matrix4x4.TRS(V(0, 0.94f, 0.02f), Quaternion.identity, Vector3.one);
            var post = home.y - 0.94f - device.y / 2;
            if (post > 0.03f) m.Box(V(0, post / 2, 0), V(0.06f, post, 0.03f), 0.003f);
            m.Origin();

            var desk = m.Create(name + "Desk", station, true);
            Solid(desk, V(0, 0.455f, 0), V(w, 0.91f, d));
            Solid(desk, V(0, 0.925f, -0.06f), V(plate, 0.03f, 0.40f));
            if (wall) Solid(desk, V(0, 1.84f, d / 2 + 0.04f), V(w, 0.4f, 0.08f));
        }

        // ---------------------------------------------------------------- exit door

        private static ExitDoor Door(Transform lab, QuizController quiz, out ExitZone exitZone)
        {
            var root = Child("ExitDoor", lab);
            root.localPosition = V(0, 0, HalfZ);

            var frame = new MeshBuilder();
            frame.Paint(Swatch.DarkGrey);
            foreach (var x in new[] { -1f, 1f }) frame.Box(V(x * (DoorHalf + 0.06f), DoorHeight / 2, 0.03f), V(0.12f, DoorHeight, Wall + 0.14f), 0.012f);
            frame.Box(V(0, DoorHeight + 0.06f, 0.03f), V(DoorHalf * 2 + 0.24f, 0.12f, Wall + 0.14f), 0.012f);
            frame.Paint(Swatch.DarkGreen).Box(V(0, DoorHeight + 0.36f, -0.05f), V(0.74f, 0.27f, 0.07f), 0.015f);
            frame.Paint(Swatch.Navy).Box(V(1.02f, 1.25f, -0.015f), V(0.20f, 0.30f, 0.04f), 0.01f);
            frame.Create("DoorFrame", root, true);
            UiBuilder.Sign("ExitSign", root, V(0, DoorHeight + 0.36f, -0.088f), Vector3.zero, new Vector2(0.7f, 0.25f), 2.1f, Color.white, "EXIT");
            var status = UiBuilder.Sign("LockStatus", root, V(1.02f, 1.20f, -0.037f), Vector3.zero, new Vector2(0.18f, 0.07f), 0.4f, Color.white, "LOCKED");

            Transform Leaf(string name, float direction)
            {
                var m = new MeshBuilder();
                m.Paint(Swatch.Silver, Surface.Metal).Box(V(0, DoorHeight / 2, 0), V(DoorHalf - 0.004f, DoorHeight - 0.01f, 0.07f), 0.008f);
                m.Paint(Swatch.WallLow).Box(V(0, 0.55f, 0), V(DoorHalf - 0.12f, 0.8f, 0.08f), 0.006f);
                m.Paint(Swatch.Clear).Box(V(0, 1.62f, 0), V(DoorHalf - 0.22f, 0.62f, 0.078f), 0.006f);
                m.Paint(Swatch.DarkGrey, Surface.Metal).Box(V(-direction * 0.225f, 1.1f, -0.055f), V(0.03f, 0.34f, 0.03f), 0.006f);
                var leaf = m.Create(name, root, false);
                leaf.transform.localPosition = V(direction * DoorHalf / 2, 0, Wall / 2);
                return leaf.transform;
            }
            var left = Leaf("DoorLeafLeft", -1);
            var right = Leaf("DoorLeafRight", 1);

            var lights = new List<Object>();
            void Light(string name, Vector3 position, Vector3 size)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(cube.GetComponent<Collider>());
                cube.name = name;
                cube.transform.SetParent(root, false);
                cube.transform.localPosition = position;
                cube.transform.localScale = size;
                var r = cube.GetComponent<Renderer>();
                r.sharedMaterial = LabAssets.Locked;
                r.shadowCastingMode = ShadowCastingMode.Off;
                lights.Add(r);
            }
            Light("LightLeft", V(-DoorHalf - 0.06f, DoorHeight / 2, -0.124f), V(0.025f, DoorHeight - 0.1f, 0.006f));
            Light("LightRight", V(DoorHalf + 0.06f, DoorHeight / 2, -0.124f), V(0.025f, DoorHeight - 0.1f, 0.006f));
            Light("LightTop", V(0, DoorHeight + 0.06f, -0.124f), V(DoorHalf * 2 + 0.14f, 0.025f, 0.006f));
            Light("LockLamp", V(1.02f, 1.31f, -0.038f), V(0.09f, 0.09f, 0.006f));

            // One collider closes the doorway and is also the target that the player selects.
            var blocker = root.gameObject.AddComponent<BoxCollider>();
            blocker.center = V(0, DoorHeight / 2, 0.06f);
            blocker.size = V(DoorHalf * 2 + 0.05f, DoorHeight, 0.18f);
            var interactable = root.gameObject.AddComponent<XRSimpleInteractable>();
            interactable.colliders.Clear();
            interactable.colliders.Add(blocker);

            var floor = Teleport(root, "ExitFloor", V(0, 0, 1.45f), V(1.4f, 0.02f, 2.1f));
            var door = root.gameObject.AddComponent<ExitDoor>();
            UiBuilder.Assign(door, ("quiz", quiz), ("interactable", interactable), ("leftLeaf", left), ("rightLeaf", right), ("blocker", blocker),
                ("exitFloor", floor), ("indicators", lights.ToArray()), ("lockedMaterial", LabAssets.Locked), ("unlockedMaterial", LabAssets.Unlocked), ("statusText", status));
            floor.SetActive(false);

            var zone = Child("ExitZone", root);
            var box = zone.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = V(0, 1.3f, 1.65f);
            box.size = V(1.8f, 2.6f, 2.0f);
            zone.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            exitZone = zone.gameObject.AddComponent<ExitZone>();
            UiBuilder.Assign(exitZone, ("door", door), ("zone", box));
            return door;
        }

        // ---------------------------------------------------------------- decoration

        private static void Decoration(Transform parent)
        {
            var m = new MeshBuilder();
            foreach (var x in new[] { -3.85f, 3.85f }) Rack(m, V(x, 0, -HalfZ + 0.45f));
            foreach (var x in new[] { -3.95f, 3.95f }) Plant(m, V(x, 0, HalfZ - 0.5f));

            // Network diagram on the back wall: a decoration without text
            m.At(V(0, 1.6f, -HalfZ + 0.03f), V(0, 180, 0));
            m.Paint(Swatch.LightGrey).Box(Vector3.zero, V(3.0f, 1.5f, 0.04f), 0.012f);
            m.Paint(Swatch.White).Box(V(0, 0, -0.012f), V(2.9f, 1.4f, 0.04f));
            var hub = V(0, 0.08f, -0.036f);
            var nodes = new[] { V(0, 0.5f, -0.036f), V(-1.05f, 0.3f, -0.036f), V(1.05f, 0.3f, -0.036f), V(-1.05f, -0.4f, -0.036f), V(-0.35f, -0.45f, -0.036f), V(0.35f, -0.45f, -0.036f), V(1.05f, -0.4f, -0.036f) };
            m.Paint(Swatch.Grey);
            foreach (var n in nodes) m.Tube(new[] { hub, n }, 0.008f, 4);
            m.Paint(Swatch.Blue).Box(hub, V(0.42f, 0.16f, 0.03f), 0.01f);
            for (var i = 0; i < nodes.Length; i++)
                m.Paint(i == 0 ? Swatch.Navy : i < 3 ? Swatch.DarkGreen : Swatch.Amber).Box(nodes[i], V(0.3f, 0.17f, 0.03f), 0.01f);
            m.Origin();

            // Cable tray under the ceiling
            m.Paint(Swatch.Grey);
            foreach (var z in new[] { -0.17f, 0.17f }) m.Box(V(0, 2.72f, z), V(HalfX * 2 - 0.1f, 0.07f, 0.02f));
            for (var i = 0; i < 18; i++) m.Box(V(-4.25f + i * 0.5f, 2.695f, 0), V(0.03f, 0.015f, 0.34f));
            for (var i = 0; i < 4; i++) m.Box(V(-3.3f + i * 2.2f, 2.86f, 0), V(0.02f, 0.28f, 0.02f));
            var cables = new[] { Swatch.Blue, Swatch.Amber, Swatch.LightGrey, Swatch.Green, Swatch.Blue };
            for (var i = 0; i < cables.Length; i++)
                m.Paint(cables[i]).Tube(new[] { V(-4.4f, 2.715f, -0.11f + i * 0.055f), V(4.4f, 2.715f, -0.11f + i * 0.055f) }, 0.014f, 5);

            var decoration = m.Create("Decoration", parent, true);
            foreach (var x in new[] { -3.85f, 3.85f }) Solid(decoration, V(x, 1.05f, -HalfZ + 0.45f), V(0.7f, 2.1f, 0.75f));
            foreach (var x in new[] { -3.95f, 3.95f }) Solid(decoration, V(x, 0.5f, HalfZ - 0.5f), V(0.45f, 1f, 0.45f));
        }

        private static void Rack(MeshBuilder m, Vector3 p)                     // front looks to +Z
        {
            m.At(p, V(0, 180, 0));
            m.Paint(Swatch.Black).Box(V(0, 1.05f, 0.03f), V(0.66f, 2.1f, 0.64f), 0.01f);
            m.Paint(Swatch.DarkGrey);
            foreach (var x in new[] { -0.31f, 0.31f }) m.Box(V(x, 1.05f, -0.31f), V(0.05f, 2.06f, 0.06f), 0.006f);
            for (var u = 0; u < 11; u++)
            {
                var y = 0.2f + u * 0.165f;
                m.Paint(u % 4 == 3 ? Swatch.Navy : Swatch.DarkGrey).Box(V(0, y, -0.30f), V(0.56f, 0.14f, 0.04f), 0.005f);
                if (u % 3 == 1)
                    for (var i = 0; i < 10; i++) m.Paint(Swatch.Black).Box(V(-0.21f + i * 0.036f, y, -0.322f), V(0.026f, 0.05f, 0.004f));
                else
                    for (var i = 0; i < 6; i++) m.Paint(Swatch.Black).Box(V(-0.10f, y - 0.045f + i * 0.018f, -0.322f), V(0.30f, 0.006f, 0.004f));
                for (var i = 0; i < 3; i++)
                    m.Paint((u + i) % 4 == 0 ? Swatch.Amber : i == 2 ? Swatch.Cyan : Swatch.Green, Surface.Glow).Box(V(0.185f + i * 0.028f, y + 0.02f, -0.322f), V(0.012f, 0.012f, 0.005f));
            }
            m.Origin();
        }

        private static void Plant(MeshBuilder m, Vector3 p)
        {
            m.At(p).Paint(Swatch.Pot).Cylinder(0.14f, 0.36f, 16, 0.19f);
            m.At(p + V(0, 0.355f, 0)).Paint(Swatch.Wood).Cylinder(0.17f, 0.01f, 16);
            for (var i = 0; i < 14; i++)
            {
                var yaw = i * 137.5f;
                var lean = 14 + i % 5 * 11f;
                var length = 0.75f - i % 5 * 0.09f;
                m.At(p + V(0, 0.36f, 0), V(lean, yaw, 0)).Paint(i % 3 == 0 ? Swatch.LightGreen : Swatch.Leaf);
                m.Box(V(0, length * 0.3f, 0), V(0.012f, length * 0.6f, 0.012f));
                m.Box(V(0, length * 0.75f, 0), V(0.10f, length * 0.5f, 0.010f), 0.04f);
            }
            m.Origin();
        }

        // ---------------------------------------------------------------- systems

        private static GameObject Teleport(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var go = Child(name, parent).gameObject;
            go.transform.localPosition = position;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.center = V(0, -size.y / 2 + 0.002f, 0);
            var area = go.AddComponent<TeleportationArea>();
            area.interactionLayers = InteractionLayerMask.GetMask("Teleport");
            area.colliders.Clear();
            area.colliders.Add(box);
            return go;
        }

        private static void Rig()
        {
            var origin = Object.FindFirstObjectByType<XROrigin>() ?? throw new MissingReferenceException("XR Origin is missing from the scene");
            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(origin.gameObject) ?? origin.gameObject;
            root.transform.SetPositionAndRotation(V(0, 0, -1.9f), Quaternion.identity);
            if (origin.transform != root.transform) origin.transform.SetPositionAndRotation(V(0, 0, -1.9f), Quaternion.identity);
            if (origin.GetComponentInChildren<CharacterController>(true) == null) throw new MissingComponentException("The rig needs a CharacterController");

            // Walking, turning and teleporting stay. These could bypass the locked door or cause discomfort.
            foreach (var t in origin.GetComponentsInChildren<Transform>(true))
                if (t.name is "Jump" or "Grab Move" or "Climb") t.gameObject.SetActive(false);
        }

        private static void Lighting(Transform lab)
        {
            var parent = Child("Lighting", lab);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.40f, 0.43f, 0.47f);
            RenderSettings.fog = false;

            var sun = Child("SoftKeyLight", parent).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.eulerAngles = V(55, -35, 0);
            sun.intensity = 0.35f;
            sun.shadows = LightShadows.None;
            sun.lightmapBakeType = LightmapBakeType.Realtime;                  // shapes the movable devices
            RenderSettings.sun = sun;

            void Area(string name, Vector3 position, Vector2 size, float intensity)
            {
                var light = Child(name, parent).gameObject.AddComponent<Light>();
                light.type = LightType.Rectangle;
                light.transform.localPosition = position;
                light.transform.eulerAngles = V(90, 0, 0);
                light.areaSize = size;
                light.intensity = intensity;
                light.color = new Color(1f, 0.98f, 0.95f);
                light.lightmapBakeType = LightmapBakeType.Baked;
            }
            foreach (var x in new[] { -2.7f, 0f, 2.7f })
                foreach (var z in new[] { -1.7f, 1.7f }) Area("CeilingLight", V(x, Height - 0.06f, z), new Vector2(1.2f, 0.6f), 5f);
            Area("CorridorLight", V(0, 2.55f, 4.9f), new Vector2(0.5f, 1.6f), 3f);

            var probes = Child("LightProbes", parent).gameObject.AddComponent<LightProbeGroup>();
            var points = new List<Vector3>();
            for (var x = -4f; x <= 4.01f; x += 1.6f)
                for (var z = -3f; z <= 3.01f; z += 1.5f)
                    foreach (var y in new[] { 0.3f, 1.15f, 1.8f, 2.5f }) points.Add(V(x, y, z));
            probes.probePositions = points.ToArray();

            var reflection = Child("ReflectionProbe", parent).gameObject.AddComponent<ReflectionProbe>();
            reflection.transform.localPosition = V(0, 1.6f, -0.6f);
            reflection.size = V(HalfX * 2, Height, HalfZ * 2 + 1.2f);
            reflection.resolution = 128;
            reflection.mode = ReflectionProbeMode.Baked;
        }

        [MenuItem("EduEscape/2. Bake Lighting")]
        public static void Bake()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var settings = new LightingSettings
            {
                name = "LabLighting", bakedGI = true, realtimeGI = false, lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                lightmapResolution = 14, lightmapPadding = 3, lightmapMaxSize = 1024, directionalityMode = LightmapsMode.NonDirectional,
                directSampleCount = 32, indirectSampleCount = 160, environmentSampleCount = 32, maxBounces = 4, indirectScale = 1.6f, ao = true, aoMaxDistance = 0.4f,
                lightmapCompression = LightmapCompression.NormalQuality
            };
            Lightmapping.lightingSettings = LabAssets.SaveAsset(settings, "LabLighting.lighting");
            if (!Lightmapping.Bake()) throw new System.Exception("Light bake failed");
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"EduEscape: baked {LightmapSettings.lightmaps.Length} lightmap(s)");
        }

        private static Transform Child(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static void Mount(Transform t, Vector3 position) => t.SetPositionAndRotation(position, Quaternion.identity);

        private static void Solid(GameObject go, Vector3 centre, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }
    }
}
