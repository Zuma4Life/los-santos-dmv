using System;
using System.IO;
using System.Windows.Forms;
using Rage;
public static partial class EntryPoint {
 static bool seatEdit;
 static int height,reach,savedHeight,savedReach,seatTick;
 static float gaze,vertical;
 static string SeatFile { get{return Asset("Seat-"+variant+".txt");} }
 static Vector3 Eye {get{return (sedan?new Vector3(-.37f,-.145f,.57f):new Vector3(-.347f,-.176f,.55f))+new Vector3(model==3?-.075f:-.035f,reach*.01f,height*.01f);}}
 static void SeatInit(){
  seatEdit=false;height=reach=seatTick=0;gaze=vertical=0;
  try{
   if(File.Exists(SeatFile)){
    var a=File.ReadAllLines(SeatFile);int h,r;
    if(a.Length==2&&int.TryParse(a[0],out h)&&int.TryParse(a[1],out r)){height=Rules.Clamp(h,10);reach=Rules.Clamp(r,9);}
   }
  }catch(IOException e){Game.LogTrivial(e.Message);}
 }
 static void SeatMenu(){
  foreach(int id in new[]{27,172,173,174,175,176,177})N.DISABLE_CONTROL_ACTION(0,id,true);
  if(Now>=seatTick){
   int h=(Held(Keys.Up)?1:0)-(Held(Keys.Down)?1:0);
   int r=(Held(Keys.Right)?1:0)-(Held(Keys.Left)?1:0);
   if(h!=0||r!=0){height=Rules.Clamp(height+h,10);reach=Rules.Clamp(reach+r,9);seatTick=Now+125;}
  }
  if(Tap(Keys.Delete))height=reach=0;

  Show(2,"Height   "+height+" cm      /      Toward wheel   "+reach+" cm","Up / Down   Height     Left / Right   Reach     Enter   Save     Del   Reset     Backspace   Cancel");
  bool cancel=Tap(Keys.Back);
  if(!cancel&&!Tap(Keys.Return))return;
  if(cancel){height=savedHeight;reach=savedReach;}
  else{
   if(height!=savedHeight||reach!=savedReach)mask&=~14;
   mask|=1;
   try{File.WriteAllLines(SeatFile,new[]{height.ToString(),reach.ToString()});}catch(IOException){Note("Seat saved for this drive only");}
   Game.LogTrivial("DMV seat saved "+height+" "+reach);
  }
  seatEdit=false;ResetLook();
 }
 static int[] seen=new int[3];
 static bool credited;
 static void ResetLook(){credited=false;confirmedLook=heldLook=0;lookAt=Now;}
 static void DriverView(){
  if(mirrorCam==0){
   mirrorCam=N.CREATE_CAM<int>("DEFAULT_SCRIPTED_CAMERA",true);
   if(mirrorCam==0)return;
   N.SET_PED_RESET_FLAG(me,166,true); // First frame before the main loop takes over.
   N.SET_CAM_FOV(mirrorCam,61f);
   N.SET_CAM_USE_SHALLOW_DOF_MODE(mirrorCam,false);
   N.SET_CAM_DOF_STRENGTH(mirrorCam,0f);
   N.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE(4);
   N.RENDER_SCRIPT_CAMS(true,false,0,true,false);
  }
  N.DISABLE_CONTROL_ACTION(0,1,true);N.DISABLE_CONTROL_ACTION(0,2,true);
  float dx=N.GET_DISABLED_CONTROL_NORMAL<float>(0,1),dy=N.GET_DISABLED_CONTROL_NORMAL<float>(0,2);
  if(!skipMouse){
   float gain=N.xA571D46727E2B718<bool>(0)?1.3f:1f;
   gaze=Math.Max(-132f,Math.Min(132f,gaze-dx*8f*gain));
   vertical=Math.Max(-39f,Math.Min(40f,vertical-dy*7f*gain));
  }
  skipMouse=false;
  var eye=AimDriver(Rules.ShoulderLean(gaze));
  int target=Rules.Shoulder(gaze,vertical-5);
  for(int i=0;i<3;i++){
   Vector3 d=mounts[i]-eye;
   if(Rules.OnMirror(gaze,vertical-5,d.X,d.Y,d.Z,i==0,heldLook==i+1)){target=i+1;break;}
  }
  if(seatEdit)target=0;
  if(target!=heldLook){credited=false;heldLook=target;lookAt=Now;}
 }
 static Vector3 AimDriver(float lean){
  Vector3 eye=Eye;
  double yaw=gaze*Math.PI/180,pitch=(vertical-5)*Math.PI/180;
  var dir=new Vector3((float)(-Math.Sin(yaw)*Math.Cos(pitch)),(float)(Math.Cos(yaw)*Math.Cos(pitch)),(float)Math.Sin(pitch));
  // Stay inside the door and forward of the seat. Keep the pillar and window in the frustum.
  eye+=new Vector3(.018f*lean,Math.Max(.055f,-.035f-eye.Y)*lean,-.012f*lean);
  N.SET_CAM_NEAR_CLIP(mirrorCam,Rules.CabinClip(gaze));
  N.SET_CAM_USE_SHALLOW_DOF_MODE(mirrorCam,false);
  N.x3CF48F6F96E749DC(mirrorCam,0f,.14f,1500f,2000f);
  N.SET_CAM_DOF_STRENGTH(mirrorCam,0f);
  N.SET_CAM_MOTION_BLUR_STRENGTH(mirrorCam,0f);
  N.ATTACH_CAM_TO_ENTITY(mirrorCam,car,eye.X,eye.Y,eye.Z,true);
  // Avoid a focus target one metre in front of the camera. Orient directly in world space.
  Vector3 facing=car.GetOffsetPosition(eye+dir*40f)-car.GetOffsetPosition(eye);
  float heading=(float)(Math.Atan2(-facing.X,facing.Y)*180/Math.PI);
  float tilt=(float)(Math.Atan2(facing.Z,Math.Sqrt(facing.X*facing.X+facing.Y*facing.Y))*180/Math.PI);
  N.SET_CAM_ROT(mirrorCam,tilt,0f,heading,2);
  N.SET_CAM_NEAR_DOF(mirrorCam,.15f);
  N.SET_CAM_FAR_DOF(mirrorCam,1500f);
  return eye;
 }
 static bool skipMouse=true;
 static void Guide(){
  if(seatEdit){Caption(uiPrompt,781);Caption(uiStatus,754);return;}
  if(tuning>=0){Box(794,732,12,2,aqua);if(!practice||!coach){Caption(mirrorNames[tuning]+" mirror",706);}}
  if(tuning<0||!kitReady||!practice||!coach||showHelp)return;
  int i=tuning;float x=800,y=708;
  float dx=az[i]*54f/Rules.Limit(model,i,false),dy=el[i]*15f/Rules.Limit(model,i,true);
  Box(x-60,y-20,120,40,shade);Box(x-54,y,109,1,muted);Box(x,y-15,1,31,muted);
  Box(x+dx-3,y-dy-3,7,7,aqua);
  Caption(i==0?"Centre the rear window. Keep the road visible.":(i==1?"Right edge":"Left edge")+"   A sliver of your car       /       Horizon near mid-height",655);
 }
}
