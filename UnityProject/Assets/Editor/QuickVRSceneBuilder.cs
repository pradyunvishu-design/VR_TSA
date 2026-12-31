using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VrTsa.QuickTest;

namespace VrTsa.QuickTest.Editor
{
    [InitializeOnLoad]
    public static class QuickVRSceneBuilder
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/QuickVRRoom.unity";

        static QuickVRSceneBuilder()
        {
            EditorApplication.delayCall += EnsureTestRoomExists;
        }

        [MenuItem("Tools/Quick VR/Rebuild Test Room")]
        public static void RebuildTestRoom()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog(
                    "Rebuild Quick VR Room",
                    "This replaces the generated smoke-test scene. Continue?",
                    "Rebuild",
                    "Cancel"))
            {
                return;
            }

            BuildTestRoom();
        }

        private static void EnsureTestRoomExists()
        {
            if (!File.Exists(ScenePath))
            {
                BuildTestRoom();
            }
        }

        private static void BuildTestRoom()
        {
            Directory.CreateDirectory(SceneFolder);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material floorMaterial = CreateMaterial("Floor", new Color(0.08f, 0.12f, 0.18f));
            Material wallMaterial = CreateMaterial("Wall", new Color(0.17f, 0.22f, 0.28f));
            Material cyanMaterial = CreateMaterial("Cyan", new Color(0.05f, 0.65f, 0.85f));
            Material amberMaterial = CreateMaterial("Amber", new Color(1f, 0.45f, 0.05f));
            Material greenMaterial = CreateMaterial("Green", new Color(0.18f, 0.75f, 0.38f));

            CreateCube("Floor", new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 12f), floorMaterial);
            CreateCube("North Wall", new Vector3(0f, 1.5f, 6f), new Vector3(12f, 3f, 0.2f), wallMaterial);
            CreateCube("South Wall", new Vector3(0f, 1.5f, -6f), new Vector3(12f, 3f, 0.2f), wallMaterial);
            CreateCube("East Wall", new Vector3(6f, 1.5f, 0f), new Vector3(0.2f, 3f, 12f), wallMaterial);
            CreateCube("West Wall", new Vector3(-6f, 1.5f, 0f), new Vector3(0.2f, 3f, 12f), wallMaterial);

            CreateCube("Center Platform", new Vector3(0f, 0.15f, 2f), new Vector3(3.5f, 0.3f, 2f), cyanMaterial);
            CreateCube("Left Pedestal", new Vector3(-3.5f, 0.75f, 2.5f), new Vector3(1.2f, 1.5f, 1.2f), amberMaterial);
            CreateCube("Right Pedestal", new Vector3(3.5f, 0.5f, 2.5f), new Vector3(1.2f, 1f, 1.2f), greenMaterial);

            for (int i = -4; i <= 4; i += 2)
            {
                CreateCube("Guide Tile " + i, new Vector3(i, 0.015f, -1.5f), new Vector3(0.8f, 0.03f, 0.8f), cyanMaterial);
            }

            GameObject rig = new GameObject("Quick VR Rig");
            rig.transform.position = new Vector3(0f, 0f, -3.5f);
            CharacterController controller = rig.AddComponent<CharacterController>();

            GameObject head = new GameObject("Head");
            head.transform.SetParent(rig.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            Camera camera = head.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.035f, 0.06f);
            head.tag = "MainCamera";
            head.AddComponent<AudioListener>();

            GameObject leftHand = CreateHand("Left Controller", rig.transform, cyanMaterial);
            GameObject rightHand = CreateHand("Right Controller", rig.transform, amberMaterial);

            QuickVRRig quickRig = rig.AddComponent<QuickVRRig>();
            SerializedObject serializedRig = new SerializedObject(quickRig);
            serializedRig.FindProperty("head").objectReferenceValue = head.transform;
            serializedRig.FindProperty("leftHand").objectReferenceValue = leftHand.transform;
            serializedRig.FindProperty("rightHand").objectReferenceValue = rightHand.transform;
            serializedRig.ApplyModifiedPropertiesWithoutUndo();

            GameObject sun = new GameObject("Directional Light");
            Light directional = sun.AddComponent<Light>();
            directional.type = LightType.Directional;
            directional.intensity = 1.1f;
            directional.color = new Color(0.85f, 0.92f, 1f);
            sun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            CreatePointLight("Cyan Light", new Vector3(-3f, 2.4f, 1f), new Color(0.1f, 0.65f, 1f));
            CreatePointLight("Amber Light", new Vector3(3f, 2.4f, 1f), new Color(1f, 0.45f, 0.1f));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Selection.activeGameObject = rig;
            EditorGUIUtility.PingObject(rig);
            Debug.Log("Quick VR room created. Enable OpenXR in Project Settings, connect the headset, and press Play.");
        }

        private static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = position;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            return cube;
        }

        private static GameObject CreateHand(string name, Transform parent, Material material)
        {
            GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hand.name = name;
            hand.transform.SetParent(parent, false);
            hand.transform.localScale = new Vector3(0.08f, 0.08f, 0.16f);
            hand.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(hand.GetComponent<Collider>());
            return hand;
        }

        private static void CreatePointLight(string name, Vector3 position, Color color)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.position = position;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 8f;
            light.intensity = 6f;
            light.color = color;
        }

        private static Material CreateMaterial(string name, Color color)
        {
            const string folder = "Assets/GeneratedMaterials";
            Directory.CreateDirectory(folder);
            string path = folder + "/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.color = color;
                EditorUtility.SetDirty(existing);
                return existing;
            }

            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            Material material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
