using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;

namespace CW2.Scavenge.EditorTools
{
    /// <summary>
    /// Turns the Mixamo downloads in Assets/Art/Character into a ready-to-use player character:
    /// Humanoid import (all clips share Player_Skin's avatar), clip settings, a 2D-lit material,
    /// an Animator Controller and the PlayerCharacter prefab. Menu: CW2 / Set Up Player Character.
    /// </summary>
    public static class CharacterSetup
    {
        public const string Dir = "Assets/Art/Character";
        /// <summary>The look: the survivor model (rigged, no animation).</summary>
        public const string Skin = Dir + "/Player_Skin.fbx";
        /// <summary>Mixamo idle (on the old Alex model); it also defines the avatar every Mixamo clip uses.</summary>
        public const string IdleFile = Dir + "/Anim_Idle.fbx";
        public const string PrefabPath = Dir + "/PlayerCharacter.prefab";
        const string ControllerPath = Dir + "/PlayerCharacter.controller";
        const string MaterialPath = Dir + "/PlayerCharacter.mat";
        
        // Clip name in the controller -> file. The idle comes with the skin.
        static readonly (string state, string file)[] Clips =
        {
            ("Idle", IdleFile), ("Walk", Dir + "/Anim_Walk.fbx"), ("Climb", Dir + "/Anim_Climb.fbx"), ("ClimbDown", Dir + "/Anim_ClimbDown.fbx"), ("Search", Dir + "/Anim_Search.fbx"),
        };

        [MenuItem("CW2/Set Up Player Character")]
        public static void Setup()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return; }
            // 1. The Mixamo skeleton (from the idle file) gives the avatar for all Mixamo clips.
            ConfigureModel(IdleFile, null, "Idle");
            var mixamoAvatar = AssetDatabase.LoadAllAssetsAtPath(IdleFile).OfType<Avatar>().FirstOrDefault();
            if (mixamoAvatar == null || !mixamoAvatar.isHuman) { Debug.LogError("[CharacterSetup] Anim_Idle has no humanoid avatar"); return; }
            foreach (var (state, file) in Clips)
                if (file != IdleFile) ConfigureModel(file, mixamoAvatar, state);

            // 2. The look has its own skeleton: Humanoid retargets the Mixamo clips onto it.
            var skinImp = (ModelImporter)AssetImporter.GetAtPath(Skin);
            skinImp.animationType = ModelImporterAnimationType.Human;
            skinImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            skinImp.importAnimation = false;
            skinImp.importCameras = false; skinImp.importLights = false;
            skinImp.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Skin).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman) { Debug.LogError("[CharacterSetup] Player_Skin did not map to a humanoid avatar"); return; }
            Debug.Log("[CharacterSetup] skin avatar OK");

            // 3. Textures packed inside the FBX -> real files, then our material.
            string skinTexDir = Dir + "/Textures_Survivor";
            Directory.CreateDirectory(skinTexDir);
            ((ModelImporter)AssetImporter.GetAtPath(Skin)).ExtractTextures(skinTexDir);
            AssetDatabase.Refresh();
            Texture2D diffuse = null;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { skinTexDir }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (!(p.Contains("baseColor") || p.Contains("Diffuse"))) continue;
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                ti.alphaSource = TextureImporterAlphaSource.None; // the character must never be see-through
                ti.maxTextureSize = 2048;
                ti.SaveAndReimport();
                diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }

            var shader = Shader.Find("CW2/Character2D-Lit");
            if (shader == null) { Debug.LogError("[CharacterSetup] shader CW2/Character2D-Lit not found"); return; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, MaterialPath); }
            mat.shader = shader;
            mat.SetTexture("_MainTex", diffuse);
            // Slightly darker and colder than the texture, so he sits in the grey, snowy paintings.
            mat.SetColor("_White", new Color(0.95f, 0.97f, 1f, 1f));
            EditorUtility.SetDirty(mat);

            // 4. Animator Controller: four states, switched from code with CrossFade.
            AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var (state, file) in Clips)
            {
                var clip = LoadClip(file);
                var st = sm.AddState(state);
                st.motion = clip;
                if (state == "Idle") sm.defaultState = st;
            }

            // 5. Prefab: the model with our material, animator and 2D sorting.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Skin);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "PlayerCharacter";
            var animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            animator.runtimeAnimatorController = ctrl;
            animator.avatar = avatar;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
                r.sortingOrder = 5;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.updateWhenOffscreen = true;
            }
            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            Debug.Log("[CharacterSetup] done: " + PrefabPath);
        }

        static void ConfigureModel(string path, Avatar source, string state)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            imp.animationType = ModelImporterAnimationType.Human;
            if (source == null) imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            else { imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; imp.sourceAvatar = source; }
            imp.importCameras = false;
            imp.importLights = false;
            imp.importAnimation = true;
            if (source != null) imp.materialImportMode = ModelImporterMaterialImportMode.None;

            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = state;
                c.loopTime = true;
                // Movement comes from our code, so the whole root motion is baked into the pose,
                // centred on the body (this also removes the offset baked into Mixamo's ladder climb).
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = false; c.heightFromFeet = true;
                c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = false;
                if (state == "Climb" || state == "ClimbDown")
                {
                    // This ladder clip really rises ~1 m per cycle: send the rise to root motion (which we
                    // ignore), so he climbs on the spot and our code moves him up the ladder.
                    c.lockRootHeightY = false;
                    c.lockRootPositionXZ = false;
                }
                if (state == "Search")
                {
                    // 0.8 s - 5.6 s: bend down, reach, straighten up (the rest is standing still).
                    c.firstFrame = 24; c.lastFrame = 168;
                    c.loopTime = false;
                }
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }

        public static AnimationClip LoadClip(string file) =>
            AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));

        /// <summary>Puts the model in one frame of a clip (edit mode), e.g. so scenes are saved in the idle pose.</summary>
        public static void Pose(GameObject model, AnimationClip clip, float time)
        {
            var animator = model.GetComponent<Animator>();
            var graph = PlayableGraph.Create("CW2 pose");
            var output = AnimationPlayableOutput.Create(graph, "out", animator);
            var play = AnimationClipPlayable.Create(graph, clip);
            play.SetApplyFootIK(false);
            output.SetSourcePlayable(play);
            play.SetTime(time);
            graph.Evaluate();
            graph.Destroy();
        }

        /// <summary>
        /// Renders the four actions side by side to Logs/previews/Character.png and logs the model's
        /// height and how far each pose drifts from the origin (should be ~0).
        /// </summary>
        [MenuItem("CW2/Export Character Preview")]
        public static void Preview()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return; }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var light = new GameObject("Global Light").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var poses = new (string state, float t, float yaw)[]
                { ("Idle", 1f, 105f), ("Walk", 0.25f, 105f), ("Walk", 0.75f, -105f), ("Climb", 0.4f, 180f), ("Climb", 1.9f, 180f), ("ClimbDown", 0.4f, 180f), ("ClimbDown", 1.2f, 0f), ("Search", 1.7f, 35f) };
            const int W = 400, H = 640;
            var sheet = new Texture2D(W * poses.Length, H, TextureFormat.RGB24, false);
            for (int i = 0; i < poses.Length; i++)
            {
                var (state, t, yaw) = poses[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                var file = Clips.First(c => c.state == state).file;
                Pose(go, LoadClip(file), t);
                var r = go.GetComponentInChildren<SkinnedMeshRenderer>();
                var b = r.bounds;
                Debug.Log($"[CharacterSetup] {state} t={t}: height={b.size.y:0.00} minY={b.min.y:0.00} centreX={b.center.x:0.00} centreZ={b.center.z:0.00}");

                var cam = new GameObject("cam").AddComponent<Camera>();
                cam.orthographic = true; cam.orthographicSize = 1.1f; cam.aspect = (float)W / H;
                cam.transform.position = new Vector3(0f, 0.95f, -10f);
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.57f, 0.6f);
                var rt = new RenderTexture(W, H, 24);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                RenderTexture.active = null;
                sheet.SetPixels(i * W, 0, W, H, tex.GetPixels());
                Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(go); rt.Release();
            }
            sheet.Apply();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/previews"));
            Directory.CreateDirectory(outDir);
            File.WriteAllBytes(Path.Combine(outDir, "Character.png"), sheet.EncodeToPNG());
            Debug.Log("[CharacterSetup] preview written");
        }

        public static void SetupAndPreview() { Setup(); Preview(); }
    }
}
