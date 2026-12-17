using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Builds the whole FPS scene from the course (Ep 1-11) plus the four pattern stages, and wires every
// Inspector field. Menu: Tools > Build FPS Game. Safe to run again: it rebuilds what it made.
// The first run saves a copy of the old scene as Assets/Scenes/GameScene_Backup.unity.
public static class FPSGameBuilder
{
    const string ScenePath = "Assets/Scenes/GameScene.unity";
    const string BackupPath = "Assets/Scenes/GameScene_Backup.unity";
    const string InputPath = "Assets/Input/PlayerInput.inputactions";
    const string PrefabDir = "Assets/Prefabs";
    const string MatDir = "Assets/Materials";
    const string LevelMatDir = "Assets/Materials/Level";
    const string TextureDir = "Assets/Textures";
    const string SpriteDir = "Assets/Sprites";
    const string ModelDir = "Assets/LowPolyWeapons_LITE/Prefabs";
    const int GroundLayer = 3;
    const int IgnoreRaycastLayer = 2;
    const int UILayer = 5;

    // Where the GunHolder sits (camera space) when not aiming
    static readonly Vector3 HipPosition = new Vector3(0.3f, -0.26f, 0.32f);

    // HUD palette
    static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.08f, 0.72f);
    static readonly Color AccentColor = new Color(1f, 0.72f, 0.25f);
    static readonly Color DangerColor = new Color(1f, 0.32f, 0.3f);
    static readonly Color DimTextColor = new Color(1f, 1f, 1f, 0.55f);

    static readonly string[] GeneratedRoots =
    {
        "Ground", "Level", "Lights", "NavMesh Surface", "PatrolPoints", "Enemies", "Weapons",
        "AttachmentPickups", "Canvas", "EventSystem", "AudioManager", "GameStateManager"
    };

    struct UISprites
    {
        public Sprite pixel;
        public Sprite rounded;
        public Sprite vignette;
    }

    [MenuItem("Tools/Build FPS Game")]
    public static void Build()
    {
        if (!File.Exists(BackupPath))
        {
            AssetDatabase.CopyAsset(ScenePath, BackupPath);
        }

        EnsureFolder(PrefabDir);
        EnsureFolder(MatDir);
        EnsureFolder(LevelMatDir);
        EnsureFolder(TextureDir);

        // Ep 3, 5, 6: tags used by the scripts
        EnsureTag("Damage");
        EnsureTag("PatrolPoint");

        // Ep 2-4 and Stage 2: every input action InputHandler / PlayerLook listen for
        SetupInputActions();

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (System.Array.IndexOf(GeneratedRoots, root.name) >= 0)
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---------- Generated textures ----------
        UISprites sprites = BuildSprites();
        Texture2D softCircle = SaveTexture(TextureDir + "/SoftCircle.png", 64, SoftCirclePixel);
        Texture2D floorTexture = SaveTexture(TextureDir + "/FloorTile.png", 256, FloorPixel, true);
        Texture2D wallTexture = SaveTexture(TextureDir + "/WallPanel.png", 256, WallPixel, true);

        // ---------- Materials ----------
        Material highlightMat = LitMat("HighlightMat", new Color(0.55f, 0.75f, 1f), new Color(0.2f, 0.45f, 1f) * 1.5f);
        Material enemyMat = LitMat("EnemyMat", new Color(0.24f, 0.25f, 0.28f), null, 0.6f, 0.3f);
        Material enemyHitMat = LitMat("EnemyHitMat", Color.white, Color.white * 1.5f);
        Material enemyEyeMat = LitMat("EnemyEyeMat", new Color(1f, 0.1f, 0.05f), new Color(1f, 0.1f, 0.05f) * 6f);
        Material groundMat = LitMat("GroundMat", Color.white, null, 0.35f);
        groundMat.SetTexture("_BaseMap", floorTexture);
        groundMat.SetTextureScale("_BaseMap", new Vector2(25f, 15f));   // 2 m floor tiles
        Material ceilingMat = LitMat("CeilingMat", new Color(0.1f, 0.11f, 0.13f));
        Material coverMat = LitMat("CoverMat", new Color(0.26f, 0.3f, 0.36f), null, 0.3f);
        Material crateMat = LitMat("CrateMat", new Color(0.85f, 0.42f, 0.1f), null, 0.25f);
        Material tableMat = LitMat("TableMat", new Color(0.12f, 0.13f, 0.15f), null, 0.5f, 0.4f);
        Material trimMat = LitMat("TrimMat", new Color(0.2f, 0.8f, 1f), new Color(0.2f, 0.8f, 1f) * 3f);
        Material accentMat = LitMat("AccentMat", AccentColor, AccentColor * 1.5f);
        Material ledMat = LitMat("LEDMat", new Color(1f, 0.95f, 0.85f), new Color(1f, 0.93f, 0.8f) * 5f);
        Material barBackMat = UnlitMat("EnemyBarBackMat", new Color(0.04f, 0.04f, 0.05f));
        Material barFillMat = UnlitMat("EnemyBarFillMat", new Color(1f, 0.25f, 0.2f));
        Material trailMat = TrailMat();
        Material particleMat = ParticleMat("ParticleGlowMat", softCircle);

        // ---------- Audio ----------
        AudioClip akShot = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/AK_Shot.wav");
        AudioClip glockShot = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Glock_Shot.wav");
        AudioClip footstep = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Player_Footstep.wav");
        AudioClip playerHit = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Player_Hit.wav");

        // ---------- Prefabs ----------
        GameObject arModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Weapon_02.prefab");
        GameObject glockModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Weapon_01.prefab");
        GameObject bulletModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/BulletLite_01.prefab");

        GameObject impactPrefab = BuildImpactEffect(particleMat);
        GameObject deathEffectPrefab = BuildDeathEffect(particleMat);
        GameObject bulletPrefab = BuildBullet(bulletModel, trailMat, impactPrefab);
        GameObject flashPrefab = BuildWeaponFlash(particleMat);
        // AR: full auto, small kick per shot. Glock: semi auto, bigger snappy kick.
        // The rifle's stock sits close to the eye, the pistol is held out at arm's length.
        GameObject arPrefab = BuildGun("AR", arModel, bulletPrefab, flashPrefab, akShot, 0.15f, 20, 0.3f,
            0.045f, 3f, 0.7f, true, 0.05f, 0.05f);
        GameObject glockPrefab = BuildGun("Glock", glockModel, bulletPrefab, flashPrefab, glockShot, 0.3f, 10, 0.2f,
            0.06f, 9f, 1.6f, false, 0.15f, 0.42f);
        GameObject arDropped = BuildDropped("AR_Dropped", arModel, arPrefab, highlightMat);
        GameObject glockDropped = BuildDropped("Glock_Dropped", glockModel, glockPrefab, highlightMat);
        SetDroppedWeapon(arPrefab, arDropped);
        SetDroppedWeapon(glockPrefab, glockDropped);
        GameObject hitUIPrefab = BuildHitUI(sprites.vignette);
        GameObject enemyPrefab = BuildEnemy(arModel, enemyMat, enemyHitMat, enemyEyeMat, barBackMat, barFillMat,
            bulletPrefab, flashPrefab, deathEffectPrefab, akShot);

        GameObject[] attachmentPrefabs =
        {
            BuildAttachmentPickup(AttachmentType.Scope, "SCOPE", new Color(0f, 0.9f, 1f)),
            BuildAttachmentPickup(AttachmentType.Silencer, "SILENCER", new Color(0.75f, 0.75f, 0.8f)),
            BuildAttachmentPickup(AttachmentType.ExtendedMag, "EXT MAG", new Color(1f, 0.85f, 0f)),
            BuildAttachmentPickup(AttachmentType.RapidFire, "RAPID FIRE", new Color(1f, 0.3f, 0.9f)),
            BuildAttachmentPickup(AttachmentType.DamageBoost, "DMG BOOST", new Color(1f, 0.15f, 0.1f)),
        };

        // ---------- Level (Ep 9) ----------
        BuildLevel(groundMat, ceilingMat, wallTexture, coverMat, crateMat, tableMat, trimMat, accentMat, ledMat);
        BuildPatrolPoints();

        // ---------- Player (Ep 1-4, 8, 10 and Stage 2) ----------
        GameObject player = GameObject.Find("Player");
        Transform cam = player.transform.Find("Main Camera");
        SetupPlayer(player, cam, footstep);

        // ---------- Managers (Ep 10, Stage 2C/2D) ----------
        var audioManager = new GameObject("AudioManager").AddComponent<AudioManager>();
        audioManager.playerHealth = player.GetComponent<PlayerHealth>();
        audioManager.playerHitSFX = playerHit;

        var gameStateManager = new GameObject("GameStateManager").AddComponent<GameStateManager>();
        gameStateManager.playerHealth = player.GetComponent<PlayerHealth>();

        // ---------- UI (Ep 8, 11 and Stage 2) ----------
        TextMeshProUGUI historyText = BuildUI(player, gameStateManager, hitUIPrefab, sprites);
        var inputHandler = player.GetComponent<InputHandler>();
        inputHandler.historyText = historyText;
        inputHandler.maxHistoryLines = 9;

        // ---------- Place weapons, enemies and attachments ----------
        // The weapons drop onto the armory table in front of the player
        var weapons = new GameObject("Weapons").transform;
        PlacePrefab(arDropped, weapons, new Vector3(-16f, 1.9f, -1.2f), 80f);
        PlacePrefab(glockDropped, weapons, new Vector3(-16f, 1.9f, 1.2f), 100f);

        var enemies = new GameObject("Enemies").transform;
        PlacePrefab(enemyPrefab, enemies, new Vector3(10f, 1.5f, -10f), 0f);
        PlacePrefab(enemyPrefab, enemies, new Vector3(18f, 1.5f, 4f), 180f);
        PlacePrefab(enemyPrefab, enemies, new Vector3(-2f, 1.5f, 10f), 90f);
        PlacePrefab(enemyPrefab, enemies, new Vector3(21f, 4f, 11f), 270f);

        var attachmentParent = new GameObject("AttachmentPickups").transform;
        for (int i = 0; i < attachmentPrefabs.Length; i++)
        {
            PlacePrefab(attachmentPrefabs[i], attachmentParent, new Vector3(-19f + i * 2f, 1.2f, -6f), 0f);
        }

        // ---------- NavMesh (Ep 6, 9), lighting settings (Ep 9) and the look of the room ----------
        BakeNavMesh(scene.path);
        SetupLightingSettings();
        SetupEnvironment();
        SetupPostProcessing(cam);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[FPSGameBuilder] Done. GameScene is built and saved.");
    }

    // =====================================================================
    // Project settings
    // =====================================================================

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }

    static void EnsureTag(string tag)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");

        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        }

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetupInputActions()
    {
        InputActionAsset asset = InputActionAsset.FromJson(File.ReadAllText(InputPath));
        InputActionMap map = asset.FindActionMap("OnFoot", true);
        bool changed = false;

        void AddButton(string name, string binding, string interactions = null)
        {
            if (map.FindAction(name) != null) return;
            map.AddAction(name, InputActionType.Button, binding, interactions);
            changed = true;
        }

        void AddExtraBinding(string actionName, string binding)
        {
            InputAction action = map.FindAction(actionName, true);
            foreach (InputBinding existing in action.bindings)
            {
                if (existing.path == binding) return;
            }
            action.AddBinding(binding);
            changed = true;
        }

        AddButton("Shoot", "<Mouse>/leftButton");
        AddButton("ShootRelease", "<Mouse>/leftButton", "press(behavior=1)");   // Release Only
        AddButton("Aim", "<Mouse>/rightButton");
        AddButton("AimRelease", "<Mouse>/rightButton", "press(behavior=1)");    // Release Only
        AddButton("Reload", "<Keyboard>/r");
        AddButton("PickUp", "<Keyboard>/e");
        AddButton("Drop", "<Keyboard>/q");
        AddButton("ToggleScope", "<Keyboard>/1");
        AddButton("ToggleSilencer", "<Keyboard>/2");
        AddButton("ToggleExtendedMag", "<Keyboard>/3");
        AddButton("ToggleRapidFire", "<Keyboard>/4");
        AddButton("ToggleDamageBoost", "<Keyboard>/5");
        AddButton("Undo", "<Keyboard>/z");
        AddButton("Pause", "<Keyboard>/p");
        AddExtraBinding("Pause", "<Keyboard>/escape");

        if (changed)
        {
            File.WriteAllText(InputPath, asset.ToJson());
            AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceUpdate);
        }

        Object.DestroyImmediate(asset);
    }

    static void SetupLightingSettings()
    {
        const string path = "Assets/Scenes/GameSceneLighting.lighting";
        LightingSettings settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);

        if (settings == null)
        {
            settings = new LightingSettings { name = "GameSceneLighting" };
            AssetDatabase.CreateAsset(settings, path);
        }

        settings.bakedGI = true;
        settings.realtimeGI = false;
        settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
        settings.lightmapResolution = 5;
        Lightmapping.lightingSettings = settings;
    }

    // Soft ambient light (so corners are never pitch black before baking) and a little haze for depth
    static void SetupEnvironment()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.5f, 0.54f, 0.62f);
        RenderSettings.ambientEquatorColor = new Color(0.34f, 0.35f, 0.4f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.18f, 0.2f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.fogColor = new Color(0.08f, 0.09f, 0.11f);
    }

    // Tonemapping, bloom (makes the LEDs, trims and muzzle flashes glow), vignette and a little contrast
    static void SetupPostProcessing(Transform cam)
    {
        const string path = "Assets/Settings/FPSPostProcess.asset";
        AssetDatabase.DeleteAsset(path);

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        var tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.Override(TonemappingMode.ACES);

        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.8f);
        bloom.scatter.Override(0.65f);

        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.3f);
        vignette.smoothness.Override(0.45f);

        var colorAdjustments = profile.Add<ColorAdjustments>(true);
        colorAdjustments.postExposure.Override(0.35f);
        colorAdjustments.contrast.Override(12f);
        colorAdjustments.saturation.Override(6f);

        foreach (VolumeComponent component in profile.components)
        {
            AssetDatabase.AddObjectToAsset(component, profile);
        }
        EditorUtility.SetDirty(profile);

        GameObject volumeObject = GameObject.Find("Global Volume");
        if (volumeObject == null)
        {
            volumeObject = new GameObject("Global Volume");
        }
        var volume = GetOrAdd<Volume>(volumeObject);
        volume.isGlobal = true;
        volume.sharedProfile = profile;

        var cameraData = GetOrAdd<UniversalAdditionalCameraData>(cam.gameObject);
        cameraData.renderPostProcessing = true;
        cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    }

    // =====================================================================
    // Generated textures
    // =====================================================================

    static UISprites BuildSprites()
    {
        // 9-sliced rounded rectangle for every HUD panel and button
        string roundedPath = SpriteDir + "/RoundedRect.png";
        SaveTexture(roundedPath, 64, RoundedPixel);
        ImportAsSprite(roundedPath, new Vector4(20f, 20f, 20f, 20f));

        // Dark centre, solid edges: the damage flash and the low-health warning
        string vignettePath = SpriteDir + "/Vignette.png";
        SaveTexture(vignettePath, 256, VignettePixel);
        ImportAsSprite(vignettePath, Vector4.zero);

        return new UISprites
        {
            pixel = LoadSprite(SpriteDir + "/pixel.png"),
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>(roundedPath),
            vignette = AssetDatabase.LoadAssetAtPath<Sprite>(vignettePath),
        };
    }

    // Writes a generated texture to disk as a PNG and imports it. u and v go from 0 to 1.
    static Texture2D SaveTexture(string path, int size, System.Func<float, float, Color> pixel, bool tiling = false)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                texture.SetPixel(x, y, pixel((x + 0.5f) / size, (y + 0.5f) / size));
            }
        }

        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = tiling ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.alphaIsTransparency = !tiling;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void ImportAsSprite(string path, Vector4 border)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = border;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }

    static Color RoundedPixel(float u, float v)
    {
        // Signed distance to a rounded box (in pixels), anti-aliased over one pixel
        const float size = 64f;
        const float radius = 16f;
        Vector2 p = new Vector2(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * size;
        Vector2 q = p - Vector2.one * (size * 0.5f - radius);
        float distance = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance));
    }

    static Color VignettePixel(float u, float v)
    {
        float distance = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
        float alpha = Mathf.Pow(Mathf.Clamp01((distance - 0.55f) / 0.75f), 1.6f);
        return new Color(1f, 1f, 1f, alpha);
    }

    static Color SoftCirclePixel(float u, float v)
    {
        float distance = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
        float alpha = Mathf.Pow(1f - Mathf.Clamp01(distance), 2f);
        return new Color(1f, 1f, 1f, alpha);
    }

    // One 2 m floor tile: concrete with a little noise and dark seams around the edge
    static Color FloorPixel(float u, float v)
    {
        float noise = Mathf.PerlinNoise(u * 12f, v * 12f) * 0.05f + Mathf.PerlinNoise(u * 40f, v * 40f) * 0.03f;
        float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
        float seam = edge < 0.012f ? 0.55f : edge < 0.02f ? 0.85f : 1f;
        float value = (0.3f + noise) * seam;
        return new Color(value, value * 1.02f, value * 1.08f);
    }

    // One wall panel: light grey with seams and a darker kick plate along the bottom
    static Color WallPixel(float u, float v)
    {
        float noise = Mathf.PerlinNoise(u * 8f, v * 8f) * 0.04f;
        float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
        float seam = edge < 0.01f ? 0.6f : 1f;
        float plate = v < 0.12f ? 0.7f : 1f;
        float value = (0.52f + noise) * seam * plate;
        return new Color(value, value * 1.02f, value * 1.06f);
    }

    // =====================================================================
    // Assets
    // =====================================================================

    static Material LitMat(string name, Color color, Color? emission = null, float smoothness = 0.2f, float metallic = 0f,
        string folder = MatDir)
    {
        string path = folder + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);

        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material UnlitMat(string name, Color color)
    {
        string path = MatDir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Additive, glowing particles (sparks, muzzle flash, death embers)
    static Material ParticleMat(string name, Texture2D texture)
    {
        string path = MatDir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetTexture("_BaseMap", texture);
        mat.SetColor("_BaseColor", Color.white * 3f);   // brighter than 1 so bloom picks it up
        mat.SetFloat("_Surface", 1f);                    // transparent
        mat.SetFloat("_Blend", 2f);                      // additive
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.One);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;

        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material TrailMat()
    {
        string path = MatDir + "/BulletTrailMat.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat, path);
        }

        return mat;
    }

    static Sprite LoadSprite(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);

        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Places a copy of a pack model at the origin with no prefab link and no colliders
    static GameObject CopyModel(GameObject model)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        go.transform.localScale = Vector3.one;

        foreach (Collider c in go.GetComponentsInChildren<Collider>())
        {
            Object.DestroyImmediate(c);
        }

        return go;
    }

    // Bounds of all renderers; equals local space because the object is at the origin, unrotated, scale 1
    static Bounds ModelBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;

        foreach (Renderer r in renderers)
        {
            bounds.Encapsulate(r.bounds);
        }

        return bounds;
    }

    // The pack's guns point their barrel along -X (the bullet flies along -X too, Ep 2)
    static Vector3 BarrelTip(Bounds bounds, float extraDistance)
    {
        return new Vector3(bounds.min.x - extraDistance, bounds.max.y - bounds.size.y * 0.3f, bounds.center.z);
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    // A one-shot burst of particles. Cone bursts fire along the object's forward (Z) axis turned by shapeRotation.
    static ParticleSystem AddBurst(GameObject go, Material mat, int count, Vector2 lifetime, Vector2 speed, Vector2 size,
        Color colorA, Color colorB, float gravity, float coneAngle, Vector3 shapeRotation, bool stretched)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.3f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = count * 2;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = coneAngle > 0f ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
        shape.angle = coneAngle;
        shape.radius = coneAngle > 0f ? 0.01f : 0.4f;
        shape.rotation = shapeRotation;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = fade;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        if (stretched)
        {
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.02f;
            renderer.lengthScale = 1.5f;
        }

        return ps;
    }

    static GameObject BuildImpactEffect(Material particleMat)
    {
        // Sparks bouncing off the surface a bullet hits (the object's forward = the surface normal)
        var go = new GameObject("ImpactSparks");
        ParticleSystem ps = AddBurst(go, particleMat, 10, new Vector2(0.1f, 0.3f), new Vector2(2f, 6f), new Vector2(0.03f, 0.06f),
            new Color(1f, 0.85f, 0.5f), new Color(1f, 0.55f, 0.2f), 1f, 40f, Vector3.zero, true);
        var main = ps.main;
        main.stopAction = ParticleSystemStopAction.Destroy;

        return SavePrefab(go, "ImpactSparks");
    }

    static GameObject BuildDeathEffect(Material particleMat)
    {
        // Burst of embers and a quick flash of light when an enemy is destroyed
        var go = new GameObject("EnemyDeathEffect");
        ParticleSystem ps = AddBurst(go, particleMat, 40, new Vector2(0.5f, 1.1f), new Vector2(2f, 6f), new Vector2(0.05f, 0.14f),
            new Color(1f, 0.3f, 0.12f), new Color(1f, 0.75f, 0.3f), 1f, 0f, Vector3.zero, false);
        var main = ps.main;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var flash = new GameObject("Flash").AddComponent<Light>();
        flash.transform.SetParent(go.transform, false);
        flash.type = LightType.Point;
        flash.color = new Color(1f, 0.45f, 0.2f);
        flash.intensity = 8f;
        flash.range = 7f;
        flash.gameObject.AddComponent<DestroyAfterTime>().time = 0.15f;

        return SavePrefab(go, "EnemyDeathEffect");
    }

    static GameObject BuildBullet(GameObject model, Material trailMat, GameObject impactPrefab)
    {
        // Ep 2: RifleBullet
        GameObject go = CopyModel(model);
        go.name = "RifleBullet";
        go.tag = "Damage";

        Bounds bounds = ModelBounds(go);
        var col = go.AddComponent<BoxCollider>();
        col.center = bounds.center;
        col.size = bounds.size;
        go.transform.localScale = Vector3.one * 3f;

        var rb = go.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.mass = 0.00001f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = trailMat;
        trail.time = 0.05f;
        trail.widthMultiplier = 0.04f;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.6f, 0.2f), 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;

        // Enemy bullets keep the slow speed so they can be dodged; the player's gun sets its own speed
        var bullet = go.AddComponent<Bullet>();
        bullet.speed = 15f;
        bullet.lifetime = 3f;
        bullet.impactEffect = impactPrefab;

        return SavePrefab(go, "RifleBullet");
    }

    static GameObject BuildWeaponFlash(Material particleMat)
    {
        // Ep 2: muzzle flash light, plus a bright core and a few sparks out of the barrel (-X)
        var go = new GameObject("WeaponFlash");
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.65f, 0.2f);
        light.intensity = 6f;
        light.range = 6f;
        go.AddComponent<DestroyAfterTime>().time = 0.1f;

        var core = new GameObject("Core");
        core.transform.SetParent(go.transform, false);
        AddBurst(core, particleMat, 2, new Vector2(0.04f, 0.06f), Vector2.zero, new Vector2(0.18f, 0.3f),
            new Color(1f, 0.8f, 0.45f), new Color(1f, 0.6f, 0.25f), 0f, 0f, Vector3.zero, false);
        var coreShape = core.GetComponent<ParticleSystem>().shape;
        coreShape.radius = 0.01f;

        var sparks = new GameObject("Sparks");
        sparks.transform.SetParent(go.transform, false);
        AddBurst(sparks, particleMat, 6, new Vector2(0.04f, 0.09f), new Vector2(6f, 12f), new Vector2(0.015f, 0.03f),
            new Color(1f, 0.85f, 0.5f), new Color(1f, 0.6f, 0.2f), 0f, 15f, new Vector3(0f, -90f, 0f), true);

        return SavePrefab(go, "WeaponFlash");
    }

    static GameObject BuildGun(string name, GameObject model, GameObject bulletPrefab, GameObject flashPrefab,
        AudioClip shootingSFX, float fireRate, int maxSize, float bloom, float recoilDistance, float recoilAngle,
        float cameraKick, bool automatic, float spawnDistance, float hipDistance)
    {
        // Ep 2-4, 10 and Stage 2A base stats
        GameObject go = CopyModel(model);
        go.name = name;

        Bounds bounds = ModelBounds(go);
        var spawnPoint = new GameObject("BulletSpawnPoint").transform;
        spawnPoint.SetParent(go.transform, false);
        spawnPoint.localPosition = BarrelTip(bounds, spawnDistance);

        var gun = go.AddComponent<Gun>();
        gun.reloadTime = 1f;
        gun.fireRate = fireRate;
        gun.maxSize = maxSize;
        gun.automatic = automatic;
        gun.bullet = bulletPrefab;
        gun.bulletSpeed = 80f;
        gun.bulletSpawnPoint = spawnPoint;
        gun.weaponFlash = flashPrefab;
        gun.damage = 10;
        gun.bloom = bloom;
        gun.noise = 0.25f;
        gun.recoilDistance = recoilDistance;
        gun.recoilAngle = recoilAngle;
        gun.cameraKick = cameraKick;
        gun.shootingSFX = shootingSFX;

        // Hold poses: the GunHolder is turned 90 on Y, so the gun's Z axis points right and its X axis points back.
        // Hip: down and to the right, back end hipDistance in front of the eye.
        // Aim: centred left/right, top edge just under the crosshair, back end in front of the eye.
        gun.hipPosition = new Vector3(0.19f - bounds.center.z, -0.12f - bounds.max.y, hipDistance + bounds.max.x);
        gun.aimPosition = new Vector3(-bounds.center.z, -bounds.max.y - 0.012f, 0.08f + bounds.max.x);
        Debug.Log($"[FPSGameBuilder] {name} bounds {bounds.min} - {bounds.max}, hip {gun.hipPosition}, aim {gun.aimPosition}");

        return SavePrefab(go, name);
    }

    static GameObject BuildDropped(string name, GameObject model, GameObject weaponPrefab, Material highlightMat)
    {
        // Ep 3: the weapon lying on the floor
        GameObject go = CopyModel(model);
        go.name = name;

        Bounds bounds = ModelBounds(go);
        var col = go.AddComponent<BoxCollider>();
        col.center = bounds.center;
        col.size = bounds.size * 1.3f;   // a little bigger so it's easy to aim at

        go.AddComponent<Rigidbody>();

        var pickup = go.AddComponent<Pickup>();
        pickup.highlightMaterial = highlightMat;
        pickup.weaponPrefab = weaponPrefab;
        pickup.lookRange = 3f;

        return SavePrefab(go, name);
    }

    static void SetDroppedWeapon(GameObject gunPrefab, GameObject droppedPrefab)
    {
        // Ep 4: the gun spawns its dropped version
        using (var scope = new PrefabUtility.EditPrefabContentsScope(AssetDatabase.GetAssetPath(gunPrefab)))
        {
            scope.prefabContentsRoot.GetComponent<Gun>().droppedWeapon = droppedPrefab;
        }
    }

    static GameObject BuildHitUI(Sprite vignetteSprite)
    {
        // Ep 8: red flash around the edges of the screen that fades out
        var go = new GameObject("HitUI", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = UILayer;
        Stretch((RectTransform)go.transform);

        var image = go.GetComponent<Image>();
        image.sprite = vignetteSprite;
        image.color = new Color(1f, 0.1f, 0.05f, 0.65f);
        image.raycastTarget = false;   // Ep 11: otherwise it blocks the Restart button
        go.AddComponent<UIFadeOut>().duration = 0.35f;

        return SavePrefab(go, "HitUI");
    }

    static GameObject BuildEnemy(GameObject gunModel, Material enemyMat, Material hitMat, Material eyeMat,
        Material barBackMat, Material barFillMat, GameObject bulletPrefab, GameObject flashPrefab,
        GameObject deathEffect, AudioClip shootingSFX)
    {
        // Ep 5: body
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Enemy";
        go.GetComponent<Renderer>().sharedMaterial = enemyMat;

        var rb = go.AddComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        // Glowing visor and chest light
        DecorPart(go.transform, "Eyes", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0.42f), new Vector3(0.75f, 0.12f, 0.3f), eyeMat);
        DecorPart(go.transform, "ChestLight", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0.47f), new Vector3(0.3f, 0.05f, 0.08f), eyeMat);

        // Ep 5-6: the AR model (no Gun script) on the front right, barrel pointing forward (+Z)
        GameObject gun = CopyModel(gunModel);
        gun.name = "AR";
        Bounds gunBounds = ModelBounds(gun);
        var spawnPoint = new GameObject("BulletSpawnPoint").transform;
        spawnPoint.SetParent(gun.transform, false);
        spawnPoint.localPosition = BarrelTip(gunBounds, 0.15f);

        gun.transform.SetParent(go.transform, false);
        gun.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        // Rotating 90 on Y maps the gun's x to the enemy's -z, so this puts the gun's back end at z = 0.1
        gun.transform.localPosition = new Vector3(0.45f, 0.1f - gunBounds.center.y, 0.1f + gunBounds.max.x);

        // Ep 6: NavMesh agent
        var agent = go.AddComponent<NavMeshAgent>();
        agent.speed = 2.5f;
        agent.baseOffset = 1f;
        agent.radius = 0.5f;
        agent.height = 2f;

        // Ep 5-7 and Stage 2C
        var enemy = go.AddComponent<Enemy>();
        enemy.health = 100;
        enemy.hitMat = hitMat;
        enemy.deathEffect = deathEffect;
        enemy.positionThreshold = 2f;
        enemy.idleTime = 5f;
        enemy.attackDistance = 5f;
        enemy.maxVisionDistance = 20f;
        enemy.minimumChasingHealth = 30f;
        enemy.bulletPrefab = bulletPrefab;
        enemy.bulletSpawnPoint = spawnPoint;
        enemy.bloom = 0.75f;
        enemy.fireRate = 0.5f;
        enemy.weaponFlash = flashPrefab;
        enemy.shootingSFX = shootingSFX;

        // Stage 2C: state label and a health bar above the head, both turned to face the camera
        var overhead = new GameObject("Overhead").transform;
        overhead.SetParent(go.transform, false);
        overhead.localPosition = new Vector3(0f, 1.4f, 0f);
        enemy.overhead = overhead;

        var label = new GameObject("StateLabel", typeof(RectTransform));
        label.transform.SetParent(overhead, false);
        label.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        var text = label.AddComponent<TextMeshPro>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = "IDLE";
        text.fontSize = 1.6f;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 6f;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(3f, 0.5f);
        enemy.stateLabel = text;

        const float barWidth = 0.9f;
        Transform barBack = DecorPart(overhead, "HealthBarBack", PrimitiveType.Quad, Vector3.zero, new Vector3(barWidth, 0.1f, 1f), barBackMat);
        barBack.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // The fill hangs off a pivot at the bar's left end, so scaling the pivot shrinks it towards the left
        var fillPivot = new GameObject("HealthBarFill").transform;
        fillPivot.SetParent(overhead, false);
        fillPivot.localPosition = new Vector3(-barWidth * 0.5f + 0.02f, 0f, -0.01f);
        float fillWidth = barWidth - 0.04f;
        Transform fill = DecorPart(fillPivot, "Fill", PrimitiveType.Quad, new Vector3(fillWidth * 0.5f, 0f, 0f), new Vector3(fillWidth, 0.06f, 1f), barFillMat);
        fill.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        enemy.healthBarFill = fillPivot;

        return SavePrefab(go, "Enemy");
    }

    static GameObject BuildAttachmentPickup(AttachmentType type, string label, Color color)
    {
        // Stage 2A: attachment item - a glowing spinning cube with its name floating above it
        string name = type + "Pickup";
        var go = new GameObject(name);
        go.layer = IgnoreRaycastLayer;   // doesn't block the pickup ray or the enemy's vision
        var trigger = go.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = Vector3.one * 0.8f;

        Transform visual = DecorPart(go.transform, "Visual", PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.28f,
            LitMat(type + "Mat", color, color * 2f, 0.6f));
        visual.localRotation = Quaternion.Euler(25f, 0f, 25f);
        visual.gameObject.layer = IgnoreRaycastLayer;

        var labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.layer = IgnoreRaycastLayer;
        labelObject.transform.SetParent(go.transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 0.42f, 0f);
        var text = labelObject.AddComponent<TextMeshPro>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = label;
        text.fontSize = 1.1f;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 4f;
        text.color = Color.Lerp(color, Color.white, 0.35f);
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(2f, 0.4f);

        var pickup = go.AddComponent<AttachmentPickup>();
        pickup.attachmentType = type;
        pickup.visual = visual;
        pickup.label = labelObject.transform;

        return SavePrefab(go, name);
    }

    // A primitive with no collider, used for decoration
    static Transform DecorPart(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static void PlacePrefab(GameObject prefab, Transform parent, Vector3 position, float yRotation)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yRotation, 0f));
    }

    // =====================================================================
    // Level
    // =====================================================================

    static void BuildLevel(Material groundMat, Material ceilingMat, Texture2D wallTexture, Material coverMat, Material crateMat,
        Material tableMat, Material trimMat, Material accentMat, Material ledMat)
    {
        var level = new GameObject("Level").transform;

        // Room: floor top at y = 0.5, walls 6 high
        LevelCube(level, "Floor", new Vector3(0f, 0f, 0f), new Vector3(50f, 1f, 30f), groundMat);
        LevelCube(level, "Ceiling", new Vector3(0f, 6.5f, 0f), new Vector3(50f, 1f, 30f), ceilingMat);
        WallCube(level, "Wall_North", new Vector3(0f, 3.5f, 15.5f), new Vector3(52f, 6f, 1f), wallTexture);
        WallCube(level, "Wall_South", new Vector3(0f, 3.5f, -15.5f), new Vector3(52f, 6f, 1f), wallTexture);
        WallCube(level, "Wall_East", new Vector3(25.5f, 3.5f, 0f), new Vector3(1f, 6f, 30f), wallTexture);
        WallCube(level, "Wall_West", new Vector3(-25.5f, 3.5f, 0f), new Vector3(1f, 6f, 30f), wallTexture);

        // Inner walls, with a glowing cap along the top edge
        WallCube(level, "InnerWall_1", new Vector3(-6f, 2f, 8f), new Vector3(1f, 3f, 14f), wallTexture);
        WallCube(level, "InnerWall_2", new Vector3(5f, 2f, -8f), new Vector3(1f, 3f, 14f), wallTexture);
        WallCube(level, "InnerWall_3", new Vector3(12f, 2f, 0f), new Vector3(8f, 3f, 1f), wallTexture);
        DecorCube(level, "InnerWall_1_Cap", new Vector3(-6f, 3.53f, 8f), new Vector3(1.04f, 0.06f, 14.04f), accentMat);
        DecorCube(level, "InnerWall_2_Cap", new Vector3(5f, 3.53f, -8f), new Vector3(1.04f, 0.06f, 14.04f), accentMat);
        DecorCube(level, "InnerWall_3_Cap", new Vector3(12f, 3.53f, 0f), new Vector3(8.04f, 0.06f, 1.04f), accentMat);

        // Light strips along the bottom of the outer walls
        DecorCube(level, "Trim_North", new Vector3(0f, 0.62f, 14.97f), new Vector3(50f, 0.06f, 0.06f), trimMat);
        DecorCube(level, "Trim_South", new Vector3(0f, 0.62f, -14.97f), new Vector3(50f, 0.06f, 0.06f), trimMat);
        DecorCube(level, "Trim_East", new Vector3(24.97f, 0.62f, 0f), new Vector3(0.06f, 0.06f, 30f), trimMat);
        DecorCube(level, "Trim_West", new Vector3(-24.97f, 0.62f, 0f), new Vector3(0.06f, 0.06f, 30f), trimMat);

        // Cover blocks
        LevelCube(level, "Cover_1", new Vector3(-12f, 1.25f, -11f), new Vector3(2f, 1.5f, 2f), coverMat);
        LevelCube(level, "Cover_2", new Vector3(0f, 1.25f, 4f), new Vector3(3f, 1.5f, 1f), coverMat);
        LevelCube(level, "Cover_3", new Vector3(18f, 1.25f, -9f), new Vector3(2f, 1.5f, 3f), coverMat);

        // Pillars from floor to ceiling
        Vector3[] pillars = { new Vector3(-12f, 3.25f, 4f), new Vector3(0f, 3.25f, -4f), new Vector3(-20f, 3.25f, 10f), new Vector3(20f, 3.25f, -3f) };
        for (int i = 0; i < pillars.Length; i++)
        {
            WallCube(level, "Pillar_" + (i + 1), pillars[i], new Vector3(1.2f, 5.5f, 1.2f), wallTexture);
        }

        // Crates stacked in the corners
        Vector3[] crates =
        {
            new Vector3(-23.6f, 1.1f, 13.6f), new Vector3(-22.3f, 1.1f, 13.7f), new Vector3(-23.5f, 2.3f, 13.6f),
            new Vector3(23.6f, 1.1f, -13.6f), new Vector3(22.3f, 1.1f, -13.5f), new Vector3(23.5f, 2.3f, -13.6f),
            new Vector3(8f, 1.1f, -13.6f), new Vector3(-3f, 1.1f, 13.6f),
        };
        for (int i = 0; i < crates.Length; i++)
        {
            Transform crate = LevelCube(level, "Crate_" + (i + 1), crates[i], Vector3.one * 1.2f, crateMat);
            crate.rotation = Quaternion.Euler(0f, (i * 37f) % 20f - 10f, 0f);
        }

        // Armory table in front of the player with the two weapons on it
        LevelCube(level, "ArmoryTable", new Vector3(-16f, 0.95f, 0f), new Vector3(1.6f, 0.9f, 5f), tableMat);
        DecorCube(level, "ArmoryTable_TrimFront", new Vector3(-16.81f, 1.38f, 0f), new Vector3(0.03f, 0.03f, 5.02f), trimMat);
        DecorCube(level, "ArmoryTable_TrimBack", new Vector3(-15.19f, 1.38f, 0f), new Vector3(0.03f, 0.03f, 5.02f), trimMat);

        // Raised platform with a ramp up to it
        LevelCube(level, "Platform", new Vector3(20f, 1.75f, 11f), new Vector3(10f, 2.5f, 8f), coverMat);
        DecorCube(level, "Platform_Trim", new Vector3(15f, 3.02f, 11f), new Vector3(0.06f, 0.04f, 8f), trimMat);
        float rise = 2.5f;
        float run = 7f;
        float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        float length = Mathf.Sqrt(rise * rise + run * run);
        Transform ramp = LevelCube(level, "Ramp", new Vector3(11.5f, 1.75f - 0.25f, 11f), new Vector3(length, 0.5f, 3f), coverMat);
        ramp.rotation = Quaternion.Euler(0f, 0f, angle);

        // Ep 9: LED strips in the ceiling, with a light under each so the room is lit before baking
        var lights = new GameObject("Lights").transform;
        Vector3[] ledPositions =
        {
            new Vector3(-16f, 5.95f, -7f), new Vector3(-16f, 5.95f, 7f),
            new Vector3(0f, 5.95f, -7f), new Vector3(0f, 5.95f, 7f),
            new Vector3(16f, 5.95f, -7f), new Vector3(16f, 5.95f, 7f),
        };

        foreach (Vector3 pos in ledPositions)
        {
            DecorCube(level, "LED", pos, new Vector3(6f, 0.1f, 1f), ledMat);

            var light = new GameObject("LED Light").AddComponent<Light>();
            light.transform.SetParent(lights, false);
            light.transform.position = pos + Vector3.down * 0.5f;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.92f, 0.8f);
            light.intensity = 22f;
            light.range = 22f;
            light.lightmapBakeType = LightmapBakeType.Mixed;
        }
    }

    static Transform LevelCube(Transform parent, string name, Vector3 position, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.layer = GroundLayer;   // NavMesh, jump check and enemy vision all use it
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI);
        return go.transform;
    }

    // A wall with its own material, so the panel texture is tiled to its size (2 m wide, 3 m high panels)
    static Transform WallCube(Transform parent, string name, Vector3 position, Vector3 scale, Texture2D wallTexture)
    {
        Material mat = LitMat(name + "Mat", Color.white, null, 0.3f, 0f, LevelMatDir);
        mat.SetTexture("_BaseMap", wallTexture);
        float length = Mathf.Max(scale.x, scale.z);
        mat.SetTextureScale("_BaseMap", new Vector2(Mathf.Max(1f, Mathf.Round(length / 2f)), Mathf.Max(1f, Mathf.Round(scale.y / 3f))));
        return LevelCube(parent, name, position, scale, mat);
    }

    // Trims, caps and lamps: not walkable, no collider, not part of the NavMesh
    static Transform DecorCube(Transform parent, string name, Vector3 position, Vector3 scale, Material mat)
    {
        Transform t = DecorPart(parent, name, PrimitiveType.Cube, Vector3.zero, scale, mat);
        t.position = position;
        t.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.ContributeGI);
        return t;
    }

    static void BuildPatrolPoints()
    {
        // Ep 6: the parent has the tag, the children are the points
        var parent = new GameObject("PatrolPoints");
        parent.tag = "PatrolPoint";

        Vector3[] points =
        {
            new Vector3(-12f, 1f, 10f), new Vector3(0f, 1f, -10f), new Vector3(14f, 1f, -8f),
            new Vector3(20f, 3.5f, 11f), new Vector3(10f, 1f, 5f), new Vector3(-15f, 1f, -2f),
        };

        for (int i = 0; i < points.Length; i++)
        {
            var point = new GameObject("Point" + (i + 1)).transform;
            point.SetParent(parent.transform, false);
            point.position = points[i];
        }
    }

    static void BakeNavMesh(string scenePath)
    {
        var surface = new GameObject("NavMesh Surface").AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.layerMask = 1 << GroundLayer;
        surface.BuildNavMesh();

        string folder = Path.Combine(Path.GetDirectoryName(scenePath), Path.GetFileNameWithoutExtension(scenePath)).Replace('\\', '/');
        EnsureFolder(folder);
        string assetPath = folder + "/NavMesh-NavMesh Surface.asset";
        AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(surface.navMeshData, assetPath);
    }

    // =====================================================================
    // Player
    // =====================================================================

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static void SetupPlayer(GameObject player, Transform cam, AudioClip footstep)
    {
        player.transform.SetPositionAndRotation(new Vector3(-20f, 1.5f, 0f), Quaternion.Euler(0f, 90f, 0f));

        var rb = player.GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.angularDamping = 10f;   // Ep 4: stops the spinning

        // Ep 1: PlayerInput with Send Messages (full name: the generated wrapper class is also called PlayerInput)
        var playerInput = GetOrAdd<UnityEngine.InputSystem.PlayerInput>(player);
        playerInput.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        playerInput.defaultActionMap = "OnFoot";
        playerInput.notificationBehavior = PlayerNotifications.SendMessages;

        var movement = GetOrAdd<PlayerMovement>(player);
        movement.moveSpeed = 5f;
        movement.jumpForce = 5f;
        movement.groundCheck = player.transform.Find("GroundCheck");
        movement.groundDistance = 0.4f;
        movement.groundMask = 1 << GroundLayer;
        movement.footstepSFX = footstep;

        var look = GetOrAdd<PlayerLook>(player);
        look.cam = cam;
        look.mouseSensitivity = 12f;
        look.aimSensitivityMultiplier = 0.6f;

        // Ep 2: camera and gun holder
        var camera = cam.GetComponent<Camera>();
        camera.nearClipPlane = 0.01f;
        camera.fieldOfView = 70f;
        Transform gunHolder = cam.Find("GunHolder");
        if (gunHolder != null)
        {
            Object.DestroyImmediate(gunHolder.gameObject);
        }
        gunHolder = new GameObject("GunHolder").transform;
        gunHolder.SetParent(cam, false);
        gunHolder.localPosition = HipPosition;
        gunHolder.localRotation = Quaternion.Euler(0f, 90f, 0f);

        var shooting = GetOrAdd<PlayerShooting>(player);
        shooting.gunHolder = gunHolder;
        shooting.gun = null;   // Ep 3: start with no gun, pick one up

        GetOrAdd<PlayerHealth>(player).health = 100;

        var attachments = GetOrAdd<WeaponAttachments>(player);
        attachments.hasScope = false;
        attachments.hasSilencer = false;
        attachments.hasExtendedMag = false;
        attachments.hasRapidFire = false;
        attachments.hasDamageBoost = false;

        GetOrAdd<InputHandler>(player);

        // Aim down sights, sway, bob, recoil and reload/equip animation
        var motion = gunHolder.gameObject.AddComponent<WeaponMotion>();
        motion.playerShooting = shooting;
        motion.playerMovement = movement;
        motion.playerLook = look;
        motion.weaponAttachments = attachments;
        motion.cam = camera;
        motion.hipPosition = HipPosition;
        motion.hipRotation = new Vector3(0f, 90f, 0f);
    }

    // =====================================================================
    // UI
    // =====================================================================

    // Builds the HUD and the pause / death / victory screens, and returns the command history text
    static TextMeshProUGUI BuildUI(GameObject player, GameStateManager gameStateManager, GameObject hitUIPrefab, UISprites sprites)
    {
        var canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.layer = UILayer;
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform canvas = canvasGO.transform;

        var uiManager = canvasGO.AddComponent<UIManager>();
        uiManager.playerHealth = player.GetComponent<PlayerHealth>();
        uiManager.playerShooting = player.GetComponent<PlayerShooting>();
        uiManager.weaponAttachments = player.GetComponent<WeaponAttachments>();
        uiManager.hitUI = hitUIPrefab;
        uiManager.accentColor = AccentColor;
        uiManager.dangerColor = DangerColor;

        // Ep 8: red edges that pulse when health is low (behind everything else)
        Image lowHealth = UIImage("LowHealthVignette", canvas, new Color(DangerColor.r, 0.05f, 0.05f, 0f), sprites.vignette);
        Stretch(lowHealth.rectTransform);
        uiManager.lowHealthVignette = lowHealth;

        BuildCrosshair(canvas, player, sprites);

        // Stage 2B: command history, top-left
        Image historyPanel = UIPanel("CommandHistoryPanel", canvas, new Color(PanelColor.r, PanelColor.g, PanelColor.b, 0.45f), sprites.rounded);
        Place(historyPanel.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(400f, 236f));
        TextMeshProUGUI historyText = UIText("CommandHistoryText", historyPanel.transform, "", 17f, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        Place(historyText.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(370f, 212f));

        // Stage 2D: kills and enemies left, top-centre
        Image objectivePanel = UIPanel("ObjectivePanel", canvas, PanelColor, sprites.rounded);
        Place(objectivePanel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(380f, 52f));
        uiManager.killText = UIText("KillText", objectivePanel.transform, "KILLS  0", 22f, TextAlignmentOptions.Left, FontStyles.Normal);
        Place(uiManager.killText.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(160f, 40f));
        uiManager.enemiesText = UIText("EnemiesText", objectivePanel.transform, "HOSTILES  0", 22f, TextAlignmentOptions.Right, FontStyles.Normal);
        uiManager.enemiesText.color = AccentColor;
        Place(uiManager.enemiesText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(180f, 40f));
        Image divider = UIImage("Divider", objectivePanel.transform, new Color(1f, 1f, 1f, 0.2f), sprites.pixel);
        Place(divider.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1f, 24f));

        // Short messages under the objective ("ENEMY DOWN", "SCOPE ACQUIRED", ...)
        Image toastPanel = UIPill("Toast", canvas, sprites.rounded, new Vector2(0.5f, 1f), new Vector2(0f, -92f), 20f, out TextMeshProUGUI toastText);
        uiManager.toast = toastPanel.gameObject.AddComponent<CanvasGroup>();
        uiManager.toastText = toastText;

        // "[E] PICK UP AR" under the crosshair
        Image interactPanel = UIPill("InteractPrompt", canvas, sprites.rounded, new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), 22f, out TextMeshProUGUI interactText);
        uiManager.interactPrompt = interactPanel.gameObject;
        uiManager.interactText = interactText;

        BuildHealthPanel(canvas, uiManager, sprites);
        BuildWeaponPanel(canvas, uiManager, sprites);

        TextMeshProUGUI footer = UIText("PauseHint", canvas, "<b>P</b>  PAUSE & CONTROLS", 14f, TextAlignmentOptions.Bottom, FontStyles.Normal);
        footer.color = new Color(1f, 1f, 1f, 0.35f);
        footer.characterSpacing = 4f;
        Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(400f, 24f));

        // ---------- Screens ----------
        uiManager.pauseUI = BuildPauseScreen(canvas, uiManager, gameStateManager, sprites);

        Transform deathContent = BuildEndScreen(canvas, "DeathUI", "YOU DIED", null, DangerColor,
            new Color(0.16f, 0.02f, 0.02f, 0.85f), "RESTART", uiManager, sprites, out uiManager.deathStatsText);
        uiManager.deathUI = deathContent.gameObject;

        Transform victoryContent = BuildEndScreen(canvas, "VictoryUI", "AREA CLEARED", "All hostiles eliminated", AccentColor,
            new Color(0.02f, 0.05f, 0.08f, 0.85f), "PLAY AGAIN", uiManager, sprites, out uiManager.victoryStatsText);
        uiManager.victoryUI = victoryContent.gameObject;

        // Ep 8, 11, Stage 2D: health colour goes green -> orange -> red
        var gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(DangerColor, 0f),
                new GradientColorKey(new Color(1f, 0.6f, 0.15f), 0.45f),
                new GradientColorKey(new Color(0.35f, 0.95f, 0.55f), 1f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        uiManager.healthGradient = gradient;

        // The Input System needs its own UI module for the buttons to be clickable
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        return historyText;
    }

    static void BuildCrosshair(Transform canvas, GameObject player, UISprites sprites)
    {
        // Ep 11: crosshair - four lines and a dot, spread driven by CrosshairUI
        var root = new GameObject("Crosshair", typeof(RectTransform), typeof(CanvasGroup));
        root.layer = UILayer;
        root.transform.SetParent(canvas, false);
        Place((RectTransform)root.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));

        var crosshair = root.AddComponent<CrosshairUI>();
        crosshair.playerShooting = player.GetComponent<PlayerShooting>();
        crosshair.playerBody = player.GetComponent<Rigidbody>();
        crosshair.crosshairGroup = root.GetComponent<CanvasGroup>();

        CrosshairLine("Dot", root.transform, new Vector2(3f, 3f), 0f, Vector2.zero);
        crosshair.top = CrosshairLine("Top", root.transform, new Vector2(2f, crosshair.lineLength), 0f, Vector2.zero).rectTransform;
        crosshair.bottom = CrosshairLine("Bottom", root.transform, new Vector2(2f, crosshair.lineLength), 0f, Vector2.zero).rectTransform;
        crosshair.left = CrosshairLine("Left", root.transform, new Vector2(crosshair.lineLength, 2f), 0f, Vector2.zero).rectTransform;
        crosshair.right = CrosshairLine("Right", root.transform, new Vector2(crosshair.lineLength, 2f), 0f, Vector2.zero).rectTransform;

        // Hit marker: an X that flashes when a bullet hits (white) or kills (red)
        var marker = new GameObject("HitMarker", typeof(RectTransform), typeof(CanvasGroup));
        marker.layer = UILayer;
        marker.transform.SetParent(canvas, false);
        Place((RectTransform)marker.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        crosshair.hitMarker = marker.GetComponent<CanvasGroup>();
        crosshair.hitMarker.alpha = 0f;
        crosshair.hitMarkerLines = new[]
        {
            CrosshairLine("TopRight", marker.transform, new Vector2(2.5f, 11f), -45f, new Vector2(10f, 10f)),
            CrosshairLine("TopLeft", marker.transform, new Vector2(2.5f, 11f), 45f, new Vector2(-10f, 10f)),
            CrosshairLine("BottomRight", marker.transform, new Vector2(2.5f, 11f), 45f, new Vector2(10f, -10f)),
            CrosshairLine("BottomLeft", marker.transform, new Vector2(2.5f, 11f), -45f, new Vector2(-10f, -10f)),
        };
    }

    static Image CrosshairLine(string name, Transform parent, Vector2 size, float angle, Vector2 position)
    {
        Image line = UIImage(name, parent, Color.white, null);
        Place(line.rectTransform, new Vector2(0.5f, 0.5f), position, size);
        line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);

        // Thin dark outline keeps it readable on bright walls
        var outline = line.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.45f);
        outline.effectDistance = new Vector2(1f, -1f);
        return line;
    }

    static void BuildHealthPanel(Transform canvas, UIManager uiManager, UISprites sprites)
    {
        // Ep 11: health, bottom-left
        Image panel = UIPanel("HealthPanel", canvas, PanelColor, sprites.rounded);
        Place(panel.rectTransform, new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(380f, 92f));

        TextMeshProUGUI label = UIText("Label", panel.transform, "HEALTH", 15f, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        label.color = DimTextColor;
        label.characterSpacing = 6f;
        Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(160f, 24f));

        uiManager.healthText = UIText("HealthText", panel.transform, "100", 40f, TextAlignmentOptions.TopRight);
        Place(uiManager.healthText.rectTransform, new Vector2(1f, 1f), new Vector2(-18f, -4f), new Vector2(160f, 48f));

        Image background = UIImage("HealthBarBackground", panel.transform, new Color(1f, 1f, 1f, 0.08f), sprites.pixel);
        Place(background.rectTransform, new Vector2(0f, 0f), new Vector2(18f, 16f), new Vector2(344f, 12f));

        uiManager.healthTrail = FillBar("HealthTrail", background.transform, new Color(1f, 1f, 1f, 0.55f), sprites.pixel);
        uiManager.healthBar = FillBar("HealthBar", background.transform, Color.green, sprites.pixel);
    }

    static void BuildWeaponPanel(Transform canvas, UIManager uiManager, UISprites sprites)
    {
        // Ep 11 + Stage 2A: weapon, ammo and attachments, bottom-right
        Image panel = UIPanel("WeaponPanel", canvas, PanelColor, sprites.rounded);
        Place(panel.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(480f, 128f));

        // Top row: weapon name on the left, big ammo count on the right. Stats line under both.
        uiManager.weaponNameText = UIText("WeaponName", panel.transform, "UNARMED", 28f, TextAlignmentOptions.TopLeft);
        uiManager.weaponNameText.characterSpacing = 4f;
        uiManager.weaponNameText.textWrappingMode = TextWrappingModes.NoWrap;
        uiManager.weaponNameText.overflowMode = TextOverflowModes.Ellipsis;
        Place(uiManager.weaponNameText.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(290f, 36f));

        uiManager.ammoText = UIText("AmmoText", panel.transform, "", 54f, TextAlignmentOptions.TopRight);
        uiManager.ammoText.textWrappingMode = TextWrappingModes.NoWrap;
        Place(uiManager.ammoText.rectTransform, new Vector2(1f, 1f), new Vector2(-18f, -4f), new Vector2(160f, 64f));

        uiManager.weaponStatsText = UIText("WeaponStats", panel.transform, "", 14f, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        uiManager.weaponStatsText.color = DimTextColor;
        uiManager.weaponStatsText.textWrappingMode = TextWrappingModes.NoWrap;
        uiManager.weaponStatsText.enableAutoSizing = true;
        uiManager.weaponStatsText.fontSizeMin = 10f;
        uiManager.weaponStatsText.fontSizeMax = 14f;
        Place(uiManager.weaponStatsText.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -72f), new Vector2(444f, 22f));

        uiManager.ammoHintText = UIText("AmmoHint", panel.transform, "", 17f, TextAlignmentOptions.BottomLeft);
        uiManager.ammoHintText.characterSpacing = 4f;
        Place(uiManager.ammoHintText.rectTransform, new Vector2(0f, 0f), new Vector2(18f, 22f), new Vector2(200f, 26f));

        Image reloadBackground = UIImage("ReloadBarBackground", panel.transform, new Color(1f, 1f, 1f, 0.12f), sprites.pixel);
        Place(reloadBackground.rectTransform, new Vector2(0f, 0f), new Vector2(18f, 14f), new Vector2(200f, 4f));
        uiManager.reloadBar = FillBar("ReloadBar", reloadBackground.transform, AccentColor, sprites.pixel);

        // Attachment chips above the panel, lit when the attachment is on (keys 1 - 5)
        var chipRow = new GameObject("AttachmentChips", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        chipRow.layer = UILayer;
        chipRow.transform.SetParent(canvas, false);
        Place((RectTransform)chipRow.transform, new Vector2(1f, 0f), new Vector2(-24f, 160f), new Vector2(480f, 26f));
        var layout = chipRow.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleRight;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        string[] chipNames = { "SCOPE", "SILENCER", "EXT MAG", "RAPID", "DMG+" };
        uiManager.attachmentChips = new Image[chipNames.Length];
        uiManager.attachmentChipLabels = new TextMeshProUGUI[chipNames.Length];

        for (int i = 0; i < chipNames.Length; i++)
        {
            Image chip = UIPanel("Chip_" + chipNames[i], chipRow.transform, new Color(1f, 1f, 1f, 0.08f), sprites.rounded, 2.5f);
            chip.rectTransform.sizeDelta = new Vector2(90f, 26f);
            TextMeshProUGUI chipLabel = UIText("Label", chip.transform, $"<size=80%>{i + 1}</size>  {chipNames[i]}", 13f, TextAlignmentOptions.Center);
            chipLabel.color = new Color(1f, 1f, 1f, 0.45f);
            chipLabel.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(chipLabel.rectTransform);

            uiManager.attachmentChips[i] = chip;
            uiManager.attachmentChipLabels[i] = chipLabel;
        }
    }

    static GameObject BuildPauseScreen(Transform canvas, UIManager uiManager, GameStateManager gameStateManager, UISprites sprites)
    {
        // Stage 2C: pause screen with buttons on the left and the controls on the right
        Image overlay = UIImage("PauseUI", canvas, new Color(0.02f, 0.03f, 0.05f, 0.78f), null);
        Stretch(overlay.rectTransform);

        Image menu = UIPanel("MenuPanel", overlay.transform, PanelColor, sprites.rounded);
        Place(menu.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-250f, 0f), new Vector2(460f, 480f));

        TextMeshProUGUI title = UIText("Title", menu.transform, "PAUSED", 64f, TextAlignmentOptions.Center);
        title.characterSpacing = 12f;
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(420f, 80f));

        TextMeshProUGUI subtitle = UIText("Subtitle", menu.transform, "Press P or Esc to resume", 18f, TextAlignmentOptions.Center, FontStyles.Normal);
        subtitle.color = DimTextColor;
        Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 115f), new Vector2(420f, 30f));

        Button resume = UIButton("ResumeButton", menu.transform, "RESUME", sprites.rounded, new Vector2(0f, 30f));
        UnityEventTools.AddPersistentListener(resume.onClick, gameStateManager.TogglePause);
        Button restart = UIButton("RestartButton", menu.transform, "RESTART", sprites.rounded, new Vector2(0f, -50f));
        UnityEventTools.AddPersistentListener(restart.onClick, uiManager.RestartGame);
        Button quit = UIButton("QuitButton", menu.transform, "QUIT", sprites.rounded, new Vector2(0f, -130f));
        UnityEventTools.AddPersistentListener(quit.onClick, uiManager.QuitGame);

        Image controls = UIPanel("ControlsPanel", overlay.transform, PanelColor, sprites.rounded);
        Place(controls.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(250f, 0f), new Vector2(460f, 480f));

        TextMeshProUGUI controlsTitle = UIText("Title", controls.transform, "CONTROLS", 26f, TextAlignmentOptions.TopLeft);
        controlsTitle.color = AccentColor;
        controlsTitle.characterSpacing = 8f;
        Place(controlsTitle.rectTransform, new Vector2(0f, 1f), new Vector2(36f, -32f), new Vector2(380f, 36f));

        string[,] bindings =
        {
            { "WASD", "Move" }, { "SPACE", "Jump" }, { "MOUSE", "Look" }, { "LEFT CLICK", "Shoot" },
            { "RIGHT CLICK", "Aim down sights" }, { "R", "Reload" }, { "E", "Pick up / swap weapon" },
            { "Q", "Drop weapon" }, { "1 - 5", "Toggle attachments" }, { "Z", "Undo last command" },
            { "P / ESC", "Pause" },
        };
        var body = new System.Text.StringBuilder();
        for (int i = 0; i < bindings.GetLength(0); i++)
        {
            body.Append($"<b>{bindings[i, 0]}</b><pos=40%><color=#FFFFFFB0>{bindings[i, 1]}</color>\n");
        }
        TextMeshProUGUI controlsText = UIText("Bindings", controls.transform, body.ToString(), 19f, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        controlsText.textWrappingMode = TextWrappingModes.NoWrap;
        controlsText.lineSpacing = 18f;
        Place(controlsText.rectTransform, new Vector2(0f, 1f), new Vector2(36f, -86f), new Vector2(390f, 370f));

        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    // Ep 11: death screen with Restart button (and the same layout for the victory screen)
    static Transform BuildEndScreen(Transform canvas, string name, string heading, string subheading, Color headingColor,
        Color backgroundColor, string primaryButton, UIManager uiManager, UISprites sprites, out TextMeshProUGUI statsText)
    {
        Image overlay = UIImage(name, canvas, backgroundColor, null);
        Stretch(overlay.rectTransform);

        TextMeshProUGUI title = UIText("Title", overlay.transform, heading, 104f, TextAlignmentOptions.Center);
        title.color = headingColor;
        title.characterSpacing = 14f;
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1400f, 130f));

        if (subheading != null)
        {
            TextMeshProUGUI sub = UIText("Subtitle", overlay.transform, subheading, 24f, TextAlignmentOptions.Center, FontStyles.Normal);
            sub.color = DimTextColor;
            Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 115f), new Vector2(900f, 36f));
        }

        statsText = UIText("Stats", overlay.transform, "", 24f, TextAlignmentOptions.Center, FontStyles.Normal);
        Place(statsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(1200f, 40f));

        Button primary = UIButton("RestartGameButton", overlay.transform, primaryButton, sprites.rounded, new Vector2(0f, -50f));
        UnityEventTools.AddPersistentListener(primary.onClick, uiManager.RestartGame);
        Button quit = UIButton("QuitButton", overlay.transform, "QUIT", sprites.rounded, new Vector2(0f, -130f));
        UnityEventTools.AddPersistentListener(quit.onClick, uiManager.QuitGame);

        overlay.gameObject.SetActive(false);
        return overlay.transform;
    }

    static Image UIImage(string name, Transform parent, Color color, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = UILayer;
        go.transform.SetParent(parent, false);

        var image = go.GetComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    // A rounded, 9-sliced panel. A bigger multiplier makes the corners smaller.
    static Image UIPanel(string name, Transform parent, Color color, Sprite rounded, float cornerMultiplier = 1f)
    {
        Image image = UIImage(name, parent, color, rounded);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = cornerMultiplier;
        return image;
    }

    // A rounded panel that grows to fit its one line of text
    static Image UIPill(string name, Transform parent, Sprite rounded, Vector2 anchor, Vector2 position, float fontSize, out TextMeshProUGUI text)
    {
        Image panel = UIPanel(name, parent, PanelColor, rounded, 1.5f);
        Place(panel.rectTransform, anchor, position, new Vector2(300f, 44f));
        panel.rectTransform.pivot = new Vector2(0.5f, 1f);

        var layout = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 10, 10);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        text = UIText("Text", panel.transform, "", fontSize, TextAlignmentOptions.Center, FontStyles.Normal);
        text.characterSpacing = 3f;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return panel;
    }

    static Button UIButton(string name, Transform parent, string label, Sprite rounded, Vector2 position)
    {
        Image image = UIPanel(name, parent, Color.white, rounded, 2f);
        Place(image.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(380f, 62f));
        image.raycastTarget = true;

        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0.1f);
        colors.highlightedColor = new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0.9f);
        colors.pressedColor = new Color(AccentColor.r * 0.8f, AccentColor.g * 0.8f, AccentColor.b * 0.8f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        TextMeshProUGUI text = UIText("Text", image.transform, label, 24f, TextAlignmentOptions.Center);
        text.characterSpacing = 8f;
        Stretch(text.rectTransform);
        return button;
    }

    // A filled image that covers its parent, used for the health and reload bars
    static Image FillBar(string name, Transform parent, Color color, Sprite pixelSprite)
    {
        Image bar = UIImage(name, parent, color, pixelSprite);
        Stretch(bar.rectTransform);
        bar.type = Image.Type.Filled;
        bar.fillMethod = Image.FillMethod.Horizontal;
        bar.fillOrigin = (int)Image.OriginHorizontal.Left;
        return bar;
    }

    static TextMeshProUGUI UIText(string name, Transform parent, string text, float size, TextAlignmentOptions alignment,
        FontStyles style = FontStyles.Bold)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.layer = UILayer;
        go.transform.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = alignment;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    // Anchors and pivots at the same corner, then offsets from it
    static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
    }
}
