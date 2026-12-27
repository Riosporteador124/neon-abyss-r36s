using System;
using System.Runtime.InteropServices;
using UnityEngine;
using Rewired;
public sealed class NeonAbyssPad:MonoBehaviour {
 [DllImport("ironmeat_input",CallingConvention=CallingConvention.Cdecl)]
 static extern void ironmeat_input_snapshot(IntPtr p);
 static readonly IntPtr p=Marshal.AllocHGlobal(160);
 static float[] a=new float[8]; static int frame=-1, state, prev;
 static bool trace=Environment.GetEnvironmentVariable("NEONABYSS_TRACE")=="1";
 static bool diag=Environment.GetEnvironmentVariable("NEONABYSS_DIAG")=="1";
 static bool optGpu=Environment.GetEnvironmentVariable("NEONABYSS_OPT_GPU")!="0";
 static string bloomMode=Environment.GetEnvironmentVariable("NA_BLOOM_MODE")??"off";
 static bool ready;
 public static string Root(){return Environment.GetEnvironmentVariable("NEON_DATA");}
 public static void KeepMode(int w,int h,bool full){Debug.Log("[NA] use physical viewport instead of PC "+w+"x"+h);}
 public static void Boot(){
  if(ready)return;
  ready=true;
  var go=new GameObject("NeonAbyss ARM");DontDestroyOnLoad(go);go.AddComponent<NeonAbyssPad>();
  QualitySettings.vSyncCount=0;
  try{
   var at=Type.GetType("UnityEngine.Analytics.Analytics, UnityEngine.UnityAnalyticsModule");
   if(at!=null){
    var pEn=at.GetProperty("enabled",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
    if(pEn!=null && pEn.CanWrite)pEn.SetValue(null,false,null);
    var pLim=at.GetProperty("limitUserTracking",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
    if(pLim!=null && pLim.CanWrite)pLim.SetValue(null,true,null);
    var pDev=at.GetProperty("deviceStatsEnabled",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
    if(pDev!=null && pDev.CanWrite)pDev.SetValue(null,false,null);
   }
  }catch{}
  Debug.Log("[NA] R7 offline achievements, floor cleanup, ARM controller ready "+Root());
 }
 static AsyncOperation trimming;
 static float nextTrim;
 static bool crossing;
 float memoryAt;
 int lowSamples;
 static AsyncOperation Trim(string reason){
  nextTrim=Time.realtimeSinceStartup+60f;
  if(trimming!=null && !trimming.isDone)return trimming;
  Debug.Log("[NA] Releasing unused assets: "+reason);
  GC.Collect();
  trimming=Resources.UnloadUnusedAssets();
  return trimming;
 }
 public static System.Collections.IEnumerator FirstFloor(System.Collections.IEnumerator startup){
  yield return startup;
  yield return BetweenFloors();
 }
 public static System.Collections.IEnumerator BetweenFloors(){
  crossing=true;
  try {
   yield return null; // Object.Destroy runs at the end of the old floor's last frame.
   if(trimming!=null && !trimming.isDone)yield return trimming;
   tunedPs.Clear();
   yield return Trim("floor");
   Debug.Log("[NA] Ready for next floor");
  } finally {crossing=false;}
 }
 void CheckMemory(){
  float now=Time.realtimeSinceStartup;
  if(now<memoryAt || crossing)return;
  memoryAt=now+5;
  try{
   int avail=-1,swap=-1;
   using(var reader=System.IO.File.OpenText("/proc/meminfo")){
    string s;
    while((s=reader.ReadLine())!=null){
     if(s.StartsWith("MemAvailable:"))avail=int.Parse(s.Substring(13).Replace("kB","").Trim());
     if(s.StartsWith("SwapFree:")){swap=int.Parse(s.Substring(9).Replace("kB","").Trim());break;}
    }
   }
   if(avail<=0){memoryAt=float.MaxValue;return;}
   bool low=avail<96*1024;
   if(low || trace || (int)now/5%6==0)
    Debug.Log("[NA] available="+avail+" KiB swapFree="+swap+" KiB");
   lowSamples=low && now>=nextTrim ? lowSamples+1 : 0;
   if(lowSamples>=2){
    lowSamples=0;
    Trim("memory pressure");
   }
  }catch(Exception e){
   memoryAt=float.MaxValue;
   Debug.Log("[NA] Memory sampling unavailable: "+e.GetType().Name);
  }
 }
 float next;
 float[] rescanTimes;
 int rescanIdx;
 int lastSceneCount=-1;
 string lastActiveScene="";
 Camera activeBarCamera;
 float barCameraAt;
 float lastRoomX=99999f, lastRoomY=99999f;
 bool diagDone;
 float diagAt;
 static System.Collections.Generic.HashSet<int> adjusted=new System.Collections.Generic.HashSet<int>();
 static System.Collections.Generic.HashSet<int> canvases=new System.Collections.Generic.HashSet<int>();
 static System.Collections.Generic.HashSet<int> tunedPs=new System.Collections.Generic.HashSet<int>();
 static Material opaqueViewMat;
 void ScheduleRescan(){
  float now=Time.unscaledTime;
  rescanTimes=new float[]{now+0.25f,now+1.5f,now+4.0f,now+8.0f};
  rescanIdx=0;
 }
 void OnEnable(){
  UnityEngine.SceneManagement.SceneManager.sceneLoaded+=OnSceneLoaded;
  ScheduleRescan();
 }
 void OnDisable(){
  UnityEngine.SceneManagement.SceneManager.sceneLoaded-=OnSceneLoaded;
 }
 void OnSceneLoaded(UnityEngine.SceneManagement.Scene sc, UnityEngine.SceneManagement.LoadSceneMode mode){
  ScheduleRescan();
 }
 void OptCameras(){
  if(!optGpu)return;
  foreach(var camera in Camera.allCameras){
   if(!camera)continue;
   camera.allowMSAA=false;
   camera.allowHDR=false;
   if(camera.depthTextureMode!=DepthTextureMode.None)camera.depthTextureMode=DepthTextureMode.None;
   var post=camera.GetComponent<UnityEngine.Rendering.PostProcessing.PostProcessLayer>();
   if(post && post.enabled && Environment.GetEnvironmentVariable("NA_KEEP_POST")!="1"){
    post.enabled=false;
    if(trace)Debug.Log("[NA] disabled desktop post stack on "+camera.name);
   }
   foreach(var mb in camera.GetComponents<MonoBehaviour>()){
    if(!mb || !mb.enabled)continue;
    string tn=mb.GetType().Name;
    if(tn=="AmplifyBloomEffect" || tn=="AmplifyBloomBase"){
     if(bloomMode=="off"){
      mb.enabled=false;
      Debug.Log("[NA-OPT] Disabled "+tn+" (20-pass bloom) on "+camera.name);
     }else if(bloomMode=="fast"){
      var t=mb.GetType();
      var fHp=t.GetField("m_highPrecision",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
      var fCnt=t.GetField("m_bloomDownsampleCount",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
      var fTh=t.GetField("m_mainThresholdSize",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
      if(fHp!=null)fHp.SetValue(mb,false);
      if(fCnt!=null)fCnt.SetValue(mb,2);
      if(fTh!=null)fTh.SetValue(mb,1);
      Debug.Log("[NA-OPT] Set "+tn+" fast mode (2 mips, LDR, Half) on "+camera.name);
     }
    }else if(tn=="PostProcessingHelper" || tn=="SetBloomOnSwitch"){
     mb.enabled=false;
    }
   }
  }
 }
 void OptSceneObjects(){
  if(!optGpu)return;
  // Isolate UiFollowsPlayer on its own sub-Canvas so moving it each frame does not rebuild BattleModeHud's 74 graphics!
  // Also make GameTextureView RawImage opaque (Blend Off) so fb0 skips blending 307,200 background pixels.
  bool opaqueView=Environment.GetEnvironmentVariable("NA_OPAQUE_VIEW")!="0";
  foreach(var mb in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()){
   if(!mb || !mb.gameObject.activeInHierarchy)continue;
   string tn=mb.GetType().Name;
   if(tn=="UiFollowsPlayer"){
    if(mb.GetComponent<Canvas>()==null){
     mb.gameObject.AddComponent<Canvas>();
     if(trace)Debug.Log("[NA-OPT] Isolated UiFollowsPlayer sub-Canvas on "+mb.name);
    }
   }else if(opaqueView && tn=="GameTextureView"){
    var ri=mb.GetComponent<UnityEngine.UI.RawImage>();
    if(ri && (opaqueViewMat==null || ri.material!=opaqueViewMat)){
     if(opaqueViewMat==null){
      var sh=Shader.Find("Hidden/BlitCopy");
      if(sh)opaqueViewMat=new Material(sh);
     }
     if(opaqueViewMat!=null){
      ri.material=opaqueViewMat;
      if(trace)Debug.Log("[NA-OPT] Set opaque BlitCopy material on GameTextureView");
     }
    }
   }
  }
  // Trim excessive ambient room dust motes (front_dots_dust: 414+100 particles -> ~64+24, keeps look, cuts CPU/VBO/overdraw)
  OptRoomParticles();
 }
 void OptRoomParticles(){
  if(!optGpu)return;
  foreach(var ps in UnityEngine.Object.FindObjectsOfType<ParticleSystem>()){
   if(!ps || !ps.gameObject.activeInHierarchy || !tunedPs.Add(ps.GetInstanceID()))continue;
   string n=ps.name;
   if(n.StartsWith("front_dots_dust") || n.IndexOf("dust",StringComparison.OrdinalIgnoreCase)>=0){
    var main=ps.main;
    int cap=n.Contains("light")?24:48;
    if(main.maxParticles>cap)main.maxParticles=cap;
   }
  }
 }
 void Enlarge(){
  OptCameras();
  OptSceneObjects();
  foreach (var c in UnityEngine.Object.FindObjectsOfType<Canvas>()){
   if(!c || !c.isRootCanvas || c.renderMode==RenderMode.WorldSpace || !canvases.Add(c.GetInstanceID())) continue;
   var sc=c.GetComponent<UnityEngine.UI.CanvasScaler>();
   if(trace)Debug.Log("[NA] UI "+c.name+" "+((RectTransform)c.transform).rect+" scale="+c.scaleFactor+" ref="+(sc?sc.referenceResolution.ToString():"none"));
   if(sc && sc.uiScaleMode==UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize && sc.referenceResolution.x>1000){
    sc.screenMatchMode=UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
    sc.matchWidthOrHeight=0;
   }
  }
  foreach (var t in UnityEngine.Object.FindObjectsOfType<TMPro.TMP_Text>()){
   if(!t || !t.enabled || String.IsNullOrEmpty(t.text) || adjusted.Contains(t.GetInstanceID()))continue;
   if(t.text.Length>56 || t.text.StartsWith("<sprite"))continue;
   var rt=t.rectTransform;
   if(rt==null||t.GetComponentInParent<Canvas>()==null)continue;
   string msg=t.text.Trim().ToUpperInvariant();
   bool menu=msg=="NEW GAME"||msg=="NUEVA PARTIDA"||msg=="CONTINUAR"||msg=="CONTINUE"||msg=="OPTIONS"||msg=="OPCIONES"||msg=="QUIT"||msg=="SALIR"||msg.StartsWith("SAVE SLOT")||msg.StartsWith("RANURA");
   float sz=t.fontSize;
   if(sz<5||sz>96)continue;
   var scale=menu?1.36f:(t.text.Length<34?1.16f:1.08f);
   if(!menu && t.preferredWidth*scale>rt.rect.width && rt.rect.width>0)continue;
   if(!menu && t.preferredHeight*scale>rt.rect.height && rt.rect.height>0)continue;
   adjusted.Add(t.GetInstanceID());
   if(menu){
    rt.localScale=new Vector3(rt.localScale.x*scale,rt.localScale.y*scale,rt.localScale.z);
   }else if(!t.enableAutoSizing)t.fontSize=sz*scale;
   if(trace && menu)Debug.Log("[NA] menu "+msg+" size="+sz+" scale="+scale);
  }
 }
 void DumpDiag(){
  diagDone=true;
  Debug.Log("[NA-DIAG] === CAMERAS ("+Camera.allCamerasCount+") ===");
  foreach(var c in Camera.allCameras){
   var rt=c.targetTexture;
   string rts=rt?(rt.name+" "+rt.width+"x"+rt.height+" "+rt.format+" d="+rt.depth):"fb0";
   string mbs="";
   foreach(var mb in c.GetComponents<MonoBehaviour>())if(mb)mbs+=mb.GetType().Name+"("+(mb.enabled?"1":"0")+"),";
   Debug.Log("[NA-DIAG] CAM '"+c.name+"' en="+c.enabled+" depth="+c.depth+" px="+c.pixelWidth+"x"+c.pixelHeight+" rt="+rts+" clr="+c.clearFlags+" mask=0x"+c.cullingMask.ToString("X")+" dtm="+c.depthTextureMode+" hdr="+c.allowHDR+" comps="+mbs);
  }
  var shCounts=new System.Collections.Generic.Dictionary<string,int>();
  foreach(var r in UnityEngine.Object.FindObjectsOfType<Renderer>()){
   if(!r || !r.enabled || !r.gameObject.activeInHierarchy)continue;
   var m=r.sharedMaterial;
   var n=m?m.name:"null";
   shCounts[n]=shCounts.TryGetValue(n,out int cnt)?cnt+1:1;
  }
  var shList=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string,int>>(shCounts);
  shList.Sort((x,y)=>y.Value.CompareTo(x.Value));
  string s="";
  for(int i=0;i<Mathf.Min(30,shList.Count);i++)s+=shList[i].Key+"("+shList[i].Value+"), ";
  Debug.Log("[NA-DIAG] TOP SHADERS: "+s);
  var mbCounts=new System.Collections.Generic.Dictionary<string,int>();
  foreach(var mb in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()){
   if(!mb || !mb.enabled || !mb.gameObject.activeInHierarchy)continue;
   var n=mb.GetType().Name;
   mbCounts[n]=mbCounts.TryGetValue(n,out int cnt)?cnt+1:1;
  }
  var mbList=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string,int>>(mbCounts);
  mbList.Sort((x,y)=>y.Value.CompareTo(x.Value));
  s="";
  for(int i=0;i<Mathf.Min(25,mbList.Count);i++)s+=mbList[i].Key+"="+mbList[i].Value+", ";
  Debug.Log("[NA-DIAG] TOP MB: "+s);
  int cvCnt=0;string cvL="";
  foreach(var cv in UnityEngine.Object.FindObjectsOfType<Canvas>()){
   if(!cv || !cv.gameObject.activeInHierarchy)continue;
   cvCnt++;if(cvL.Length<300)cvL+=cv.name+"(en="+(cv.enabled?1:0)+",g="+cv.GetComponentsInChildren<UnityEngine.UI.Graphic>(false).Length+"), ";
  }
  Debug.Log("[NA-DIAG] CANVASES("+cvCnt+"): "+cvL);
  // Detailed Renderer / Mesh / Tilemap / Particle / Animator breakdown to find the 21k vertices
  int srC=0, srVis=0, mrC=0, mrVis=0, psC=0, psVis=0, tmC=0, tmVis=0, anC=0, totalParts=0;
  var topV=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string,int>>();
  var byType=new System.Collections.Generic.Dictionary<string,int>();
  foreach(var r in UnityEngine.Object.FindObjectsOfType<Renderer>()){
   if(!r || !r.enabled || !r.gameObject.activeInHierarchy)continue;
   string rt=r.GetType().Name;
   byType[rt]=byType.TryGetValue(rt,out int bc)?bc+1:1;
   bool vis=r.isVisible;
   if(r is SpriteRenderer){srC++;if(vis)srVis++;}
   else if(r is MeshRenderer){
    mrC++;if(vis)mrVis++;
    int vc=0;
    try{var mf=r.GetComponent<MeshFilter>();if(mf && mf.sharedMesh && mf.sharedMesh.vertices!=null)vc=mf.sharedMesh.vertices.Length;}catch{}
    topV.Add(new System.Collections.Generic.KeyValuePair<string,int>("MR:"+r.name+"["+(r.sharedMaterial?r.sharedMaterial.name:"?")+"]v"+(vis?1:0),vc));
   }else if(r is ParticleSystemRenderer){
    psC++;if(vis)psVis++;
    var ps=r.GetComponent<ParticleSystem>();
    int pc=ps?ps.particleCount:0;
    totalParts+=pc;
    if(pc>0)topV.Add(new System.Collections.Generic.KeyValuePair<string,int>("PS:"+r.name+"v"+(vis?1:0),pc*4));
   }else{
    tmC++;if(vis)tmVis++;
    topV.Add(new System.Collections.Generic.KeyValuePair<string,int>(rt+":"+r.name+"["+(r.sharedMaterial?r.sharedMaterial.name:"?")+"]v"+(vis?1:0),1));
   }
  }
  foreach(var an in UnityEngine.Object.FindObjectsOfType<Animator>())if(an && an.enabled && an.gameObject.activeInHierarchy)anC++;
  topV.Sort((x,y)=>y.Value.CompareTo(x.Value));
  string tv="";for(int i=0;i<Mathf.Min(18,topV.Count);i++)tv+=topV[i].Key+"="+topV[i].Value+", ";
  string bt="";foreach(var kv in byType)bt+=kv.Key+"="+kv.Value+",";
  Debug.Log("[NA-DIAG] REND("+bt+"): SR="+srC+"/"+srVis+" MR="+mrC+"/"+mrVis+" PS="+psC+"/"+psVis+"(p="+totalParts+") OTH="+tmC+"/"+tmVis+" ANIM="+anC+" | "+tv);
  int rmC=0;string rmL="";
  foreach(var rm in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.RectMask2D>()){
   if(!rm || !rm.enabled || !rm.gameObject.activeInHierarchy)continue;
   rmC++;if(rmL.Length<200)rmL+=rm.name+"(g="+rm.GetComponentsInChildren<UnityEngine.UI.Graphic>(false).Length+"), ";
  }
  Debug.Log("[NA-DIAG] RECTMASK2D("+rmC+"): "+rmL+" | phys2d velIter="+Physics2D.velocityIterations+" fdt="+Time.fixedDeltaTime);
 }
 void Update(){
  Read();
  int sc=UnityEngine.SceneManagement.SceneManager.sceneCount;
  string ac=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
  if(sc!=lastSceneCount || ac!=lastActiveScene){
   lastSceneCount=sc;lastActiveScene=ac;
   activeBarCamera=null;
   ScheduleRescan();
  }
  // After death the upgrade panel can hide the bar camera past the last
  // scheduled rescan. Apply the same non-flipping path when it actually starts.
  if(optGpu && ac=="BarMode" && Time.realtimeSinceStartup>=barCameraAt){
   barCameraAt=Time.realtimeSinceStartup+.25f;
   var barCamera=Camera.main;
   if(barCamera && activeBarCamera!=barCamera){
    OptCameras();
    ScheduleRescan();
    if(trace)Debug.Log("[NA] Bar camera active: "+barCamera.name);
   }
   activeBarCamera=barCamera;
  }
  if(rescanTimes!=null && rescanIdx<rescanTimes.Length && Time.unscaledTime>=rescanTimes[rescanIdx]){
   rescanIdx++;
   Enlarge();
  }
  if(ac=="BattleMode"){
   CheckMemory();
   var cam=Camera.main;
   if(cam && cam.transform.position.x<9900f){
    var p=cam.transform.position;
    if(Mathf.Abs(p.x-lastRoomX)>12f || Mathf.Abs(p.y-lastRoomY)>12f){
     lastRoomX=p.x;lastRoomY=p.y;
     OptRoomParticles();
    }
    if(diag && !diagDone){
     if(diagAt==0f)diagAt=Time.unscaledTime+5.0f;
     else if(Time.unscaledTime>=diagAt)DumpDiag();
    }
   }
  }
  if(trace && Time.unscaledTime>next){
   next=Time.unscaledTime+1;
   string scl="";
   for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)scl+=" "+UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name;
   var cam=Camera.main;
   Debug.Log("[NA] "+scl+" "+Screen.width+"x"+Screen.height+" keys="+state+" cam="+(cam?cam.transform.position.ToString():"-"));
  }
 }
 const int Up=4096,Down=8192,Left=16384,Right=32768,Stick=65536;
 const int Arrows=Up|Down|Left|Right;
 static float aimX=1,aimY,repeatAt;
 static int nav,oldNav,repeatNav;
 static int Digital(float value,int pos,int neg,int last){
  if(value>=.50f || (value>.32f && (last&pos)!=0))return pos;
  if(value<=-.50f || (value<-.32f && (last&neg)!=0))return neg;
  return 0;
 }
 static void Decode(int raw,float now){
  prev=state;oldNav=nav;
  state=raw&~(Arrows|Stick);
  if(a[6]>.45f)state|=64;if(a[7]>.45f)state|=128;
  int hat=raw&Arrows;
  if((hat&(Left|Right))==0)hat|=Digital(a[4],Right,Left,0);
  if((hat&(Up|Down))==0)hat|=Digital(a[5],Down,Up,0);
  bool pad=hat!=0;
  if((hat&(Left|Right))==(Left|Right))hat&=~(Left|Right);
  if((hat&(Up|Down))==(Up|Down))hat&=~(Up|Down);
  int dirs=pad?hat:Digital(a[0],Right,Left,prev)|Digital(a[1],Down,Up,prev);
  state|=dirs;
  // Menus use exactly one cardinal direction. Movement keeps diagonals.
  nav=dirs;repeatNav=0;
  if((dirs&(Left|Right))!=0 && (dirs&(Up|Down))!=0){
   if((oldNav&dirs)!=0)nav=oldNav;
   else nav=dirs&(!pad && Mathf.Abs(a[0])>Mathf.Abs(a[1])?Left|Right:Up|Down);
  }
  if(nav!=oldNav)repeatAt=now+.43f;
  else if(nav!=0 && now>=repeatAt){repeatNav=nav;repeatAt=now+.17f;}
  float x=a[2],y=-a[3],r=x*x+y*y;
  if(r>=((prev&Stick)!=0?.0484f:.1024f)){
   state|=Stick;
   // Radial hysteresis keeps the stick angle intact through diagonals.
  }else if(dirs!=0){
   x=pad?((dirs&Left)!=0?-1:(dirs&Right)!=0?1:0):Dead(a[0]);
   y=pad?((dirs&Up)!=0?1:(dirs&Down)!=0?-1:0):-Dead(a[1]);
  }else return; // R2 remembers the last direction when both sticks are centered.
  float len=Mathf.Sqrt(x*x+y*y);
  if(len>0){aimX=x/len;aimY=y/len;}
 }
 static void Read(){
  if(frame==Time.frameCount)return;
  frame=Time.frameCount;
  ironmeat_input_snapshot(p);
  Marshal.Copy(IntPtr.Add(p,8),a,0,8);
  Decode(Marshal.ReadInt32(p),Time.unscaledTime);
 }
 static int Mask(string n){
  switch(n){
  case "Jump":return 1|16;case "SeedConfirm":case "Confirm":case "Submit":case "UISubmit":case "UIConfirm":return 1;
  case "Back":case "Cancel":case "UICancel":return 2;
  case "Bomb":return 2|64;case "Interact":return 4;case "SwitchItem":return 8;
  case "Ability2":return 64;case "Ability1":return 32;case "Passive":return 8;case "Shoot":return 128|65536;
  case "Start":case "Pause":case "Menu":case "Option":case "Options":return 256;
  case "Show Map":return 512;case "NavUp":case "MoveUp":return 4096;
  case "NavDown":case "MoveDown":return 8192;case "NavLeft":case "MoveLeft":return 16384;case "NavRight":case "MoveRight":return 32768;
  case "PageNext":case "PageNextContinuous":case "NextTab":case "PageRight":return 32;case "PagePrev":case "Previous":case "PreviousTab":case "PageLeft":return 16;
  }
  if(NavX(n))return Right;if(NavY(n))return Up;
  return 0;
 }
 static bool NavX(string s){return s=="HorizontalNav"||s=="UnlockHNav"||s=="UIHorizontal"||s=="NavHorizontal"||s=="NavigateHorizontal";}
 static bool NavY(string s){return s=="VerticalNav"||s=="UnlockVNav"||s=="UIVertical"||s=="NavVertical"||s=="NavigateVertical";}
 static bool Menu(string s){return s=="NavUp"||s=="NavDown"||s=="NavLeft"||s=="NavRight"||NavX(s)||NavY(s);}
 static float Dead(float v){return Mathf.Abs(v)<.22f?0:v;}
 public static float GetAxis(string s){
  Read();
  if(s=="Aim X")return (state&(Stick|128))!=0?aimX:0;
  if(s=="Aim Y")return (state&(Stick|128))!=0?aimY:0;
  if(NavX(s))return nav==Right?1:nav==Left?-1:0;
  if(NavY(s))return nav==Up?1:nav==Down?-1:0;
  if(s=="Horizontal")return (state&Right)!=0?1:(state&Left)!=0?-1:(state&Arrows)!=0?0:Dead(a[0]);
  if(s=="Vertical")return (state&Up)!=0?1:(state&Down)!=0?-1:(state&Arrows)!=0?0:-Dead(a[1]);
  return GetButton(s)?1:0;
 }
 public static Vector2 GetAxis2D(string x,string y){return new Vector2(GetAxis(x),GetAxis(y));}
 public static bool GetButton(string s){Read();return ((Menu(s)?nav:state)&Mask(s))!=0;}
 public static bool GetButtonDown(string s){
  Read();int mask=Mask(s);
  if(Menu(s))return (((nav&~oldNav)|repeatNav)&mask)!=0;
  return (state&mask)!=0 && (prev&mask)==0;
 }
 public static bool GetButtonUp(string s){
  Read();int mask=Mask(s);
  if(Menu(s))return ((oldNav&~nav)&mask)!=0;
  return (prev&mask)!=0 && (state&mask)==0;
 }
 public static bool GetNegativeButton(string s){return GetAxis(s)<0;}
 public static bool GetNegativeButtonDown(string s){
  Read();if(NavX(s)||NavY(s))return (((nav&~oldNav)|repeatNav)&(NavX(s)?Left:Down))!=0;
  return ((state&~prev)&(s=="Horizontal"?Left:s=="Vertical"?Down:0))!=0;
 }
 public static bool GetAnyButton(){Read();return state!=0;}
 public static bool GetAnyButtonDown(){Read();return (state&~prev)!=0;}
 public static bool GetAnyButtonUp(){Read();return (prev&~state)!=0;}
 static string Name(int id){var q=ReInput.mapping.GetAction(id);return q==null?"":q.name;}
 public static float GetAxisI(int i){return GetAxis(Name(i));}
 public static bool GetButtonI(int i){return GetButton(Name(i));}
 public static bool GetButtonDownI(int i){return GetButtonDown(Name(i));}
 public static bool GetButtonUpI(int i){return GetButtonUp(Name(i));}
 public static bool GetNegativeButtonI(int i){return GetNegativeButton(Name(i));}
 public static bool GetNegativeButtonDownI(int i){return GetNegativeButtonDown(Name(i));}
}
