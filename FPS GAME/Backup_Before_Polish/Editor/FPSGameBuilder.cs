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
    const string ModelDir = "Assets/LowPolyWeapons_LITE/Prefabs";
    const int GroundLayer = 3;
    const int IgnoreRaycastLayer = 2;
    const int UILayer = 5;

    static readonly string[] GeneratedRoots =
    {
        "Ground", "Level", "Lights", "NavMesh Surface", "PatrolPoints", "Enemies", "Weapons",
        "AttachmentPickups", "Canvas", "EventSystem", "AudioManager", "GameStateManager"
    };

    [MenuItem("Tools/Build FPS Game")]
    public static void Build()
    {
        if (!File.Exists(BackupPath))
        {
            AssetDatabase.CopyAsset(ScenePath, BackupPath);
        }

        EnsureFolder(PrefabDir);
        EnsureFolder(MatDir);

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

        // ---------- Materials ----------
        Material highlightMat = LitMat("HighlightMat", new Color(0.2f, 0.45f, 1f));
        Material enemyMat = LitMat("EnemyMat", new Color(0.45f, 0.05f, 0.05f));
        Material enemyHitMat = LitMat("EnemyHitMat", Color.white);
        Material enemyEyeMat = LitMat("EnemyEyeMat", new Color(1f, 0.1f, 0.1f));
        Material groundMat = LitMat("GroundMat", new Color(0.12f, 0.16f, 0.32f));
        Material wallMat = LitMat("WallMat", new Color(0.32f, 0.45f, 0.75f));
        Material coverMat = LitMat("CoverMat", new Color(0.22f, 0.3f, 0.5f));
        Material ledMat = LitMat("LEDMat", new Color(1f, 0.6f, 0.25f), new Color(1f, 0.55f, 0.2f) * 4f);
        Material trailMat = TrailMat();

        // ---------- Audio and sprites ----------
        AudioClip akShot = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/AK_Shot.wav");
        AudioClip glockShot = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Glock_Shot.wav");
        AudioClip footstep = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Player_Footstep.wav");
        AudioClip playerHit = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Player_Hit.wav");
        Sprite crosshairSprite = LoadSprite("Assets/Sprites/crosshair.png");
        Sprite pixelSprite = LoadSprite("Assets/Sprites/pixel.png");

        // ---------- Prefabs ----------
        GameObject arModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Weapon_02.prefab");
        GameObject glockModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Weapon_01.prefab");
        GameObject bulletModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/BulletLite_01.prefab");

        GameObject bulletPrefab = BuildBullet(bulletModel, trailMat);
        GameObject flashPrefab = BuildWeaponFlash();
        GameObject arPrefab = BuildGun("AR", arModel, bulletPrefab, flashPrefab, akShot, 0.15f, 20, 0.3f, 0.1f, 0.05f);
        GameObject glockPrefab = BuildGun("Glock", glockModel, bulletPrefab, flashPrefab, glockShot, 0.3f, 10, 0.2f, 0.05f, 0.15f);
        GameObject arDropped = BuildDropped("AR_Dropped", arModel, arPrefab, highlightMat);
        GameObject glockDropped = BuildDropped("Glock_Dropped", glockModel, glockPrefab, highlightMat);
        SetDroppedWeapon(arPrefab, arDropped);
        SetDroppedWeapon(glockPrefab, glockDropped);
        GameObject hitUIPrefab = BuildHitUI();
        GameObject enemyPrefab = BuildEnemy(arModel, enemyMat, enemyHitMat, enemyEyeMat, bulletPrefab, flashPrefab, akShot);

        GameObject[] attachmentPrefabs =
        {
            BuildAttachmentPickup(AttachmentType.Scope, new Color(0f, 0.9f, 1f)),
            BuildAttachmentPickup(AttachmentType.Silencer, new Color(0.6f, 0.6f, 0.6f)),
            BuildAttachmentPickup(AttachmentType.ExtendedMag, new Color(1f, 0.85f, 0f)),
            BuildAttachmentPickup(AttachmentType.RapidFire, new Color(1f, 0.3f, 0.9f)),
            BuildAttachmentPickup(AttachmentType.DamageBoost, new Color(1f, 0.15f, 0.1f)),
        };

        // ---------- Level (Ep 9) ----------
        BuildLevel(groundMat, wallMat, coverMat, ledMat);
        BuildPatrolPoints();

        // ---------- Player (Ep 1-4, 8, 10 and Stage 2) ----------
        GameObject player = GameObject.Find("Player");
        Transform cam = player.transform.Find("Main Camera");
        SetupPlayer(player, cam, footstep);

        // ---------- UI (Ep 8, 11 and Stage 2) ----------
        UIRefs ui = BuildUI(player.GetComponent<PlayerHealth>(), hitUIPrefab, crosshairSprite, pixelSprite);
        player.GetComponent<WeaponAttachments>().attachmentText = ui.attachmentText;
        player.GetComponent<InputHandler>().historyText = ui.historyText;

        // ---------- Managers (Ep 10, Stage 2C/2D) ----------
        var audioManager = new GameObject("AudioManager").AddComponent<AudioManager>();
        audioManager.playerHealth = player.GetComponent<PlayerHealth>();
        audioManager.playerHitSFX = playerHit;

        var gameStateManager = new GameObject("GameStateManager").AddComponent<GameStateManager>();
        gameStateManager.playerHealth = player.GetComponent<PlayerHealth>();

        // ---------- Place weapons, enemies and attachments ----------
        var weapons = new GameObject("Weapons").transform;
        PlacePrefab(arDropped, weapons, new Vector3(-16f, 1f, -1.5f), 30f);
        PlacePrefab(glockDropped, weapons, new Vector3(-16f, 1f, 1.5f), -20f);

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

        // ---------- NavMesh (Ep 6, 9) and lighting settings (Ep 9) ----------
        BakeNavMesh(scene.path);
        SetupLightingSettings();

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

        AddButton("Shoot", "<Mouse>/leftButton");
        AddButton("ShootRelease", "<Mouse>/leftButton", "press(behavior=1)");   // Release Only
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

    // =====================================================================
    // Assets
    // =====================================================================

    static Material LitMat(string name, Color color, Color? emission = null)
    {
        string path = MatDir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetColor("_BaseColor", color);

        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }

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

    static GameObject BuildBullet(GameObject model, Material trailMat)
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
        trail.widthMultiplier = 0.05f;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.yellow, 0f), new GradientColorKey(Color.yellow, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;

        var bullet = go.AddComponent<Bullet>();
        bullet.speed = 15f;
        bullet.lifetime = 3f;

        return SavePrefab(go, "RifleBullet");
    }

    static GameObject BuildWeaponFlash()
    {
        // Ep 2: muzzle flash light
        var go = new GameObject("WeaponFlash");
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.65f, 0.2f);
        light.intensity = 5f;
        light.range = 5f;
        go.AddComponent<DestroyAfterTime>().time = 0.1f;

        return SavePrefab(go, "WeaponFlash");
    }

    static GameObject BuildGun(string name, GameObject model, GameObject bulletPrefab, GameObject flashPrefab,
        AudioClip shootingSFX, float fireRate, int maxSize, float bloom, float recoilDistance, float spawnDistance)
    {
        // Ep 2-4, 10 and Stage 2A base stats
        GameObject go = CopyModel(model);
        go.name = name;

        var spawnPoint = new GameObject("BulletSpawnPoint").transform;
        spawnPoint.SetParent(go.transform, false);
        spawnPoint.localPosition = BarrelTip(ModelBounds(go), spawnDistance);

        var gun = go.AddComponent<Gun>();
        gun.reloadTime = 1f;
        gun.fireRate = fireRate;
        gun.maxSize = maxSize;
        gun.bullet = bulletPrefab;
        gun.bulletSpawnPoint = spawnPoint;
        gun.weaponFlash = flashPrefab;
        gun.damage = 10;
        gun.bloom = bloom;
        gun.noise = 0.25f;
        gun.recoilDistance = recoilDistance;
        gun.recoilSpeed = 15f;
        gun.shootingSFX = shootingSFX;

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

    static GameObject BuildHitUI()
    {
        // Ep 8: red screen flash
        var go = new GameObject("HitUI", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = UILayer;
        Stretch((RectTransform)go.transform);

        var image = go.GetComponent<Image>();
        image.color = new Color(1f, 0f, 0f, 50f / 255f);
        image.raycastTarget = false;   // Ep 11: otherwise it blocks the Restart button
        go.AddComponent<DestroyAfterTime>().time = 0.1f;

        return SavePrefab(go, "HitUI");
    }

    static GameObject BuildEnemy(GameObject gunModel, Material enemyMat, Material hitMat, Material eyeMat,
        GameObject bulletPrefab, GameObject flashPrefab, AudioClip shootingSFX)
    {
        // Ep 5: body
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Enemy";
        go.GetComponent<Renderer>().sharedMaterial = enemyMat;

        var rb = go.AddComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        GameObject eyes = GameObject.CreatePrimitive(PrimitiveType.Cube);
        eyes.name = "Eyes";
        Object.DestroyImmediate(eyes.GetComponent<Collider>());
        eyes.transform.SetParent(go.transform, false);
        eyes.transform.localPosition = new Vector3(0f, 0.5f, 0.45f);
        eyes.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        eyes.transform.localScale = new Vector3(0.3f, 0.1f, 0.7f);
        eyes.GetComponent<Renderer>().sharedMaterial = eyeMat;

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

        // Stage 2C: state label above the head
        var label = new GameObject("StateLabel", typeof(RectTransform));
        label.transform.SetParent(go.transform, false);
        label.transform.localPosition = new Vector3(0f, 1.4f, 0f);
        var text = label.AddComponent<TextMeshPro>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = "Idle";
        text.fontSize = 2f;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(3f, 0.6f);
        enemy.stateLabel = text;

        return SavePrefab(go, "Enemy");
    }

    static GameObject BuildAttachmentPickup(AttachmentType type, Color color)
    {
        // Stage 2A: attachment item
        string name = type + "Pickup";
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.layer = IgnoreRaycastLayer;   // doesn't block the pickup ray or the enemy's vision
        go.transform.localScale = Vector3.one * 0.3f;
        go.GetComponent<BoxCollider>().isTrigger = true;
        go.GetComponent<Renderer>().sharedMaterial = LitMat(type + "Mat", color, color * 0.5f);
        go.AddComponent<AttachmentPickup>().attachmentType = type;

        return SavePrefab(go, name);
    }

    static void PlacePrefab(GameObject prefab, Transform parent, Vector3 position, float yRotation)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yRotation, 0f));
    }

    // =====================================================================
    // Level
    // =====================================================================

    static void BuildLevel(Material groundMat, Material wallMat, Material coverMat, Material ledMat)
    {
        var level = new GameObject("Level").transform;

        // Room: floor top at y = 0.5, walls 6 high
        LevelCube(level, "Floor", new Vector3(0f, 0f, 0f), new Vector3(50f, 1f, 30f), groundMat);
        LevelCube(level, "Ceiling", new Vector3(0f, 6.5f, 0f), new Vector3(50f, 1f, 30f), groundMat);
        LevelCube(level, "Wall_North", new Vector3(0f, 3.5f, 15.5f), new Vector3(52f, 6f, 1f), wallMat);
        LevelCube(level, "Wall_South", new Vector3(0f, 3.5f, -15.5f), new Vector3(52f, 6f, 1f), wallMat);
        LevelCube(level, "Wall_East", new Vector3(25.5f, 3.5f, 0f), new Vector3(1f, 6f, 30f), wallMat);
        LevelCube(level, "Wall_West", new Vector3(-25.5f, 3.5f, 0f), new Vector3(1f, 6f, 30f), wallMat);

        // Inner walls
        LevelCube(level, "InnerWall_1", new Vector3(-6f, 2f, 8f), new Vector3(1f, 3f, 14f), wallMat);
        LevelCube(level, "InnerWall_2", new Vector3(5f, 2f, -8f), new Vector3(1f, 3f, 14f), wallMat);
        LevelCube(level, "InnerWall_3", new Vector3(12f, 2f, 0f), new Vector3(8f, 3f, 1f), wallMat);

        // Cover blocks
        LevelCube(level, "Cover_1", new Vector3(-12f, 1.25f, -11f), new Vector3(2f, 1.5f, 2f), coverMat);
        LevelCube(level, "Cover_2", new Vector3(0f, 1.25f, 4f), new Vector3(3f, 1.5f, 1f), coverMat);
        LevelCube(level, "Cover_3", new Vector3(18f, 1.25f, -9f), new Vector3(2f, 1.5f, 3f), coverMat);

        // Raised platform with a ramp up to it
        LevelCube(level, "Platform", new Vector3(20f, 1.75f, 11f), new Vector3(10f, 2.5f, 8f), coverMat);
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
            LevelCube(level, "LED", pos, new Vector3(6f, 0.1f, 1f), ledMat);

            var light = new GameObject("LED Light").AddComponent<Light>();
            light.transform.SetParent(lights, false);
            light.transform.position = pos + Vector3.down * 0.5f;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.8f, 0.6f);
            light.intensity = 4f;
            light.range = 16f;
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
        look.mouseSensitivity = 50f;

        // Ep 2: camera and gun holder
        cam.GetComponent<Camera>().nearClipPlane = 0.01f;
        Transform gunHolder = cam.Find("GunHolder");
        if (gunHolder != null)
        {
            Object.DestroyImmediate(gunHolder.gameObject);
        }
        gunHolder = new GameObject("GunHolder").transform;
        gunHolder.SetParent(cam, false);
        gunHolder.localPosition = new Vector3(0.43f, -0.3f, 0.2f);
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
    }

    // =====================================================================
    // UI
    // =====================================================================

    struct UIRefs
    {
        public TextMeshProUGUI attachmentText;
        public TextMeshProUGUI historyText;
    }

    static UIRefs BuildUI(PlayerHealth playerHealth, GameObject hitUIPrefab, Sprite crosshairSprite, Sprite pixelSprite)
    {
        var canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.layer = UILayer;
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform canvas = canvasGO.transform;

        // Ep 11: crosshair
        Image crosshair = UIImage("Crosshair", canvas, Color.white, crosshairSprite);
        Place(crosshair.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(75f, 75f));

        // Ep 11: ammo text, bottom-left
        TextMeshProUGUI ammoText = UIText("AmmoText", canvas, "", 48f, TextAlignmentOptions.BottomLeft);
        Place(ammoText.rectTransform, new Vector2(0f, 0f), new Vector2(10f, 10f), new Vector2(300f, 80f));

        // Ep 11: health bar, bottom-right
        Image healthBackground = UIImage("HealthBarBackground", canvas, Color.black, pixelSprite);
        Place(healthBackground.rectTransform, new Vector2(1f, 0f), new Vector2(-20f, 20f), new Vector2(50f, 200f));
        Image healthBar = UIImage("HealthBar", healthBackground.transform, Color.green, pixelSprite);
        Place(healthBar.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(35f, 185f));
        healthBar.type = Image.Type.Filled;
        healthBar.fillMethod = Image.FillMethod.Vertical;
        healthBar.fillOrigin = (int)Image.OriginVertical.Bottom;

        // Stage 2D: kill counter, top-center
        TextMeshProUGUI killText = UIText("KillText", canvas, "Kills: 0", 32f, TextAlignmentOptions.Top);
        Place(killText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(400f, 60f));

        // Stage 2A: attachment info, top-left
        TextMeshProUGUI attachmentText = UIText("AttachmentText", canvas, "No weapon", 24f, TextAlignmentOptions.TopLeft);
        Place(attachmentText.rectTransform, new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(900f, 80f));

        // Stage 2B: command history, top-right
        TextMeshProUGUI historyText = UIText("CommandHistoryText", canvas, "Command History", 20f, TextAlignmentOptions.TopRight);
        Place(historyText.rectTransform, new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(450f, 320f));

        // Stage 2C: pause screen
        Image pauseUI = UIImage("PauseUI", canvas, new Color(0f, 0f, 0f, 0.6f), null);
        Stretch(pauseUI.rectTransform);
        TextMeshProUGUI pauseText = UIText("PauseText", pauseUI.transform, "PAUSED - press P to resume", 60f, TextAlignmentOptions.Center);
        Place(pauseText.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 120f));
        pauseUI.gameObject.SetActive(false);

        // Ep 11: death screen with Restart button
        Image deathUI = UIImage("DeathUI", canvas, new Color(0f, 0f, 0f, 0.6f), null);
        Stretch(deathUI.rectTransform);
        TextMeshProUGUI youText = UIText("YouText", deathUI.transform, "You Died", 72f, TextAlignmentOptions.Center);
        Place(youText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1000f, 120f));

        Image buttonImage = UIImage("RestartGameButton", deathUI.transform, new Color(0.15f, 0.15f, 0.15f, 0.95f), null);
        Place(buttonImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(600f, 100f));
        buttonImage.raycastTarget = true;
        var button = buttonImage.gameObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        TextMeshProUGUI buttonText = UIText("Text", buttonImage.transform, "Restart Game", 48f, TextAlignmentOptions.Center);
        Stretch(buttonText.rectTransform);
        deathUI.gameObject.SetActive(false);

        // Ep 8, 11, Stage 2D: UIManager observes the player's health
        var uiManager = canvasGO.AddComponent<UIManager>();
        uiManager.playerHealth = playerHealth;
        uiManager.hitUI = hitUIPrefab;
        uiManager.deathUI = deathUI.gameObject;
        uiManager.pauseUI = pauseUI.gameObject;
        uiManager.ammoText = ammoText;
        uiManager.killText = killText;
        uiManager.healthBar = healthBar;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.red, 0f),
                new GradientColorKey(new Color(1f, 0.55f, 0f), 0.5f),
                new GradientColorKey(Color.green, 1f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        uiManager.healthGradient = gradient;

        UnityEventTools.AddPersistentListener(button.onClick, uiManager.RestartGame);

        // The Input System needs its own UI module for the Restart button to be clickable
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        return new UIRefs { attachmentText = attachmentText, historyText = historyText };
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

    static TextMeshProUGUI UIText(string name, Transform parent, string text, float size, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.layer = UILayer;
        go.transform.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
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
