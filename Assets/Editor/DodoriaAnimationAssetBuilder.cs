using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class DodoriaAnimationAssetBuilder
{
    private const string GeneratedPath = "Assets/Resources/Bosses/Dodoria/Generated";
    private const string AnimationPath = "Assets/Animation/Dodoria";
    private const string ScenePath = "Assets/Scenes/Level_02.unity";
    private static readonly string[] Names = { "Idle", "Move", "Charge", "Beam", "Hurt", "Dying", "Stun", "Stomp", "Shockwave", "Dust" };
    private static readonly int[] Counts = { 5, 5, 3, 4, 3, 5, 5, 6, 2, 3 };
    private static readonly bool[] Loops = { true, true, true, false, false, false, true, false, true, false };

    static DodoriaAnimationAssetBuilder()
    {
        EditorApplication.delayCall += BuildIfNeeded;
    }

    [MenuItem("NRO/Dodoria/Rebuild Animation Clips and Controller")]
    public static void Rebuild()
    {
        Build();
    }

    private static void BuildIfNeeded()
    {
        Build();
    }

    private static void Build()
    {
        if (!AssetDatabase.IsValidFolder(GeneratedPath))
            return;
        EnsureFolder("Assets/Animation");
        EnsureFolder(AnimationPath);

        var clips = new AnimationClip[Names.Length];
        for (int a = 0; a < Names.Length; a++)
        {
            string clipPath = $"{AnimationPath}/{Names[a]}.anim";
            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (existing != null)
            {
                clips[a] = existing;
                continue;
            }

            var keys = new ObjectReferenceKeyframe[Counts[a] + (Loops[a] ? 1 : 0)];
            for (int i = 0; i < Counts[a]; i++)
            {
                string spritePath = $"{GeneratedPath}/{Names[a].ToLowerInvariant()}_{i}.png";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite == null)
                {
                    Debug.LogWarning($"Dodoria animation build deferred; missing sprite {spritePath}.");
                    return;
                }
                keys[i] = new ObjectReferenceKeyframe { time = i / 8f, value = sprite };
            }
            if (Loops[a])
                keys[Counts[a]] = new ObjectReferenceKeyframe { time = Counts[a] / 8f, value = keys[0].value };

            var clip = new AnimationClip { name = Names[a], frameRate = 8f, wrapMode = Loops[a] ? WrapMode.Loop : WrapMode.ClampForever };
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"), keys);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = Loops[a];
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, clipPath);
            clips[a] = clip;
        }

        const string controllerPath = AnimationPath + "/Dodoria.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        }

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        for (int i = 0; i < Names.Length; i++)
        {
            AnimatorState state = null;
            foreach (ChildAnimatorState child in stateMachine.states)
                if (child.state.name == Names[i]) { state = child.state; break; }
            if (state == null)
            {
                state = stateMachine.AddState(Names[i]);
                state.motion = clips[i];
                if (Names[i] == "Idle" && stateMachine.defaultState == null)
                    stateMachine.defaultState = state;
                EditorUtility.SetDirty(stateMachine);
            }
            else if (state.motion == null)
            {
                state.motion = clips[i];
                EditorUtility.SetDirty(state);
            }
        }

        AssignControllerToLevel2(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Dodoria animation clips/controller are ready. Stun and Stomp were omitted because the atlas has no separate character frames for them.");
    }

    private static void AssignControllerToLevel2(AnimatorController controller)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        bool changed = false;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in transforms)
            {
                if (t.name != "Boss_Dodoria")
                    continue;
                Animator animator = t.GetComponent<Animator>();
                if (animator == null)
                    animator = Undo.AddComponent<Animator>(t.gameObject);
                if (animator.runtimeAnimatorController != controller)
                {
                    Undo.RecordObject(animator, "Assign Dodoria Animator Controller");
                    animator.runtimeAnimatorController = controller;
                    EditorUtility.SetDirty(animator);
                    EditorSceneManager.MarkSceneDirty(scene);
                    changed = true;
                }
                if (changed)
                    EditorSceneManager.SaveScene(scene);
                if (openedHere)
                    EditorSceneManager.CloseScene(scene, true);
                return;
            }
        }

        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);
        Debug.LogWarning("Dodoria animation assets were created, but Boss_Dodoria was not found in Level_02.");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
