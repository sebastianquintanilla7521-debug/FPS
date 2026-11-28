using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Unified inventory, pause, settings and title menu, with a compact survival HUD.</summary>
public class GameSessionManager : MonoBehaviour
{
    static bool freshRunAfterReload, hasStartedRun;
    enum Page { Home, Inventory, Objectives, Settings, Credits }
    [SerializeField] Transform player;
    [SerializeField] bool showTitleOnStart = true;
    [SerializeField] MotelIntroSequence introSequence;
    [SerializeField] PlayerStartMarker playerStartMarker;
    PlayerHealth health; GameInventory inventory; FlashlightSystem flashlight; WeaponSystem weapons;
    bool menuOpen, titleScreen, endingScreen; Page page; string rebinding; int selectedSlot;
    Vector3 startPosition; Quaternion startRotation;

    void Awake()
    {
        if (!FindFirstObjectByType<MotelDayNightCycle>()) gameObject.AddComponent<MotelDayNightCycle>();
    }

    void Start()
    {
        GamePreferences.Apply();
        FindPlayer();
        if (!introSequence) introSequence = FindFirstObjectByType<MotelIntroSequence>();
        var marker=playerStartMarker ? playerStartMarker : FindFirstObjectByType<PlayerStartMarker>();
        if(marker&&player){var motor=player.GetComponent<SimpleFpsMotor>();if(motor)motor.Teleport(marker.transform.position,marker.transform.rotation);else player.SetPositionAndRotation(marker.transform.position,marker.transform.rotation);}
        if(player){startPosition=player.position;startRotation=player.rotation;}
        if(health)health.Died+=OnPlayerDeath;
        if(GameSaveSystem.ResumeOnSceneLoaded){GameSaveSystem.ConsumeResumeOnSceneLoaded();GameSaveSystem.Load(player,health,inventory);titleScreen=false;menuOpen=false;hasStartedRun=true;}
        else if(GameSaveSystem.ContinueAfterSceneLoad){GameSaveSystem.ContinueAfterSceneLoad=false;titleScreen=false;menuOpen=false;}
        else if(freshRunAfterReload){freshRunAfterReload=false;BeginFreshRun();}
        else {titleScreen=showTitleOnStart;menuOpen=titleScreen;page=Page.Home;}
        if(GameObjectiveSystem.Instance && string.IsNullOrEmpty(GameObjectiveSystem.Instance.CurrentObjective))
            GameObjectiveSystem.Instance.SetObjective("ReachReception", "Leave the car and head to reception.");
        ApplyMenuState();
    }
    void Update()
    {
        if(!player)FindPlayer();
        if(!menuOpen && GameBindings.Pressed(GameBindings.HudToggle)) GameHUDVisibility.Toggle();
        if(rebinding!=null && page==Page.Settings && Keyboard.current!=null)
            foreach(var key in Keyboard.current.allKeys)if(key.wasPressedThisFrame){Assign(rebinding,key.keyCode);rebinding=null;break;}
        if(menuOpen)
        {
            if(GameBindings.Pressed(GameBindings.Pause)){if(page!=Page.Home){page=Page.Home;rebinding=null;}else if(!titleScreen){menuOpen=false;rebinding=null;}}
            if(GameBindings.Pressed(GameBindings.Inventory)){if(page==Page.Inventory){page=Page.Home;}else{page=Page.Inventory;selectedSlot=0;}}
            if(Keyboard.current!=null){if(Keyboard.current.leftArrowKey.wasPressedThisFrame)selectedSlot=Mathf.Max(0,selectedSlot-1);if(Keyboard.current.rightArrowKey.wasPressedThisFrame)selectedSlot++;if(Keyboard.current.upArrowKey.wasPressedThisFrame)selectedSlot=Mathf.Max(0,selectedSlot-5);if(Keyboard.current.downArrowKey.wasPressedThisFrame)selectedSlot+=5;}
        }
        else if(GameBindings.Pressed(GameBindings.Pause)||GameBindings.Pressed(GameBindings.Inventory))
        {page=GameBindings.Pressed(GameBindings.Inventory)?Page.Inventory:Page.Home;menuOpen=true;}
        ApplyMenuState();
    }
    void FindPlayer(){var go=GameObject.FindGameObjectWithTag("Player");if(go){player=go.transform;health=go.GetComponent<PlayerHealth>();inventory=go.GetComponent<GameInventory>();flashlight=go.GetComponentInChildren<FlashlightSystem>();weapons=go.GetComponent<WeaponSystem>();}}
    void ApplyMenuState(){Time.timeScale=menuOpen?0:1;Cursor.lockState=menuOpen?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=menuOpen;}
    void Assign(string name,Key key){switch(name){case"Interact":GameBindings.Interact=key;break;case"Flashlight":GameBindings.Flashlight=key;break;case"Inventory":GameBindings.Inventory=key;break;case"Pause":GameBindings.Pause=key;break;case"HUD":GameBindings.HudToggle=key;break;case"Reload":GameBindings.Reload=key;break;case"Sprint":GameBindings.Sprint=key;break;case"Jump":GameBindings.Jump=key;break;case"Crouch":GameBindings.Crouch=key;break;case"Forward":GameBindings.Forward=key;break;case"Backward":GameBindings.Backward=key;break;case"Left":GameBindings.Left=key;break;case"Right":GameBindings.Right=key;break;case"Weapon1":GameBindings.Weapon1=key;break;case"Weapon2":GameBindings.Weapon2=key;break;}}

    void OnGUI()
    {
        DrawHud(); if(!menuOpen)return;
        DrawMenuBackdrop(); DrawMenuFrame();
    }
    void DrawHud()
    {
        if(menuOpen || !GameHUDVisibility.Visible)return;
        DrawPanel(new Rect(24,24,300,92),new Color(.035f,.045f,.055f,.9f));
        GUI.color=new Color(.92f,.91f,.84f); GUI.Label(new Rect(42,34,255,26),$"VITALS   {(health?health.Current:100)} / {(health?health.Maximum:100)}",Style(16,TextAnchor.MiddleLeft,true));
        DrawBar(new Rect(42,66,260,15),health?(float)health.Current/health.Maximum:1,new Color(.77f,.18f,.12f));
        if(flashlight && flashlight.IsOwned)
        {
            float charge=flashlight.Charge, max=flashlight.MaxCharge;
            DrawPanel(new Rect(24,Screen.height-82,300,56),new Color(.035f,.045f,.055f,.9f));
            GUI.color=new Color(.92f,.91f,.84f);GUI.Label(new Rect(42,Screen.height-74,112,38),$"FLASHLIGHT  {Mathf.CeilToInt(charge)}s",Style(14,TextAnchor.MiddleLeft,true));
            DrawBar(new Rect(168,Screen.height-60,135,15),max>0?charge/max:0,new Color(.94f,.71f,.23f));
        }
        GUI.color=Color.white;
    }
    void DrawMenuBackdrop(){GUI.color=new Color(.012f,.018f,.025f,.88f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=Color.white;}
    void DrawMenuFrame()
    {
        float w=Mathf.Min(1120,Screen.width-48),h=Mathf.Min(700,Screen.height-48);var frame=new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h);
        DrawPanel(frame,new Color(.055f,.067f,.076f,.98f));
        GUI.color=new Color(.83f,.58f,.23f);GUI.DrawTexture(new Rect(frame.x,frame.y,w,4),Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Label(new Rect(frame.x+34,frame.y+20,400,54),titleScreen?"NIGHT SHIFT":"FIELD KIT",Style(30,TextAnchor.MiddleLeft,true));
        GUI.Label(new Rect(frame.x+w-230,frame.y+28,190,36),titleScreen?"MAIN MENU":"PAUSED",Style(14,TextAnchor.MiddleRight,true));
        bool cleanTitle = titleScreen && page == Page.Home;
        float navX=frame.x+28,navY=frame.y+94,navW=215,navH=54;
        if(!cleanTitle)
        {
            NavButton(new Rect(navX,navY,navW,navH),"INVENTORY",Page.Inventory);
            NavButton(new Rect(navX,navY+navH+10,navW,navH),"OBJECTIVES",Page.Objectives);
            NavButton(new Rect(navX,navY+(navH+10)*2,navW,navH),"OPTIONS",Page.Settings);
            NavButton(new Rect(navX,navY+(navH+10)*3,navW,navH),"MAIN MENU",Page.Home);
            GUI.color=new Color(.35f,.42f,.45f);GUI.DrawTexture(new Rect(frame.x+navW+48,frame.y+88,1,h-124),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        var content=cleanTitle?new Rect(frame.x+68,frame.y+94,w-136,h-130):new Rect(frame.x+navW+76,frame.y+94,w-navW-110,h-130);
        if(page==Page.Inventory)DrawInventory(content);
        else if(page==Page.Objectives)DrawObjectives(content);
        else if(page==Page.Settings)DrawSettings(content);
        else if(page==Page.Credits)DrawCredits(content);
        else DrawHome(content);
        if(!titleScreen)GUI.Label(new Rect(frame.x+30,frame.y+h-34,frame.width-60,24),"ESC BACK   •   TAB INVENTORY   •   FIELD KIT",Style(11,TextAnchor.MiddleLeft,false));
    }
    void NavButton(Rect r,string label,Page target){bool active=page==target;GUI.color=active?new Color(.31f,.20f,.11f,.95f):new Color(.11f,.14f,.16f,.85f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=active?new Color(.98f,.75f,.38f):new Color(.77f,.81f,.79f);if(GUI.Button(r,label,Style(15,TextAnchor.MiddleCenter,true)))page=target;GUI.color=Color.white;}
    void DrawHome(Rect r)
    {
        GUI.Label(new Rect(r.x,r.y,r.width,45),titleScreen?"LAST VACANCY":"PAUSE MENU",Style(21,TextAnchor.MiddleLeft,true));
        float y=r.y+74;
        if(titleScreen)
        {
            ActionButton(new Rect(r.x,y,260,52),"NEW GAME",StartNewGame); y+=64;
            GUI.enabled=GameSaveSystem.HasSave; ActionButton(new Rect(r.x,y,260,52),"LOAD GAME",ResumeGame); GUI.enabled=true; y+=64;
            ActionButton(new Rect(r.x,y,260,52),"OPTIONS",OpenOptions); y+=64;
            ActionButton(new Rect(r.x,y,260,52),"QUIT GAME",QuitGame); y+=78;
        }
        else {ActionButton(new Rect(r.x,y,260,52),"RESUME GAME",CloseMenu);y+=68;ActionButton(new Rect(r.x,y,260,52),"RETURN TO TITLE",ReturnToTitle);y+=64;ActionButton(new Rect(r.x,y,260,52),"CREDITS",ShowCredits);y+=78;}
        GUI.color=new Color(.72f,.76f,.73f);GUI.Label(new Rect(r.x,y,r.width,60),"Use the field kit to review found items, change controls, and return to your game.",Style(15,TextAnchor.UpperLeft,false));GUI.color=Color.white;
    }
    void DrawInventory(Rect r)
    {
        GUI.Label(new Rect(r.x,r.y,r.width,40),"ITEMS & EQUIPMENT",Style(21,TextAnchor.MiddleLeft,true));
        string[] names={"Room Key","Screwdriver","Battery Cell","Empty Slot","Empty Slot","Empty Slot","Empty Slot","Empty Slot","Empty Slot","Empty Slot"};
        string[] marks={"KEY","TOOL","CELL","—","—","—","—","—","—","—"};
        bool[] owned={inventory&&inventory.HasKey("RoomKey"),inventory&&inventory.HasScrewdriver,inventory&&inventory.BatteryCharges>0,false,false,false,false,false,false,false};
        int columns=5;float gap=10,slot=Mathf.Min(100,(r.width-gap*(columns-1))/columns),top=r.y+55;
        for(int i=0;i<names.Length;i++){int row=i/columns,col=i%columns;var cell=new Rect(r.x+col*(slot+gap),top+row*(slot+42),slot,slot+32);bool selected=selectedSlot==i;GUI.color=owned[i]?(selected?new Color(.39f,.29f,.15f):new Color(.14f,.18f,.19f)):(selected?new Color(.18f,.20f,.21f):new Color(.08f,.10f,.11f));GUI.DrawTexture(cell,Texture2D.whiteTexture);GUI.color=owned[i]?new Color(.96f,.76f,.39f):new Color(.33f,.38f,.38f);if(GUI.Button(cell,marks[i],Style(20,TextAnchor.MiddleCenter,true))){selectedSlot=i;}GUI.color=new Color(.82f,.84f,.78f);GUI.Label(new Rect(cell.x,cell.yMax-1,cell.width,30),names[i],Style(11,TextAnchor.MiddleCenter,false));}
        string selectedName=selectedSlot==0?"Room Key":selectedSlot==1?"Screwdriver":selectedSlot==2?"Battery Cell":"Empty Slot";
        string description=selectedSlot==0?(inventory&&inventory.HasKey("RoomKey")?"A key for a locked room door.":"Not found yet."):selectedSlot==1?(inventory&&inventory.HasScrewdriver?"Opens vent covers throughout the level.":"Not found yet."):selectedSlot==2?$"Recharge cells carried: {(inventory?inventory.BatteryCharges:0)}.":"This slot is ready for a future item.";
        var detail=new Rect(r.x,r.yMax-104,r.width,86);DrawPanel(detail,new Color(.09f,.11f,.12f));GUI.color=new Color(.94f,.72f,.34f);GUI.Label(new Rect(detail.x+16,detail.y+9,detail.width-32,25),selectedName.ToUpperInvariant(),Style(15,TextAnchor.MiddleLeft,true));GUI.color=new Color(.78f,.82f,.78f);GUI.Label(new Rect(detail.x+16,detail.y+36,detail.width-32,40),description,Style(13,TextAnchor.UpperLeft,false));GUI.color=Color.white;
    }
    void DrawObjectives(Rect r)
    {
        GUI.Label(new Rect(r.x,r.y,r.width,40),"YOUR STAY",Style(21,TextAnchor.MiddleLeft,true));
        var system=GameObjectiveSystem.Instance;
        if(!system){GUI.Label(new Rect(r.x,r.y+56,r.width,40),"No objectives are active in this scene.",Style(15,TextAnchor.MiddleLeft,false));return;}
        float y=r.y+56;
        foreach(var objective in system.Objectives)
        {
            if(objective==null)continue;
            var row=new Rect(r.x,y,r.width,48);DrawPanel(row,objective.complete?new Color(.08f,.12f,.11f):new Color(.14f,.13f,.10f));
            GUI.color=objective.complete?new Color(.48f,.68f,.54f):new Color(.96f,.79f,.46f);
            GUI.Label(new Rect(row.x+12,row.y+2,28,row.height-4),objective.complete?"✓":"•",Style(18,TextAnchor.MiddleCenter,true));
            GUI.color=new Color(.9f,.9f,.84f);GUI.Label(new Rect(row.x+48,row.y+2,row.width-62,row.height-4),objective.text,Style(14,TextAnchor.MiddleLeft,false));
            GUI.color=Color.white;y+=56;
        }
    }
    void DrawCredits(Rect r)
    {
        GUI.color=new Color(.96f,.81f,.55f);GUI.Label(new Rect(r.x,r.y+12,r.width,52),endingScreen?"THANK YOU FOR STAYING":"CREDITS",Style(26,TextAnchor.MiddleCenter,true));
        GUI.color=new Color(.88f,.88f,.82f);
        float roll=Mathf.Repeat(Time.unscaledTime*18f,270f);
        GUI.Label(new Rect(r.x+40,r.y+82-roll,r.width-80,280),"LAST VACANCY\n\nA motel horror story\n\nCreated by\nYour Development Team\n\nDesign, art and audio\nYour credits here\n\nThank you for staying.",Style(17,TextAnchor.UpperCenter,false));
        GUI.color=Color.white;
        if(endingScreen)ActionButton(new Rect(r.x+24,r.yMax-70,220,48),"RETURN TO TITLE",ReturnToTitle);
        else ActionButton(new Rect(r.x+24,r.yMax-70,220,48),"BACK",()=>page=Page.Home);
        if(endingScreen)ActionButton(new Rect(r.x+260,r.yMax-70,220,48),"PLAY AGAIN",StartNewGame);
    }
    void DrawSettings(Rect r)
    {
        GUI.Label(new Rect(r.x,r.y,r.width,38),"CONTROLS",Style(21,TextAnchor.MiddleLeft,true));
        string[] names={"Interact","Flashlight","Inventory","Pause","HUD","Reload","Weapon1","Weapon2","Sprint","Jump","Crouch","Forward","Backward","Left","Right"};
        Key[] values={GameBindings.Interact,GameBindings.Flashlight,GameBindings.Inventory,GameBindings.Pause,GameBindings.HudToggle,GameBindings.Reload,GameBindings.Weapon1,GameBindings.Weapon2,GameBindings.Sprint,GameBindings.Jump,GameBindings.Crouch,GameBindings.Forward,GameBindings.Backward,GameBindings.Left,GameBindings.Right};
        float rowH=27;for(int i=0;i<names.Length;i++){float y=r.y+43+i*rowH;GUI.color=new Color(.10f,.13f,.14f);GUI.DrawTexture(new Rect(r.x,y,r.width,rowH-2),Texture2D.whiteTexture);GUI.color=new Color(.84f,.86f,.80f);GUI.Label(new Rect(r.x+12,y,r.width*.55f,rowH-2),names[i],Style(12,TextAnchor.MiddleLeft,false));GUI.color=new Color(.95f,.73f,.35f);if(GUI.Button(new Rect(r.x+r.width-170,y+2,155,rowH-6),rebinding==names[i]?"PRESS KEY":values[i].ToString(),Style(11,TextAnchor.MiddleCenter,true)))rebinding=names[i];GUI.color=Color.white;}
        float optionY=r.y+47+names.Length*rowH;
        GUI.color=new Color(.84f,.86f,.80f);GUI.Label(new Rect(r.x,optionY,r.width,20),$"MASTER VOLUME  {Mathf.RoundToInt(GamePreferences.MasterVolume*100f)}%",Style(12,TextAnchor.MiddleLeft,true));
        float volume=GUI.HorizontalSlider(new Rect(r.x,optionY+20,r.width-12,18),GamePreferences.MasterVolume,0f,1f);if(!Mathf.Approximately(volume,GamePreferences.MasterVolume))GamePreferences.MasterVolume=volume;
        optionY+=45;
        GUI.Label(new Rect(r.x,optionY,r.width,20),$"LOOK SENSITIVITY  {GamePreferences.LookSensitivity:0.00}×",Style(12,TextAnchor.MiddleLeft,true));
        float sensitivity=GUI.HorizontalSlider(new Rect(r.x,optionY+20,r.width-12,18),GamePreferences.LookSensitivity,.25f,2f);if(!Mathf.Approximately(sensitivity,GamePreferences.LookSensitivity))GamePreferences.LookSensitivity=sensitivity;
        GUI.color=new Color(.68f,.72f,.71f);GUI.Label(new Rect(r.x,r.yMax-24,r.width,20),"FIRE / SCOPE: LEFT / RIGHT MOUSE BUTTON",Style(10,TextAnchor.MiddleLeft,false));GUI.color=Color.white;
    }
    void ActionButton(Rect r,string label,System.Action action){GUI.color=new Color(.55f,.34f,.13f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=new Color(.99f,.90f,.72f);if(GUI.Button(r,label,Style(15,TextAnchor.MiddleCenter,true)))action();GUI.color=Color.white;}
    GUIStyle Style(int size,TextAnchor align,bool bold){return new GUIStyle(GUI.skin.label){fontSize=size,alignment=align,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,normal={textColor=Color.white},wordWrap=true};}
    void DrawPanel(Rect r,Color color){GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
    void DrawBar(Rect r,float amount,Color fill){DrawPanel(r,new Color(.13f,.16f,.17f));DrawPanel(new Rect(r.x+2,r.y+2,Mathf.Max(0,(r.width-4)*Mathf.Clamp01(amount)),r.height-4),fill);}
    void StartNewGame(){GameSaveSystem.Clear();var scene=SceneManager.GetActiveScene();if(hasStartedRun&&scene.buildIndex>=0){freshRunAfterReload=true;SceneManager.LoadScene(scene.buildIndex);return;}BeginFreshRun();}
    void BeginFreshRun(){hasStartedRun=true;FindPlayer();if(player)player.SetPositionAndRotation(startPosition,startRotation);if(health)health.Restore(health.Maximum);if(inventory)inventory.Restore("",false,0);if(weapons)weapons.ResetForNewGame();if(flashlight)flashlight.ResetForNewGame();if(GameObjectiveSystem.Instance){GameObjectiveSystem.Instance.ResetObjectives();GameObjectiveSystem.Instance.SetObjective("InvestigatePhone","Investigate the ringing telephone.");}titleScreen=false;endingScreen=false;menuOpen=false;page=Page.Home;ApplyMenuState();if(introSequence)introSequence.Begin(player);}
    void ResumeGame(){if(titleScreen){FindPlayer();GameSaveSystem.Load(player,health,inventory);titleScreen=false;hasStartedRun=true;}menuOpen=false;ApplyMenuState();}
    void CloseMenu(){menuOpen=false;titleScreen=false;ApplyMenuState();}
    void ReturnToTitle(){titleScreen=true;endingScreen=false;menuOpen=true;page=Page.Home;ApplyMenuState();}
    void OpenOptions(){page=Page.Settings;rebinding=null;}
    void QuitGame(){Application.Quit();}
    public void ShowCredits(){page=Page.Credits;menuOpen=true;ApplyMenuState();}
    public void ShowEnding(){endingScreen=true;titleScreen=false;page=Page.Credits;menuOpen=true;ApplyMenuState();}
    void OnPlayerDeath(){StartCoroutine(RespawnAtSave());}
    System.Collections.IEnumerator RespawnAtSave(){yield return new WaitForSecondsRealtime(1f);if(!player)yield break;if(GameSaveSystem.HasSave)GameSaveSystem.Load(player,health,inventory);else if(health)health.Restore(health.Maximum);}
}
