using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>Creates reusable graybox prefabs in Assets/PreFabs/GameSystems.</summary>
[InitializeOnLoad]
public static class GameSystemsInstaller
{
    const string Root = "Assets/PreFabs/GameSystems";
    const int InstallerVersion=6;
    static GameSystemsInstaller() { EditorApplication.delayCall += AutoInstall; }
    static void AutoInstall() { if (!AllPrefabsReady()||EditorPrefs.GetInt("FPSGameSystemsInstallerVersion",0)<InstallerVersion) Build(); }
    [MenuItem("Tools/Game Systems/Build Placeholder Prefabs")]
    public static void Build()
    {
        EnsureFolder("Assets/PreFabs", "GameSystems");
        EnsureFolder(Root,"Materials");
        AssetDatabase.ImportAsset("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Lit.mat",ImportAssetOptions.ForceUpdate);
        BuildShotgunAssets(); BuildPlayer(); BuildDoor(); BuildLinkedDoorway(); BuildVent(); BuildPickup("KeyPickup", PickupInteractable.Kind.Key); BuildPickup("ScrewdriverPickup", PickupInteractable.Kind.Screwdriver); BuildPickup("BatteryPickup", PickupInteractable.Kind.Battery); BuildPickup("ShotgunAmmoPickup", PickupInteractable.Kind.ShotgunAmmo); BuildCheckpoint(); BuildRoomPreview(); BuildSessionManager(); BuildEnemy(); BuildSpiderling(); BuildSpider(); BuildPhoneStalker(); BuildEncounterVolume(); BuildRoomMarker(); BuildRoomBlockout(); WriteGuide();
        AddHealthToExistingEnemy("Assets/PreFabs/Enemy.prefab"); AddHealthToExistingEnemy("Assets/PreFabs/TVHead_enemy.prefab");
        BuildSandboxScene();
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();EditorPrefs.SetInt("FPSGameSystemsInstallerVersion",InstallerVersion); Debug.Log("Game systems prefabs created in " + Root);
    }
    [MenuItem("Tools/Game Systems/Build Additional Framework Prefabs")]
    public static void BuildAdditionalFrameworkPrefabs() => GameFrameworkPrefabBuilder.BuildPrefabs();
    static bool AllPrefabsReady() { string[] names={"FPS_PlayerSystems","Door_KeyLocked","LinkedRoomDoorway","Vent_ScrewdriverRequired","KeyPickup","ScrewdriverPickup","BatteryPickup","ShotgunAmmoPickup","ShotgunShell_12Gauge","Weapon_Shotgun","Checkpoint","RoomPreview_Portal","GameSessionManager","Enemy_Graybox","Enemy_WallSpider","Enemy_Spiderling","Enemy_RotaryStalker","EncounterVolume","RoomMarker","RoomBlockout_10x10"}; foreach(var n in names)if(!AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/"+n+".prefab"))return false;return true; }
    static void EnsureFolder(string parent, string name) { if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name); }
    static void Save(GameObject go, string name) { PrefabUtility.SaveAsPrefabAsset(go, Root + "/" + name + ".prefab"); Object.DestroyImmediate(go); }
    static GameObject Cube(string name, Vector3 scale, Color color)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=MaterialAsset(name,color); return go;
    }
    static Material MaterialAsset(string name,Color color){var safe=name.Replace("/","_").Replace(" ","_");var path=Root+"/Materials/"+safe+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}mat.color=color;EditorUtility.SetDirty(mat);return mat;}
    static void BuildPlayer()
    {
        var root=GameObject.CreatePrimitive(PrimitiveType.Capsule); root.name="FPS_PlayerSystems"; root.tag="Player"; root.transform.position=Vector3.zero;
        Object.DestroyImmediate(root.GetComponent<CapsuleCollider>()); root.GetComponent<Renderer>().enabled=false; var cc=root.AddComponent<CharacterController>(); cc.height=1.8f; cc.radius=.35f; cc.center=Vector3.up*.9f;
        root.AddComponent<PlayerHealth>(); root.AddComponent<GameInventory>(); root.AddComponent<FlashlightSystem>(); root.AddComponent<WeaponSystem>(); root.AddComponent<PlayerInteractor>();
        var cam=new GameObject("PlayerCamera"); cam.tag="MainCamera"; cam.transform.SetParent(root.transform,false); cam.transform.localPosition=new Vector3(0,1.55f,0); var camera=cam.AddComponent<Camera>(); camera.fieldOfView=60; cam.AddComponent<AudioListener>();
        var lightGo=new GameObject("Flashlight"); lightGo.transform.SetParent(cam.transform,false); lightGo.transform.localPosition=new Vector3(.25f,-.2f,.35f); var light=lightGo.AddComponent<Light>(); light.type=LightType.Spot; light.range=18; light.intensity=3; light.enabled=false;
        var gun=Cube("Placeholder_Pistol",new Vector3(.16f,.16f,.55f),new Color(.12f,.13f,.15f)); gun.transform.SetParent(cam.transform,false); gun.transform.localPosition=new Vector3(.25f,-.2f,.55f);
        var muzzlePoint=new GameObject("MuzzlePoint").transform;muzzlePoint.SetParent(cam.transform,false);muzzlePoint.localPosition=new Vector3(.25f,-.2f,.88f);
        var muzzleFlashObject=new GameObject("MuzzleFlash");muzzleFlashObject.transform.SetParent(cam.transform,false);muzzleFlashObject.transform.localPosition=muzzlePoint.localPosition;var muzzleLight=muzzleFlashObject.AddComponent<Light>();muzzleLight.type=LightType.Point;muzzleLight.range=2.5f;muzzleLight.intensity=4;muzzleLight.enabled=false;
        var shotgunPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Weapon_Shotgun.prefab");
        if(shotgunPrefab){var shotgun=(GameObject)PrefabUtility.InstantiatePrefab(shotgunPrefab);shotgun.transform.SetParent(cam.transform,false);shotgun.transform.localPosition=new Vector3(.24f,-.22f,.56f);shotgun.transform.localRotation=Quaternion.identity;shotgun.SetActive(false);}
        var weaponSo=new SerializedObject(root.GetComponent<WeaponSystem>());weaponSo.FindProperty("pistolMuzzle").objectReferenceValue=muzzlePoint;weaponSo.FindProperty("muzzleFlash").objectReferenceValue=muzzleLight;weaponSo.FindProperty("pistolVisual").objectReferenceValue=gun.transform;weaponSo.ApplyModifiedPropertiesWithoutUndo();
        var canvasGo=new GameObject("HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)); var canvas=canvasGo.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvasGo.transform.SetParent(root.transform,false);
        var promptGo=new GameObject("InteractionPrompt",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text)); promptGo.transform.SetParent(canvasGo.transform,false); var rt=promptGo.GetComponent<RectTransform>(); rt.anchorMin=new Vector2(.2f,.12f); rt.anchorMax=new Vector2(.8f,.22f); rt.offsetMin=rt.offsetMax=Vector2.zero; var text=promptGo.GetComponent<Text>(); text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if(!text.font)text.font=Resources.GetBuiltinResource<Font>("Arial.ttf"); text.fontSize=24; text.alignment=TextAnchor.MiddleCenter; text.color=Color.white;
        var interactor=root.GetComponent<PlayerInteractor>(); var so=new SerializedObject(interactor); so.FindProperty("viewCamera").objectReferenceValue=camera; so.FindProperty("promptText").objectReferenceValue=text; so.ApplyModifiedPropertiesWithoutUndo(); var motor=root.AddComponent<SimpleFpsMotor>(); var mso=new SerializedObject(motor); mso.FindProperty("cameraPivot").objectReferenceValue=cam.transform; mso.ApplyModifiedPropertiesWithoutUndo();
        Save(root,"FPS_PlayerSystems");
    }
    static void BuildShotgunAssets()
    {
        var shell=new GameObject("ShotgunShell_12Gauge");
        var tube=GameObject.CreatePrimitive(PrimitiveType.Cylinder);tube.name="Red Paper Hull";tube.transform.SetParent(shell.transform,false);tube.transform.localScale=new Vector3(.035f,.09f,.035f);tube.GetComponent<Renderer>().sharedMaterial=MaterialAsset("ShotgunShell_Hull",new Color(.48f,.075f,.035f));Object.DestroyImmediate(tube.GetComponent<Collider>());
        var baseCap=GameObject.CreatePrimitive(PrimitiveType.Cylinder);baseCap.name="Brass Base";baseCap.transform.SetParent(shell.transform,false);baseCap.transform.localPosition=Vector3.down*.085f;baseCap.transform.localScale=new Vector3(.036f,.012f,.036f);baseCap.GetComponent<Renderer>().sharedMaterial=MaterialAsset("ShotgunShell_Brass",new Color(.78f,.52f,.16f));Object.DestroyImmediate(baseCap.GetComponent<Collider>());
        var shellCollider=shell.AddComponent<CapsuleCollider>();shellCollider.direction=1;shellCollider.radius=.035f;shellCollider.height=.19f;shell.AddComponent<Rigidbody>().mass=.025f;Save(shell,"ShotgunShell_12Gauge");

        var weapon=new GameObject("Weapon_Shotgun");var offset=new GameObject("ModelOffset").transform;offset.SetParent(weapon.transform,false);offset.localRotation=Quaternion.Euler(0,270,0);offset.localScale=Vector3.one*7.47f;
        var shotgunAsset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/shotgun.fbx");
        Renderer identifiedScreen=null;
        if(shotgunAsset)
        {
            var model=(GameObject)PrefabUtility.InstantiatePrefab(shotgunAsset);model.name="shotgun.fbx (model)";model.transform.SetParent(offset,false);
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))foreach(var material in renderer.sharedMaterials)
            {
                if(!material)continue;Debug.Log("Shotgun import material: "+material.name);
                if(!identifiedScreen&&material.name.ToLowerInvariant().Contains("screen"))identifiedScreen=renderer;
            }
            if(!identifiedScreen)Debug.LogWarning("No imported shotgun material named with 'screen' was found. Check the FBX material assignment before relying on the in-model ammo display.");
        }
        else Debug.LogWarning("Assets/Models/shotgun.fbx was not found. Weapon_Shotgun will contain anchors only.");
        var muzzle=new GameObject("ShotgunMuzzlePoint").transform;muzzle.SetParent(weapon.transform,false);muzzle.localPosition=new Vector3(0,0,.85f);
        var eject=new GameObject("ShellEjectPoint").transform;eject.SetParent(weapon.transform,false);eject.localPosition=new Vector3(.18f,-.02f,.12f);eject.localRotation=Quaternion.Euler(0,0,-20);
        var screen=weapon.AddComponent<ShotgunAmmoScreen>();if(identifiedScreen){var screenSo=new SerializedObject(screen);screenSo.FindProperty("screenRenderer").objectReferenceValue=identifiedScreen;screenSo.ApplyModifiedPropertiesWithoutUndo();}var view=weapon.AddComponent<ShotgunWeaponView>();
        var viewSo=new SerializedObject(view);viewSo.FindProperty("muzzlePoint").objectReferenceValue=muzzle;viewSo.FindProperty("shellEjectPoint").objectReferenceValue=eject;viewSo.FindProperty("shellPrefab").objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/ShotgunShell_12Gauge.prefab");viewSo.FindProperty("ammoScreen").objectReferenceValue=screen;viewSo.ApplyModifiedPropertiesWithoutUndo();Save(weapon,"Weapon_Shotgun");
        Debug.Log("Shotgun prefab built from Assets/Models/shotgun.fbx. Tune its ModelOffset, muzzle, shell eject and screen UV rectangle in the prefab Inspector.");
    }
    static void BuildDoor()
    {
        var root=new GameObject("Door_KeyLocked"); var hinge=new GameObject("Hinge").transform; hinge.SetParent(root.transform,false); var slab=Cube("DoorPlaceholder",new Vector3(1.2f,2.2f,.12f),new Color(.38f,.23f,.12f)); slab.transform.SetParent(hinge,false); slab.transform.localPosition=new Vector3(.6f,1.1f,0);
        var box=hinge.gameObject.AddComponent<BoxCollider>(); box.size=new Vector3(1.3f,2.3f,.2f); box.center=new Vector3(.6f,1.1f,0); var door=root.AddComponent<DoorInteractable>(); var so=new SerializedObject(door); so.FindProperty("hinge").objectReferenceValue=hinge; so.ApplyModifiedPropertiesWithoutUndo(); Save(root,"Door_KeyLocked");
    }
    static void BuildLinkedDoorway()
    {
        var root=new GameObject("LinkedRoomDoorway");var trigger=root.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.center=new Vector3(0,1.25f,0);trigger.size=new Vector3(1.45f,2.5f,1.1f);
        var left=Cube("Frame_Left",new Vector3(.18f,2.7f,.3f),new Color(.16f,.18f,.19f));left.transform.SetParent(root.transform,false);left.transform.localPosition=new Vector3(-.8f,1.35f,0);
        var right=Cube("Frame_Right",new Vector3(.18f,2.7f,.3f),new Color(.16f,.18f,.19f));right.transform.SetParent(root.transform,false);right.transform.localPosition=new Vector3(.8f,1.35f,0);
        var header=Cube("Frame_Header",new Vector3(1.8f,.2f,.3f),new Color(.16f,.18f,.19f));header.transform.SetParent(root.transform,false);header.transform.localPosition=new Vector3(0,2.7f,0);
        var hinge=new GameObject("Hinge").transform;hinge.SetParent(root.transform,false);hinge.localPosition=new Vector3(-.65f,0,0);
        var panel=Cube("Door",new Vector3(1.3f,2.35f,.12f),new Color(.31f,.25f,.18f));panel.transform.SetParent(hinge,false);panel.transform.localPosition=new Vector3(.65f,1.2f,0);
        panel.AddComponent<BoxCollider>();var screen=GameObject.CreatePrimitive(PrimitiveType.Quad);screen.name="PreviewScreen";screen.transform.SetParent(panel.transform,false);screen.transform.localPosition=new Vector3(0,0,-.065f);screen.transform.localRotation=Quaternion.Euler(0,180,0);screen.transform.localScale=new Vector3(1.25f,2.25f,1);
        var anchor=new GameObject("ArrivalAndViewAnchor").transform;anchor.SetParent(root.transform,false);anchor.localPosition=new Vector3(0,0,-1.25f);
        var cameraGo=new GameObject("PortalCamera");cameraGo.transform.SetParent(root.transform,false);cameraGo.transform.localPosition=new Vector3(0,1.3f,-4);var camera=cameraGo.AddComponent<Camera>();camera.nearClipPlane=.05f;camera.farClipPlane=100;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.02f,.025f,.03f);
        var preview=root.AddComponent<RoomPreviewSurface>();var pso=new SerializedObject(preview);pso.FindProperty("previewCamera").objectReferenceValue=camera;pso.FindProperty("screen").objectReferenceValue=screen.GetComponent<Renderer>();pso.FindProperty("sourcePortal").objectReferenceValue=root.transform;pso.ApplyModifiedPropertiesWithoutUndo();
        var doorway=root.AddComponent<LinkedRoomDoorway>();var dso=new SerializedObject(doorway);dso.FindProperty("arrivalAnchor").objectReferenceValue=anchor;dso.FindProperty("hinge").objectReferenceValue=hinge;dso.FindProperty("previewSurface").objectReferenceValue=preview;dso.FindProperty("previewRenderer").objectReferenceValue=screen.GetComponent<Renderer>();dso.FindProperty("requiresKey").boolValue=false;dso.ApplyModifiedPropertiesWithoutUndo();Save(root,"LinkedRoomDoorway");
    }
    static void BuildVent()
    {
        var root=Cube("Vent_ScrewdriverRequired",new Vector3(1.2f,.12f,.8f),new Color(.32f,.36f,.38f)); root.transform.position=Vector3.zero; var vent=root.AddComponent<VentInteractable>(); var cover=Cube("VentCover",new Vector3(1.15f,.08f,.75f),new Color(.55f,.57f,.58f)); cover.transform.SetParent(root.transform,false); cover.transform.localPosition=Vector3.up*.1f; var so=new SerializedObject(vent); so.FindProperty("cover").objectReferenceValue=cover.transform; so.ApplyModifiedPropertiesWithoutUndo(); Save(root,"Vent_ScrewdriverRequired");
    }
    static void BuildPickup(string name, PickupInteractable.Kind kind)
    {
        Color c=kind==PickupInteractable.Kind.Key?new Color(1f,.75f,.1f):kind==PickupInteractable.Kind.Battery?new Color(.2f,.85f,.35f):new Color(.7f,.7f,.75f);
        var root=GameObject.CreatePrimitive(kind==PickupInteractable.Kind.Key?PrimitiveType.Capsule:PrimitiveType.Cube); root.name=name; root.transform.localScale=Vector3.one*.25f; root.GetComponent<Renderer>().sharedMaterial=MaterialAsset(name,c);
        if(kind==PickupInteractable.Kind.Battery)
        {
            root.transform.localScale=new Vector3(.34f,.48f,.22f);root.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Battery_Casing",new Color(.12f,.22f,.19f));
            var cap=Cube("Battery_Top",new Vector3(.27f,.08f,.19f),new Color(.76f,.69f,.43f));cap.transform.SetParent(root.transform,false);cap.transform.localPosition=Vector3.up*.28f;
            var label=Cube("Battery_Label",new Vector3(.20f,.12f,.015f),new Color(.84f,.73f,.39f));label.transform.SetParent(root.transform,false);label.transform.localPosition=new Vector3(0,0,-.115f);
        }
        if(kind==PickupInteractable.Kind.ShotgunAmmo)
        {
            root.transform.localScale=new Vector3(.36f,.2f,.24f);root.GetComponent<Renderer>().sharedMaterial=MaterialAsset("ShotgunAmmo_Carton",new Color(.3f,.16f,.11f));
            var shellPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/ShotgunShell_12Gauge.prefab");
            for(int i=0;i<3;i++)
            {
                var shell=shellPrefab?(GameObject)PrefabUtility.InstantiatePrefab(shellPrefab):GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shell.name="Visible Spare Shell";shell.transform.SetParent(root.transform,false);shell.transform.localPosition=new Vector3((i-1)*.12f,.18f,0);shell.transform.localRotation=Quaternion.Euler(0,0,90);shell.transform.localScale=Vector3.one*.55f;
                var rb=shell.GetComponent<Rigidbody>();if(rb)Object.DestroyImmediate(rb);var col=shell.GetComponent<Collider>();if(col)Object.DestroyImmediate(col);
            }
        }
        var pickup=root.AddComponent<PickupInteractable>(); var so=new SerializedObject(pickup); so.FindProperty("kind").enumValueIndex=(int)kind; so.ApplyModifiedPropertiesWithoutUndo(); Save(root,name);
    }
    static void BuildCheckpoint() { var root=new GameObject("Checkpoint_Trigger"); var col=root.AddComponent<BoxCollider>(); col.isTrigger=true; col.size=new Vector3(2,2,2); root.AddComponent<CheckpointSystem>(); Save(root,"Checkpoint"); }
    static void BuildRoomPreview()
    {
        var root=new GameObject("RoomPreview_Portal"); var screen=GameObject.CreatePrimitive(PrimitiveType.Quad); screen.name="PreviewScreen"; screen.transform.SetParent(root.transform,false); screen.transform.localPosition=new Vector3(0,1.5f,0); screen.transform.localRotation=Quaternion.Euler(0,180,0); screen.transform.localScale=new Vector3(2,3,1);
        var anchor=new GameObject("DestinationViewAnchor").transform; anchor.SetParent(root.transform,false); anchor.localPosition=new Vector3(0,1.5f,2);
        var camGo=new GameObject("AdjacentRoomCamera"); camGo.transform.SetParent(root.transform,false); camGo.transform.localPosition=new Vector3(0,1.5f,-4); var cam=camGo.AddComponent<Camera>(); cam.enabled=true; cam.nearClipPlane=.05f; cam.farClipPlane=100; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.03f,.035f,.04f);
        var preview=root.AddComponent<RoomPreviewSurface>(); var so=new SerializedObject(preview); so.FindProperty("previewCamera").objectReferenceValue=cam; so.FindProperty("screen").objectReferenceValue=screen.GetComponent<Renderer>(); so.FindProperty("sourcePortal").objectReferenceValue=root.transform; so.FindProperty("destinationView").objectReferenceValue=anchor; so.ApplyModifiedPropertiesWithoutUndo(); Save(root,"RoomPreview_Portal");
    }
    static void BuildSessionManager() { var root=new GameObject("GameSessionManager"); root.AddComponent<GameSessionManager>();root.AddComponent<EnemyPopulationSettings>(); Save(root,"GameSessionManager"); }
    static void BuildEnemy()
    {
        var root=GameObject.CreatePrimitive(PrimitiveType.Capsule); root.name="Enemy_Graybox"; root.transform.localScale=new Vector3(.8f,1.8f,.8f); root.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Enemy_Graybox",new Color(.7f,.15f,.12f)); var health=root.AddComponent<EnemyHealth>();
        var battery=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/BatteryPickup.prefab"); var so=new SerializedObject(health); so.FindProperty("batteryPickupPrefab").objectReferenceValue=battery; so.ApplyModifiedPropertiesWithoutUndo(); Save(root,"Enemy_Graybox");
    }
    static void AddHealthToExistingEnemy(string path)
    {
        if(AssetDatabase.LoadAssetAtPath<GameObject>(path)==null) return;
        var root=PrefabUtility.LoadPrefabContents(path);
        try { if(!root.GetComponent<EnemyHealth>()) { var health=root.AddComponent<EnemyHealth>(); var battery=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/BatteryPickup.prefab"); var so=new SerializedObject(health); so.FindProperty("batteryPickupPrefab").objectReferenceValue=battery; so.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.SaveAsPrefabAsset(root,path); } }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    static void BuildSpider()
    {
        var root=new GameObject("Enemy_WallSpider"); root.transform.localScale=Vector3.one*.5f;
        var body=GameObject.CreatePrimitive(PrimitiveType.Sphere);body.name="Enamel Abdomen";body.transform.SetParent(root.transform,false);body.transform.localPosition=new Vector3(0,.2f,-.12f);body.transform.localScale=new Vector3(.9f,.42f,.95f);body.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Spider_Enamel",new Color(.19f,.22f,.24f));Object.DestroyImmediate(body.GetComponent<Collider>());
        var head=GameObject.CreatePrimitive(PrimitiveType.Sphere);head.name="Brass Head";head.transform.SetParent(root.transform,false);head.transform.localPosition=new Vector3(0,.22f,.28f);head.transform.localScale=new Vector3(.58f,.38f,.55f);head.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Spider_Brass",new Color(.63f,.39f,.16f));Object.DestroyImmediate(head.GetComponent<Collider>());
        var eyes=MaterialAsset("Spider_Eyes",new Color(.95f,.17f,.035f));
        for(int i=0;i<8;i++){float side=i%2==0?-1:1;int pair=i/2;var leg=GameObject.CreatePrimitive(PrimitiveType.Cylinder);leg.name="Leg_"+(i+1);leg.transform.SetParent(root.transform,false);leg.transform.localScale=new Vector3(.055f,.34f,.055f);leg.transform.localPosition=new Vector3(side*(.3f+pair*.08f),.13f,.18f-(pair*.22f));leg.transform.localRotation=Quaternion.Euler(0,0,side*(25+pair*12));leg.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Spider_Leg",new Color(.28f,.3f,.29f));Object.DestroyImmediate(leg.GetComponent<Collider>());}
        for(int i=0;i<4;i++){var eye=GameObject.CreatePrimitive(PrimitiveType.Sphere);eye.name="Optic";eye.transform.SetParent(root.transform,false);eye.transform.localPosition=new Vector3((i-1.5f)*.105f,.28f,.53f);eye.transform.localScale=Vector3.one*.075f;eye.GetComponent<Renderer>().sharedMaterial=eyes;Object.DestroyImmediate(eye.GetComponent<Collider>());}
        var col=root.AddComponent<SphereCollider>();col.radius=.48f;col.center=new Vector3(0,.2f,0);ConfigureEnemyHealth(root.AddComponent<EnemyHealth>(),25,.15f);root.AddComponent<WallSpider>();
        Save(root,"Enemy_WallSpider");
        var path=Root+"/Enemy_WallSpider.prefab";var contents=PrefabUtility.LoadPrefabContents(path);try{var s=contents.GetComponent<WallSpider>();var so=new SerializedObject(s);so.FindProperty("spiderlingPrefab").objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Enemy_Spiderling.prefab");so.FindProperty("broodSize").intValue=4;so.FindProperty("maximumBroods").intValue=1;so.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(contents,path);}finally{PrefabUtility.UnloadPrefabContents(contents);}
    }
    static void BuildSpiderling()
    {
        var root=new GameObject("Enemy_Spiderling");var body=GameObject.CreatePrimitive(PrimitiveType.Sphere);body.name="Small Enamel Carapace";body.transform.SetParent(root.transform,false);body.transform.localPosition=Vector3.up*.08f;body.transform.localScale=new Vector3(.34f,.2f,.42f);body.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Spiderling_Enamel",new Color(.24f,.26f,.28f));Object.DestroyImmediate(body.GetComponent<Collider>());
        for(int i=0;i<6;i++){float side=i%2==0?-1:1;int pair=i/2;var leg=GameObject.CreatePrimitive(PrimitiveType.Cylinder);leg.name="Leg_"+(i+1);leg.transform.SetParent(root.transform,false);leg.transform.localScale=new Vector3(.025f,.18f,.025f);leg.transform.localPosition=new Vector3(side*(.12f+pair*.04f),.05f,.12f-pair*.12f);leg.transform.localRotation=Quaternion.Euler(0,0,side*30);leg.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Spiderling_Leg",new Color(.3f,.31f,.3f));Object.DestroyImmediate(leg.GetComponent<Collider>());}
        var collider=root.AddComponent<SphereCollider>();collider.radius=.25f;collider.center=Vector3.up*.08f;ConfigureEnemyHealth(root.AddComponent<EnemyHealth>(),10,0);var spider=root.AddComponent<WallSpider>();var so=new SerializedObject(spider);so.FindProperty("broodSize").intValue=0;so.FindProperty("maximumBroods").intValue=0;so.FindProperty("attackDamage").intValue=15;so.ApplyModifiedPropertiesWithoutUndo();Save(root,"Enemy_Spiderling");
    }
    static void BuildPhoneStalker()
    {
        var root=new GameObject("Enemy_RotaryStalker");var controller=root.AddComponent<CharacterController>();controller.height=1.8f;controller.radius=.31f;controller.center=Vector3.up*.9f;
        var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);body.name="Humanoid Body";body.transform.SetParent(root.transform,false);body.transform.localPosition=Vector3.up*.9f;body.transform.localScale=new Vector3(.62f,.9f,.62f);body.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Rotary_Enamel",new Color(.38f,.34f,.26f));Object.DestroyImmediate(body.GetComponent<Collider>());
        var torso=root.transform;var phone=Cube("Rotary_PhoneHead",new Vector3(.52f,.34f,.24f),new Color(.18f,.15f,.12f));phone.transform.SetParent(torso,false);phone.transform.localPosition=new Vector3(0,1.52f,0);
        var receiver=Cube("Handset",new Vector3(.72f,.085f,.12f),new Color(.09f,.08f,.07f));receiver.transform.SetParent(phone.transform,false);receiver.transform.localPosition=new Vector3(0,.23f,0);
        for(int side=-1;side<=1;side+=2){var ear=GameObject.CreatePrimitive(PrimitiveType.Cylinder);ear.name=side<0?"Handset_LeftCup":"Handset_RightCup";ear.transform.SetParent(receiver.transform,false);ear.transform.localPosition=new Vector3(side*.34f,0,0);ear.transform.localRotation=Quaternion.Euler(0,0,90);ear.transform.localScale=new Vector3(.12f,.07f,.12f);ear.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Phone_Handset",new Color(.09f,.08f,.07f));Object.DestroyImmediate(ear.GetComponent<Collider>());}
        var dial=GameObject.CreatePrimitive(PrimitiveType.Cylinder);dial.name="Brass Rotary Dial";dial.transform.SetParent(phone.transform,false);dial.transform.localPosition=new Vector3(0,0,.14f);dial.transform.localRotation=Quaternion.Euler(90,0,0);dial.transform.localScale=new Vector3(.19f,.025f,.19f);dial.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Phone_Dial",new Color(.73f,.52f,.24f));Object.DestroyImmediate(dial.GetComponent<Collider>());
        var dialCenter=GameObject.CreatePrimitive(PrimitiveType.Cylinder);dialCenter.name="Dial Center";dialCenter.transform.SetParent(phone.transform,false);dialCenter.transform.localPosition=new Vector3(0,0,.18f);dialCenter.transform.localRotation=Quaternion.Euler(90,0,0);dialCenter.transform.localScale=new Vector3(.065f,.012f,.065f);dialCenter.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Phone_DialCenter",new Color(.16f,.12f,.08f));Object.DestroyImmediate(dialCenter.GetComponent<Collider>());
        for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;var hole=GameObject.CreatePrimitive(PrimitiveType.Sphere);hole.name="Dial finger hole";hole.transform.SetParent(phone.transform,false);hole.transform.localPosition=new Vector3(Mathf.Sin(angle)*.13f,-Mathf.Cos(angle)*.13f,.17f);hole.transform.localScale=Vector3.one*.024f;hole.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Phone_DialHole",new Color(.12f,.1f,.08f));Object.DestroyImmediate(hole.GetComponent<Collider>());}
        var left=CreateFist(root.transform,"LeftFist",-.33f);var right=CreateFist(root.transform,"RightFist",.33f);
        var leftShoulder=new GameObject("LeftShoulder").transform;leftShoulder.SetParent(root.transform,false);leftShoulder.localPosition=new Vector3(-.35f,1.25f,0);
        var rightShoulder=new GameObject("RightShoulder").transform;rightShoulder.SetParent(root.transform,false);rightShoulder.localPosition=new Vector3(.35f,1.25f,0);
        var lineMat=MaterialAsset("Rotary_Cord",new Color(.12f,.095f,.07f));var ll=CreateArmLine(root.transform,"ElasticCord_Left",lineMat);var rl=CreateArmLine(root.transform,"ElasticCord_Right",lineMat);
        ConfigureEnemyHealth(root.AddComponent<EnemyHealth>(),50,.25f);var ai=root.AddComponent<RotaryStalker>();var so=new SerializedObject(ai);so.FindProperty("leftShoulder").objectReferenceValue=leftShoulder;so.FindProperty("rightShoulder").objectReferenceValue=rightShoulder;so.FindProperty("leftFist").objectReferenceValue=left;so.FindProperty("rightFist").objectReferenceValue=right;so.FindProperty("leftArm").objectReferenceValue=ll;so.FindProperty("rightArm").objectReferenceValue=rl;so.ApplyModifiedPropertiesWithoutUndo();
        Save(root,"Enemy_RotaryStalker");
    }
    static Transform CreateFist(Transform parent,string name,float x){var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=new Vector3(x,1.22f,.3f);g.transform.localScale=Vector3.one*.2f;g.GetComponent<Renderer>().sharedMaterial=MaterialAsset("Rotary_Fist",new Color(.75f,.43f,.16f));Object.DestroyImmediate(g.GetComponent<Collider>());g.SetActive(false);return g.transform;}
    static LineRenderer CreateArmLine(Transform parent,string name,Material material){var go=new GameObject(name);go.transform.SetParent(parent,false);var lr=go.AddComponent<LineRenderer>();lr.positionCount=2;lr.useWorldSpace=true;lr.startWidth=.075f;lr.endWidth=.04f;lr.sharedMaterial=material;lr.numCapVertices=4;return lr;}
    static void ConfigureEnemyHealth(EnemyHealth health,int maxHealth,float dropChance){var so=new SerializedObject(health);so.FindProperty("maxHealth").intValue=maxHealth;so.FindProperty("batteryDropChance").floatValue=dropChance;so.FindProperty("batteryPickupPrefab").objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/BatteryPickup.prefab");so.ApplyModifiedPropertiesWithoutUndo();}
    static void BuildEncounterVolume(){var root=new GameObject("EncounterVolume");var col=root.AddComponent<BoxCollider>();col.isTrigger=true;col.size=new Vector3(8,3,8);var spawn=root.AddComponent<EnemySpawnDirector>();var so=new SerializedObject(spawn);so.FindProperty("enemyPrefabs").arraySize=3;so.FindProperty("enemyPrefabs").GetArrayElementAtIndex(0).objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Enemy_WallSpider.prefab");so.FindProperty("enemyPrefabs").GetArrayElementAtIndex(1).objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Enemy_Spiderling.prefab");so.FindProperty("enemyPrefabs").GetArrayElementAtIndex(2).objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Enemy_RotaryStalker.prefab");so.FindProperty("maximumAliveHere").intValue=6;so.ApplyModifiedPropertiesWithoutUndo();Save(root,"EncounterVolume");}
    static void BuildRoomMarker(){var root=new GameObject("RoomMarker");root.AddComponent<RoomDesignerMarker>();Save(root,"RoomMarker");}
    static void BuildRoomBlockout()
    {
        var root=new GameObject("RoomBlockout_10x10");
        AddRoomPart(root.transform,"Floor",new Vector3(0,-.1f,0),new Vector3(10,.2f,10),new Color(.25f,.27f,.28f));
        AddRoomPart(root.transform,"Wall_Back",new Vector3(0,1.5f,5),new Vector3(10,3,.2f),new Color(.55f,.48f,.36f));
        AddRoomPart(root.transform,"Wall_Left",new Vector3(-5,1.5f,0),new Vector3(.2f,3,10),new Color(.57f,.50f,.38f));
        AddRoomPart(root.transform,"Wall_Right",new Vector3(5,1.5f,0),new Vector3(.2f,3,10),new Color(.57f,.50f,.38f));
        AddRoomPart(root.transform,"Entry_Left",new Vector3(-3.15f,1.5f,-5),new Vector3(3.7f,3,.2f),new Color(.57f,.50f,.38f));
        AddRoomPart(root.transform,"Entry_Right",new Vector3(3.15f,1.5f,-5),new Vector3(3.7f,3,.2f),new Color(.57f,.50f,.38f));
        AddRoomPart(root.transform,"Entry_Header",new Vector3(0,2.8f,-5),new Vector3(2.6f,.4f,.2f),new Color(.57f,.50f,.38f));
        root.AddComponent<RoomDesignerMarker>();Save(root,"RoomBlockout_10x10");
    }
    static void AddRoomPart(Transform parent,string name,Vector3 pos,Vector3 size,Color color){var part=Cube(name,size,color);part.transform.SetParent(parent,false);part.transform.localPosition=pos;}
    static void WriteGuide()
    {
        File.WriteAllText(Root+"/README.txt", "FPS GAME SYSTEMS PLACEHOLDERS\n\nGenerated prefabs are graybox building blocks. GameSystemsSandbox_Linked.unity demonstrates linked doorways; the earlier GameSystemsSandbox.unity is preserved.\n\nUse FPS_PlayerSystems for the included FPS controls, crouch, flashlight, hitscan pistol, health and inventory. Add GameSessionManager once to each playable scene. Escape opens a unified overlay; Tab opens inventory.\n\nLEVEL BUILDING: Use Tools > Level Design > Create Encounter Volume to place a player-triggered enemy group. Adjust its trigger size, prefabs, initial count, local cap and radius in the Inspector. A scene-wide EnemyPopulationSettings component on GameSessionManager limits active enemies (default 12). Spider broods respect the same global and encounter caps. Use Tools > Level Design > Create 10x10 Graybox Room for a shell with a doorway and editable collision, or Create Room Marker for named room bounds; Validate Selected Scene reports unlinked doors and non-trigger encounter colliders. Select two LinkedRoomDoorway objects and use Auto Align Selected Door Pair to connect them and generate matched arrival anchors; then adjust anchors if your room geometry needs a different exit position.\n\nEnemy_WallSpider is a surface-crawling placeholder with a capped brood and camera-face attack. Enemy_RotaryStalker is a humanoid phone enemy with elastic, telegraphed arm strikes. Swap meshes/materials and tune behaviors in the Inspector. These are prototype AI and need play-mode balancing.\n\nFor connected rooms, pair LinkedRoomDoorway prefabs; set keys, door motion and room preview options in the Inspector. Vent covers open and disable collisions. KeyPickup grants RoomKey; ScrewdriverPickup enables vents. BatteryPickup recharges flashlight. Checkpoints save when triggered.");
        File.AppendAllText(Root+"/README.txt", "\n\nSHOTGUN: Weapon_Shotgun is included in FPS_PlayerSystems. Select with the configured Weapon2 key (default 2); Weapon1 (default 1) selects the pistol. R reloads. The shotgun uses six hitscan pellets, two tube-loaded shells, and a separate 24-shell reserve. ShotgunAmmoPickup adds eight shells. The ammo digits are drawn across the full UV area of the dedicated `screen` material. Adjust ModelOffset, muzzle point and shell eject point to fit the imported model in the first-person view. Weapons use their assigned materials and normal world-depth testing; close wall clipping can occur.");
    }
    static void BuildSandboxScene()
    {
        const string scenePath="Assets/Scenes/GameSystemsSandbox_Linked.unity";
        if(File.Exists(scenePath)) return;
        var original=SceneManager.GetActiveScene(); var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive); SceneManager.SetActiveScene(scene);
        var playerPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/FPS_PlayerSystems.prefab");
        var player=(GameObject)PrefabUtility.InstantiatePrefab(playerPrefab); player.name="Player"; player.transform.position=new Vector3(0,0,-2);
        var manager=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/GameSessionManager.prefab"); PrefabUtility.InstantiatePrefab(manager);
        var dir=new GameObject("Directional Light"); var dl=dir.AddComponent<Light>(); dl.type=LightType.Directional; dl.intensity=1.1f; dir.transform.rotation=Quaternion.Euler(45,-25,0);
        MakeBox("Room1_Floor",new Vector3(0,-.25f,0),new Vector3(10,.5f,10),new Color(.25f,.27f,.29f));
        MakeBox("Room2_Floor",new Vector3(0,-.25f,13),new Vector3(10,.5f,10),new Color(.28f,.23f,.2f));
        MakeEntryWall(5.4f);
        MakeEntryWall(8.2f);
        MakeBox("Room2_BackWall",new Vector3(0,2.2f,18.1f),new Vector3(10,4.4f,.4f),new Color(.24f,.25f,.27f));
        MakeBox("Room2_LeftWall",new Vector3(-5,2.2f,13),new Vector3(.4f,4.4f,10),new Color(.24f,.25f,.27f));
        MakeBox("Room2_RightWall",new Vector3(5,2.2f,13),new Vector3(.4f,4.4f,10),new Color(.24f,.25f,.27f));
        Spawn("KeyPickup",new Vector3(1,1,-1));
        Spawn("ScrewdriverPickup",new Vector3(-2,1,-1)); var vent=Spawn("Vent_ScrewdriverRequired",new Vector3(2,1.2f,1)); vent.transform.rotation=Quaternion.Euler(90,0,0); Spawn("BatteryPickup",new Vector3(2,.5f,12));
        var doorwayA=Spawn("LinkedRoomDoorway",new Vector3(0,0,5.4f));var doorwayB=Spawn("LinkedRoomDoorway",new Vector3(0,0,8.2f));doorwayB.transform.rotation=Quaternion.Euler(0,180,0);
        var a=doorwayA.GetComponent<LinkedRoomDoorway>();var b=doorwayB.GetComponent<LinkedRoomDoorway>();var aso=new SerializedObject(a);aso.FindProperty("linkedDoorway").objectReferenceValue=b;aso.FindProperty("requiresKey").boolValue=true;aso.FindProperty("requiredKeyId").stringValue="RoomKey";aso.ApplyModifiedPropertiesWithoutUndo();var bso=new SerializedObject(b);bso.FindProperty("linkedDoorway").objectReferenceValue=a;bso.FindProperty("startOpen").boolValue=true;bso.ApplyModifiedPropertiesWithoutUndo();
        var arrivalA=doorwayA.transform.Find("ArrivalAndViewAnchor");arrivalA.position=new Vector3(0,0,5.4f);arrivalA.rotation=Quaternion.identity;var arrivalB=doorwayB.transform.Find("ArrivalAndViewAnchor");arrivalB.position=new Vector3(0,0,8.2f);arrivalB.rotation=Quaternion.Euler(0,180,0);
        Spawn("Checkpoint",new Vector3(0,1,9.5f));
        Spawn("Enemy_Graybox",new Vector3(2,0,13));
        EditorSceneManager.SaveScene(scene,scenePath); EditorSceneManager.CloseScene(scene,true); if(original.IsValid())SceneManager.SetActiveScene(original); AssetDatabase.SaveAssets();
    }
    static GameObject Spawn(string prefab,Vector3 position) { var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/"+prefab+".prefab"); var go=(GameObject)PrefabUtility.InstantiatePrefab(asset); go.transform.position=position; return go; }
    static void MakeEntryWall(float z){MakeBox("EntryWall_Left_"+z,new Vector3(-3.05f,2.2f,z),new Vector3(3.9f,4.4f,.4f),new Color(.24f,.25f,.27f));MakeBox("EntryWall_Right_"+z,new Vector3(3.05f,2.2f,z),new Vector3(3.9f,4.4f,.4f),new Color(.24f,.25f,.27f));MakeBox("EntryHeader_"+z,new Vector3(0,4.1f,z),new Vector3(2.2f,.6f,.4f),new Color(.24f,.25f,.27f));}
    static GameObject MakeBox(string name,Vector3 position,Vector3 size,Color color) { var go=Cube(name,size,color); go.transform.position=position; return go; }
}
