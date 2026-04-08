using UnityEditor;
using UnityEngine;

public static class DebugPlayerGenerator
{
    [MenuItem("Tools/Temporary/Generate Debug FPS Player")]
    public static void GenerateDebugPlayer()
    {
        GameObject existing = GameObject.Find("DebugPlayer");
        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog("Debug Player Exists",
                "A GameObject named 'DebugPlayer' already exists. Replace it?",
                "Replace", "Cancel"))
            {
                return;
            }

            Object.DestroyImmediate(existing);
        }

        GameObject player = new GameObject("DebugPlayer");
        player.transform.position = new Vector3(0f, 2f, 0f);

        Camera oldMainCamera = Camera.main;
        if (oldMainCamera != null)
        {
            oldMainCamera.enabled = false;
            var oldListener = oldMainCamera.GetComponent<AudioListener>();
            if (oldListener != null) oldListener.enabled = false;
        }

        CharacterController characterController = player.AddComponent<CharacterController>();
        characterController.height = 1.8f;
        characterController.radius = 0.3f;
        characterController.center = new Vector3(0f, 0.9f, 0f);

        DebugFirstPersonController controller = player.AddComponent<DebugFirstPersonController>();

        GameObject cameraRoot = new GameObject("CameraPivot");
        cameraRoot.transform.SetParent(player.transform);
        cameraRoot.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        GameObject cameraGo = new GameObject("PlayerCamera");
        cameraGo.transform.SetParent(cameraRoot.transform);
        cameraGo.transform.localPosition = Vector3.zero;
        cameraGo.transform.localRotation = Quaternion.identity;

        Camera camera = cameraGo.AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 1500f;

        AudioListener listener = cameraGo.AddComponent<AudioListener>();
        listener.enabled = true;

        controller.cameraPivot = cameraRoot.transform;

        Selection.activeGameObject = player;
        EditorGUIUtility.PingObject(player);

        EditorUtility.DisplayDialog("Debug FPS Player Created",
            "Created 'DebugPlayer' with CharacterController + camera + mouse look controls.\n\n" +
            "Controls:\n" +
            "- Move: WASD\n" +
            "- Look: Mouse\n" +
            "- Jump: Space\n" +
            "- Sprint: Left Shift\n" +
            "- Unlock Cursor: Escape",
            "OK");
    }
}
