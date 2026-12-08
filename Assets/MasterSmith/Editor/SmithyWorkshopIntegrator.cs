using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace MasterSmith.Editor
{
    /// <summary>
    /// Integra uma única vez o jogador isométrico, Animator, aviso uGUI e zonas
    /// de interação na cena Workshop. A operação é idempotente.
    /// </summary>
    [InitializeOnLoad]
    internal static class SmithyWorkshopIntegrator
    {
        private const string WorkshopScenePath = "Assets/MasterSmith/Scenes/Workshop.unity";
        private const string ArtFolder = "Assets/MasterSmith/Art/Characters/Blacksmith";
        private const string LocomotionFolder = ArtFolder + "/LocomotionCorrected";
        private const string InbetweenFolder = LocomotionFolder + "/Inbetweens";
        private const string CardinalFolder = ArtFolder + "/LocomotionCardinal/Resources/BlacksmithCardinal";
        private const int WalkFrameCount = 8;
        // Mantém cada pose durante 1/8 s, sem alterar a velocidade de deslocação.
        // Os oito desenhos completam uma caminhada em um segundo.
        private const float WalkFrameRate = 8f;
        private const string AnimationFolder = "Assets/MasterSmith/Animations/Blacksmith";
        private const string ControllerPath = AnimationFolder + "/Blacksmith.controller";
        private const string IntegrationRootName = "SmithyGameplay";
        private const string PublicProductName = "Ironheart Forge";
        private const string PlayModeKey = "MasterSmith.SmithyWorkshopIntegrator.PlayMode";

        private static bool attemptedThisDomain;
        private static bool CanEditScenes => !SessionState.GetBool(PlayModeKey, false)
            && !EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode
            && !Application.isPlaying;

        static SmithyWorkshopIntegrator()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            ScheduleIntegration();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            // A saída de Play também é uma transição. O bloqueio sobrevive à recarga de scripts.
            bool editing = state == PlayModeStateChange.EnteredEditMode;
            SessionState.SetBool(PlayModeKey, !editing);
            EditorApplication.delayCall -= IntegrateWhenReady;
            if (editing) ScheduleIntegration();
        }

        private static void ScheduleIntegration()
        {
            EditorApplication.delayCall -= IntegrateWhenReady;
            if (!attemptedThisDomain && CanEditScenes)
                EditorApplication.delayCall += IntegrateWhenReady;
        }

        private static void IntegrateWhenReady()
        {
            if (attemptedThisDomain || !CanEditScenes)
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                ScheduleIntegration();
                return;
            }
 
            attemptedThisDomain = true;

            try
            {
                // Atualiza apenas o nome público do jogo. Namespaces, caminhos e GUIDs
                // continuam inalterados para preservar cenas, assets e ficheiros guardados.
                PlayerSettings.productName = PublicProductName;

                if (!File.Exists(WorkshopScenePath))
                {
                    Debug.LogError("[Ironheart Forge] Cena Workshop não encontrada: " + WorkshopScenePath);
                    return;
                }

                EnsureFolder(AnimationFolder);

                Sprite[] northWestFrames = LoadWalkFrames("NW");
                Sprite[] northEastFrames = LoadWalkFrames("NE");
                Sprite[] southWestFrames = LoadWalkFrames("SW");
                Sprite[] southEastFrames = LoadWalkFrames("SE");
                Sprite[] idleSprites = {
                    LoadIdleSprite("NW"), LoadIdleSprite("NE"),
                    LoadIdleSprite("SW"), LoadIdleSprite("SE")
                };

                if (!HasWalkCycle(northWestFrames) || !HasWalkCycle(northEastFrames) ||
                    !HasWalkCycle(southWestFrames) || !HasWalkCycle(southEastFrames) ||
                    idleSprites.Any(sprite => sprite == null))
                {
                    Debug.LogError("[Ironheart Forge] A folha precisa de um sprite de repouso e oito frames para cada direção.");
                    return;
                }

                RuntimeAnimatorController animatorController = BuildAnimator(
                    northWestFrames, northEastFrames, southWestFrames, southEastFrames, idleSprites);
                // A reimportação dos sprites pode ter processado um pedido de Play.
                if (!CanEditScenes)
                {
                    attemptedThisDomain = false;
                    return;
                }
                IntegrateScene(
                    animatorController,
                    idleSprites[0],
                    idleSprites[1],
                    idleSprites[2],
                    idleSprites[3]);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Ironheart Forge] Integração isométrica da oficina concluída.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static Sprite ConfigureAndLoadSprite(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return null;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 512f;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();

            SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null)
            {
                throw new InvalidOperationException("O importador não fornece ISpriteEditorDataProvider: " + assetPath);
            }

            provider.InitSpriteEditorDataProvider();
            ISpriteFrameEditCapability editCapability = provider.GetDataProvider<ISpriteFrameEditCapability>();
            if (editCapability == null)
            {
                throw new InvalidOperationException("O importador não fornece capacidade de edição: " + assetPath);
            }

            var capabilities = editCapability.GetEditCapability();
            if (!capabilities.HasCapability(EEditCapability.EditPivot))
            {
                throw new InvalidOperationException("O importador não permite editar o pivot: " + assetPath);
            }

            SpriteRect[] rects = provider.GetSpriteRects();
            if (rects.Length != 1)
            {
                throw new InvalidOperationException("Era esperado exatamente um sprite em " + assetPath);
            }

            rects[0].alignment = SpriteAlignment.Custom;
            rects[0].pivot = new Vector2(0.5f, 0.08f);
            provider.SetSpriteRects(rects);
            provider.Apply();
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite[] LoadWalkFrames(string direction)
        {
            string prefix = "Walk_" + direction + "_";
            Sprite[] keyframes = LoadDirectionalSprites(direction)
                .Where(sprite => sprite.name.StartsWith(prefix, StringComparison.Ordinal))
                .OrderBy(sprite => sprite.name, StringComparer.Ordinal)
                .ToArray();
            Sprite[] intermediateFrames = AssetDatabase.LoadAllAssetsAtPath(
                    InbetweenFolder + "/Blacksmith_" + direction + "_Inbetweens.png")
                .OfType<Sprite>()
                .Where(sprite => sprite.name.StartsWith(prefix + "Mid_", StringComparison.Ordinal))
                .OrderBy(sprite => sprite.name, StringComparer.Ordinal)
                .ToArray();

            if (keyframes.Length != 4 || intermediateFrames.Length != 4)
            {
                return Array.Empty<Sprite>();
            }

            // K0, M0, K1, M1, K2, M2, K3, M3: inclui a transição que fecha o ciclo.
            Sprite[] cycle = new Sprite[WalkFrameCount];
            for (int i = 0; i < keyframes.Length; i++)
            {
                cycle[i * 2] = keyframes[i];
                cycle[i * 2 + 1] = intermediateFrames[i];
            }
            return cycle;
        }

        private static bool HasWalkCycle(Sprite[] frames)
        {
            return frames != null && frames.Length == WalkFrameCount &&
                   frames.All(frame => frame != null) && frames.Distinct().Count() == WalkFrameCount;
        }

        private static Sprite LoadIdleSprite(string direction)
        {
            return LoadDirectionalSprites(direction)
                .FirstOrDefault(sprite => sprite.name == "Idle_" + direction);
        }

        private static System.Collections.Generic.IEnumerable<Sprite> LoadDirectionalSprites(string direction)
        {
            // Cada vista usa apenas os desenhos selecionados: repouso, dois passos
            // de Base e os dois passos com apoio oposto de Opposite.
            string prefix = LocomotionFolder + "/Blacksmith_" + direction;
            return AssetDatabase.LoadAllAssetsAtPath(prefix + "_Base.png")
                .Concat(AssetDatabase.LoadAllAssetsAtPath(prefix + "_Opposite.png"))
                .OfType<Sprite>();
        }

        private static RuntimeAnimatorController BuildAnimator(
            Sprite[] northWest,
            Sprite[] northEast,
            Sprite[] southWest,
            Sprite[] southEast,
            Sprite[] idleSprites)
        {
            AnimationClip idleNorthWest = BuildDirectionalClip("Idle_NW", new[] { idleSprites[0] }, false);
            AnimationClip idleNorthEast = BuildDirectionalClip("Idle_NE", new[] { idleSprites[1] }, false);
            AnimationClip idleSouthWest = BuildDirectionalClip("Idle_SW", new[] { idleSprites[2] }, false);
            AnimationClip idleSouthEast = BuildDirectionalClip("Idle_SE", new[] { idleSprites[3] }, false);
            AnimationClip walkNorthWest = BuildDirectionalClip("Walk_NW", northWest, true);
            AnimationClip walkNorthEast = BuildDirectionalClip("Walk_NE", northEast, true);
            AnimationClip walkSouthWest = BuildDirectionalClip("Walk_SW", southWest, true);
            AnimationClip walkSouthEast = BuildDirectionalClip("Walk_SE", southEast, true);
            AnimationClip heat = BuildInteractionClip("Heat", idleSprites[3], InteractionMotion.Pulse);
            AnimationClip hammer = BuildInteractionClip("Hammer", idleSprites[3], InteractionMotion.Hammer);
            AnimationClip quench = BuildInteractionClip("Quench", idleSprites[3], InteractionMotion.Dip);
            AnimationClip chest = BuildInteractionClip("OpenChest", idleSprites[3], InteractionMotion.Reach);

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            EnsureParameter(controller, "IsMoving", AnimatorControllerParameterType.Bool);
            EnsureParameter(controller, "DirectionX", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "DirectionY", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "Heat", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "Hammer", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "Quench", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "OpenChest", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState idleNWState = EnsureState(stateMachine, "Idle_NW", idleNorthWest);
            AnimatorState idleNEState = EnsureState(stateMachine, "Idle_NE", idleNorthEast);
            AnimatorState idleSWState = EnsureState(stateMachine, "Idle_SW", idleSouthWest);
            AnimatorState idleSEState = EnsureState(stateMachine, "Idle_SE", idleSouthEast);
            EnsureState(stateMachine, "Walk_NW", walkNorthWest);
            EnsureState(stateMachine, "Walk_NE", walkNorthEast);
            EnsureState(stateMachine, "Walk_SW", walkSouthWest);
            EnsureState(stateMachine, "Walk_SE", walkSouthEast);
            EnsureCardinalStates(stateMachine);
            AnimatorState heatState = EnsureState(stateMachine, "Heat", heat);
            AnimatorState hammerState = EnsureState(stateMachine, "Hammer", hammer);
            AnimatorState quenchState = EnsureState(stateMachine, "Quench", quench);
            AnimatorState chestState = EnsureState(stateMachine, "OpenChest", chest);
            stateMachine.defaultState = idleSEState;

            EnsureInteractionTransitions(stateMachine, heatState, idleSEState, "Heat");
            EnsureInteractionTransitions(stateMachine, hammerState, idleSEState, "Hammer");
            EnsureInteractionTransitions(stateMachine, quenchState, idleSEState, "Quench");
            EnsureInteractionTransitions(stateMachine, chestState, idleSEState, "OpenChest");

            // Mantém referências explícitas para evitar que o otimizador descarte estados recém-criados.
            _ = idleNWState;
            _ = idleNEState;
            _ = idleSWState;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Sprite[] LoadCardinalSprites(string direction)
        {
            return AssetDatabase.LoadAllAssetsAtPath(CardinalFolder + "/Blacksmith_" + direction + ".png")
                .OfType<Sprite>().ToArray();
        }

        private static void EnsureCardinalStates(AnimatorStateMachine stateMachine)
        {
            foreach (string direction in new[] { "N", "E", "S", "W" })
            {
                Sprite[] sprites = LoadCardinalSprites(direction);
                Sprite idle = sprites.FirstOrDefault(sprite => sprite.name == "Idle_" + direction);
                Sprite[] walk = sprites.Where(sprite => sprite.name.StartsWith("Walk_" + direction + "_", StringComparison.Ordinal))
                    .OrderBy(sprite => sprite.name, StringComparer.Ordinal).ToArray();
                if (idle == null || !HasWalkCycle(walk)) continue;

                EnsureState(stateMachine, "Idle_" + direction,
                    BuildDirectionalClip("Idle_" + direction, new[] { idle }, false));
                EnsureState(stateMachine, "Walk_" + direction,
                    BuildDirectionalClip("Walk_" + direction, walk, true));
            }
        }

        private enum InteractionMotion
        {
            Pulse,
            Hammer,
            Dip,
            Reach
        }

        private static AnimationClip BuildDirectionalClip(string name, Sprite[] sprites, bool walking)
        {
            string path = AnimationFolder + "/" + name + ".anim";
            AnimationClip clip = LoadOrCreateClip(path);
            // Cada desenho tem o mesmo tempo de exposição, com uma cadência mais calma.
            clip.frameRate = walking ? WalkFrameRate : 12f;
            SetSpriteCurve(clip, sprites);

            // Remove a oscilação artificial usada quando havia apenas uma imagem.
            // Cada passo agora é representado por um frame de sprite verdadeiro.
            AnimationUtility.SetEditorCurve(
                clip,
                EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalPosition.y"),
                null);

            SetLoopTime(clip, walking);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimationClip BuildInteractionClip(string name, Sprite sprite, InteractionMotion motion)
        {
            string path = AnimationFolder + "/" + name + ".anim";
            AnimationClip clip = LoadOrCreateClip(path);
            clip.frameRate = 12f;
            SetSpriteCurve(clip, new[] { sprite });

            string property;
            AnimationCurve curve;
            switch (motion)
            {
                case InteractionMotion.Hammer:
                    property = "m_LocalPosition.y";
                    curve = new AnimationCurve(
                        new Keyframe(0f, 0f),
                        new Keyframe(0.28f, 0.18f),
                        new Keyframe(0.48f, -0.07f),
                        new Keyframe(0.8f, 0f));
                    break;
                case InteractionMotion.Dip:
                    property = "m_LocalPosition.y";
                    curve = new AnimationCurve(
                        new Keyframe(0f, 0f),
                        new Keyframe(0.4f, -0.18f),
                        new Keyframe(0.8f, 0f));
                    break;
                case InteractionMotion.Reach:
                    property = "m_LocalPosition.x";
                    curve = new AnimationCurve(
                        new Keyframe(0f, 0f),
                        new Keyframe(0.4f, 0.12f),
                        new Keyframe(0.8f, 0f));
                    break;
                default:
                    property = "m_LocalScale.y";
                    curve = new AnimationCurve(
                        new Keyframe(0f, 1f),
                        new Keyframe(0.4f, 1.06f),
                        new Keyframe(0.8f, 1f));
                    break;
            }

            AnimationUtility.SetEditorCurve(
                clip,
                EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), property),
                curve);
            SetLoopTime(clip, false);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimationClip LoadOrCreateClip(string path)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip != null)
            {
                return clip;
            }

            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static void SetSpriteCurve(AnimationClip clip, Sprite[] sprites)
        {
            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(
                string.Empty,
                typeof(SpriteRenderer),
                "m_Sprite");

            // A Unity inclui automaticamente o tempo de exposição do último frame.
            // Loop Time fecha o ciclo; duplicar o primeiro desenho criava uma pausa extra.
            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / clip.frameRate,
                    value = sprites[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(
                clip,
                binding,
                keyframes);
        }

        private static void SetLoopTime(AnimationClip clip, bool loop)
        {
            SerializedObject serializedClip = new SerializedObject(clip);
            SerializedProperty loopProperty = serializedClip.FindProperty("m_AnimationClipSettings.m_LoopTime");
            if (loopProperty != null)
            {
                loopProperty.boolValue = loop;
                serializedClip.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void EnsureParameter(
            AnimatorController controller,
            string name,
            AnimatorControllerParameterType type)
        {
            foreach (AnimatorControllerParameter parameter in controller.parameters)
            {
                if (parameter.name == name)
                {
                    return;
                }
            }

            controller.AddParameter(name, type);
        }

        private static AnimatorState EnsureState(
            AnimatorStateMachine stateMachine,
            string name,
            Motion motion)
        {
            foreach (ChildAnimatorState child in stateMachine.states)
            {
                if (child.state.name == name)
                {
                    child.state.motion = motion;
                    return child.state;
                }
            }

            AnimatorState state = stateMachine.AddState(name);
            state.motion = motion;
            return state;
        }

        private static void EnsureInteractionTransitions(
            AnimatorStateMachine stateMachine,
            AnimatorState interactionState,
            AnimatorState idleState,
            string trigger)
        {
            bool hasEntry = false;
            foreach (AnimatorStateTransition transition in stateMachine.anyStateTransitions)
            {
                if (transition.destinationState == interactionState)
                {
                    hasEntry = true;
                    break;
                }
            }

            if (!hasEntry)
            {
                AnimatorStateTransition entry = stateMachine.AddAnyStateTransition(interactionState);
                entry.hasExitTime = false;
                entry.duration = 0.05f;
                entry.canTransitionToSelf = false;
                entry.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            }

            foreach (AnimatorStateTransition transition in interactionState.transitions)
            {
                if (transition.destinationState == idleState)
                {
                    return;
                }
            }

            AnimatorStateTransition exit = interactionState.AddTransition(idleState);
            exit.hasExitTime = true;
            exit.exitTime = 1f;
            exit.duration = 0.05f;
        }

        private static void IntegrateScene(
            RuntimeAnimatorController animatorController,
            Sprite northWest,
            Sprite northEast,
            Sprite southWest,
            Sprite southEast)
        {
            Scene workshopScene = SceneManager.GetSceneByPath(WorkshopScenePath);
            bool openedAdditively = !workshopScene.IsValid() || !workshopScene.isLoaded;
            if (openedAdditively)
            {
                workshopScene = EditorSceneManager.OpenScene(WorkshopScenePath, OpenSceneMode.Additive);
            }

            try
            {
                GameObject integrationRoot = FindRoot(workshopScene, IntegrationRootName);
                if (integrationRoot == null)
                {
                    integrationRoot = new GameObject(IntegrationRootName);
                    SceneManager.MoveGameObjectToScene(integrationRoot, workshopScene);
                }

                WorkshopSceneController workshopController = FindComponentInScene<WorkshopSceneController>(workshopScene);
                if (workshopController == null)
                {
                    GameObject controllerObject = new GameObject("WorkshopSceneController");
                    SceneManager.MoveGameObjectToScene(controllerObject, workshopScene);
                    workshopController = controllerObject.AddComponent<WorkshopSceneController>();
                }

                Transform furnace = EnsureTrigger(integrationRoot.transform, "FurnaceTrigger", new Vector2(-3.15f, 2.0f), new Vector2(1.15f, 0.9f));
                Transform anvil = EnsureTrigger(integrationRoot.transform, "AnvilTrigger", new Vector2(1.75f, -0.45f), new Vector2(1.05f, 0.8f));
                EnsureTrigger(integrationRoot.transform, "QuenchTubTrigger", new Vector2(3.1f, 1.15f), new Vector2(1.05f, 0.9f));
                Transform chest = EnsureTrigger(integrationRoot.transform, "ChestTrigger", new Vector2(3.55f, -3.0f), new Vector2(1.2f, 0.9f));
                Transform workbench = EnsureChild(integrationRoot.transform, "WorkbenchDepthAnchor");
                workbench.position = new Vector3(4.15f, 0.15f, 0f);

                GameObject player = EnsurePlayer(integrationRoot.transform, animatorController, southEast);
                IsometricPlayerController movement = player.GetComponent<IsometricPlayerController>();
                Animator animator = player.GetComponentInChildren<Animator>();
                SmithyInteractionSystem interactions = player.GetComponent<SmithyInteractionSystem>();

                Canvas promptCanvas;
                RectTransform promptRoot;
                TMP_Text promptLabel;
                EnsurePrompt(integrationRoot.transform, out promptCanvas, out promptRoot, out promptLabel);

                SerializedObject movementSettings = new SerializedObject(movement);
                movementSettings.FindProperty("animator").objectReferenceValue = animator;
                movementSettings.FindProperty("playerSpriteRenderer").objectReferenceValue = animator.GetComponent<SpriteRenderer>();
                movementSettings.FindProperty("northWestSprite").objectReferenceValue = northWest;
                movementSettings.FindProperty("northEastSprite").objectReferenceValue = northEast;
                movementSettings.FindProperty("southWestSprite").objectReferenceValue = southWest;
                movementSettings.FindProperty("southEastSprite").objectReferenceValue = southEast;
                foreach (var cardinal in new[] { new[] { "N", "northSprite" }, new[] { "E", "eastSprite" },
                    new[] { "S", "southSprite" }, new[] { "W", "westSprite" } })
                {
                    Sprite idle = LoadCardinalSprites(cardinal[0]).FirstOrDefault(sprite => sprite.name == "Idle_" + cardinal[0]);
                    if (idle != null) movementSettings.FindProperty(cardinal[1]).objectReferenceValue = idle;
                }
                // Sprites discretos não se misturam: a orientação muda no mesmo frame.
                movementSettings.FindProperty("animationTransitionDuration").floatValue = 0f;
                SerializedProperty depthReferences = movementSettings.FindProperty("depthReferences");
                depthReferences.arraySize = 4;
                SetDepthReference(depthReferences.GetArrayElementAtIndex(0), furnace);
                SetDepthReference(depthReferences.GetArrayElementAtIndex(1), anvil);
                SetDepthReference(depthReferences.GetArrayElementAtIndex(2), workbench);
                SetDepthReference(depthReferences.GetArrayElementAtIndex(3), chest);
                movementSettings.ApplyModifiedPropertiesWithoutUndo();

                SerializedObject interactionSettings = new SerializedObject(interactions);
                interactionSettings.FindProperty("playerController").objectReferenceValue = movement;
                interactionSettings.FindProperty("playerAnimator").objectReferenceValue = animator;
                interactionSettings.FindProperty("promptCanvas").objectReferenceValue = promptCanvas;
                interactionSettings.FindProperty("promptRoot").objectReferenceValue = promptRoot;
                interactionSettings.FindProperty("promptLabel").objectReferenceValue = promptLabel;
                interactionSettings.FindProperty("promptWorldOffset").vector3Value = new Vector3(0f, 0.9f, 0f);
                interactionSettings.FindProperty("defaultMovementLockDuration").floatValue = 1f;
                interactionSettings.ApplyModifiedPropertiesWithoutUndo();

                WireGameplayEvents(interactions, workshopController);
                EditorSceneManager.MarkSceneDirty(workshopScene);
                EditorSceneManager.SaveScene(workshopScene);
            }
            finally
            {
                if (openedAdditively && workshopScene.IsValid() && workshopScene.isLoaded)
                {
                    EditorSceneManager.CloseScene(workshopScene, true);
                }
            }
        }

        private static GameObject EnsurePlayer(
            Transform parent,
            RuntimeAnimatorController animatorController,
            Sprite initialSprite)
        {
            Transform existing = parent.Find("Player");
            GameObject player = existing != null ? existing.gameObject : new GameObject("Player");
            player.transform.SetParent(parent, false);
            player.transform.position = new Vector3(-0.75f, -2.35f, 0f);
            player.tag = "Player";

            Rigidbody2D body = GetOrAdd<Rigidbody2D>(player);
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CapsuleCollider2D collider = GetOrAdd<CapsuleCollider2D>(player);
            collider.isTrigger = false;
            collider.direction = CapsuleDirection2D.Horizontal;
            collider.size = new Vector2(0.46f, 0.26f);
            collider.offset = new Vector2(0f, 0.12f);

            GetOrAdd<IsometricPlayerController>(player);
            GetOrAdd<SmithyInteractionSystem>(player);

            Transform visualTransform = EnsureChild(player.transform, "Visual");
            visualTransform.localPosition = Vector3.zero;
            visualTransform.localScale = Vector3.one;
            SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(visualTransform.gameObject);
            renderer.sprite = initialSprite;
            renderer.flipX = false;
            renderer.flipY = false;
            Animator animator = GetOrAdd<Animator>(visualTransform.gameObject);
            animator.runtimeAnimatorController = animatorController;
            return player;
        }

        private static Transform EnsureTrigger(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size)
        {
            Transform triggerTransform = EnsureChild(parent, name);
            triggerTransform.position = new Vector3(position.x, position.y, 0f);
            BoxCollider2D collider = GetOrAdd<BoxCollider2D>(triggerTransform.gameObject);
            collider.isTrigger = true;
            collider.size = size;
            return triggerTransform;
        }

        private static void EnsurePrompt(
            Transform parent,
            out Canvas canvas,
            out RectTransform promptRoot,
            out TMP_Text promptLabel)
        {
            Transform canvasTransform = parent.Find("InteractionPromptCanvas");
            GameObject canvasObject;
            if (canvasTransform == null)
            {
                canvasObject = new GameObject("InteractionPromptCanvas", typeof(RectTransform));
                canvasObject.transform.SetParent(parent, false);
            }
            else
            {
                canvasObject = canvasTransform.gameObject;
            }

            canvas = GetOrAdd<Canvas>(canvasObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            UnityEngine.UI.CanvasScaler scaler = GetOrAdd<UnityEngine.UI.CanvasScaler>(canvasObject);
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            GetOrAdd<UnityEngine.UI.GraphicRaycaster>(canvasObject);

            Transform promptTransform = canvasObject.transform.Find("InteractionPrompt");
            GameObject promptObject;
            if (promptTransform == null)
            {
                promptObject = new GameObject("InteractionPrompt", typeof(RectTransform));
                promptObject.transform.SetParent(canvasObject.transform, false);
            }
            else
            {
                promptObject = promptTransform.gameObject;
            }

            promptRoot = (RectTransform)promptObject.transform;
            promptRoot.anchorMin = new Vector2(0.5f, 0.5f);
            promptRoot.anchorMax = new Vector2(0.5f, 0.5f);
            promptRoot.pivot = new Vector2(0.5f, 0.5f);
            promptRoot.sizeDelta = new Vector2(430f, 72f);
            UnityEngine.UI.Image panel = GetOrAdd<UnityEngine.UI.Image>(promptObject);
            panel.color = new Color32(35, 23, 21, 235);
            panel.raycastTarget = false;

            Transform labelTransform = promptObject.transform.Find("Label");
            GameObject labelObject;
            if (labelTransform == null)
            {
                labelObject = new GameObject("Label", typeof(RectTransform));
                labelObject.transform.SetParent(promptObject.transform, false);
            }
            else
            {
                labelObject = labelTransform.gameObject;
            }

            RectTransform labelRect = (RectTransform)labelObject.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(14f, 8f);
            labelRect.offsetMax = new Vector2(-14f, -8f);
            TextMeshProUGUI label = GetOrAdd<TextMeshProUGUI>(labelObject);
            label.text = "Pressione [E] para Interagir";
            label.fontSize = 26f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(244, 226, 188, 255);
            label.raycastTarget = false;
            promptLabel = label;
            promptObject.SetActive(false);
        }

        private static void SetDepthReference(SerializedProperty property, Transform anchor)
        {
            property.FindPropertyRelative("anchor").objectReferenceValue = anchor;
            property.FindPropertyRelative("spriteRenderer").objectReferenceValue = anchor.GetComponent<SpriteRenderer>();
            property.FindPropertyRelative("sortingGroup").objectReferenceValue = null;
            property.FindPropertyRelative("orderOffset").intValue = 0;
        }

        private static void WireGameplayEvents(
            SmithyInteractionSystem interactions,
            WorkshopSceneController controller)
        {
            WireEvent(interactions, "onHeatRequested", controller.HeatAtFurnace);
            WireEvent(interactions, "onHammeringMinigameRequested", controller.OpenHammeringMinigame);
            WireEvent(interactions, "onQuenchRequested", controller.QuenchMetal);
            WireEvent(interactions, "onChestInventoryRequested", controller.OpenChestInventory);
            EditorUtility.SetDirty(interactions);
        }

        private static void WireEvent(object source, string fieldName, UnityAction listener)
        {
            FieldInfo field = source.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            UnityEvent unityEvent = field != null ? field.GetValue(source) as UnityEvent : null;
            if (unityEvent == null || unityEvent.GetPersistentEventCount() > 0)
            {
                return;
            }

            UnityEventTools.AddPersistentListener(unityEvent, listener);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
        }

        private static T FindComponentInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T component = root.GetComponentInChildren<T>(true);
                if (component != null)
                {
                    return component;
                }
            }

            return null;
        }

        private static Transform EnsureChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                return child;
            }

            GameObject childObject = new GameObject(name);
            childObject.transform.SetParent(parent, false);
            return childObject.transform;
        }

        private static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
